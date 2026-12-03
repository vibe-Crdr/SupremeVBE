using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;
using SupremeVBE.Com;
using SupremeVBE.Diagnostics;

namespace SupremeVBE.UI
{
    internal sealed class VbeMenu
    {
        private const int MsoControlButton = 1;
        private const int MsoControlPopup = 10;
        private const int MsoButtonCaption = 2;
        private const int MsoBarTypeMenuBar = 1;
        private const string TagPrefix = "SupremeVBE.";

        private readonly object _vbe;
        private readonly Action _showWindow;
        private readonly Action _showAbout;
        private readonly List<Hook> _hooks = new List<Hook>();
        private object _popup;

        public VbeMenu(object vbe, Action showWindow, Action showAbout)
        {
            if (vbe == null)
            {
                throw new ArgumentNullException("vbe");
            }

            if (showWindow == null)
            {
                throw new ArgumentNullException("showWindow");
            }

            if (showAbout == null)
            {
                throw new ArgumentNullException("showAbout");
            }

            _vbe = vbe;
            _showWindow = showWindow;
            _showAbout = showAbout;
        }

        public void Install()
        {
            object commandBars = ComLate.Get(_vbe, "CommandBars");
            object menuBar = FindMenuBar(commandBars);
            object controls = ComLate.Get(menuBar, "Controls");
            RemoveTagged(controls);

            try
            {
                _popup = AddControl(controls, MsoControlPopup, "SupremeVBE", "SupremeVBE.Menu");
                object popupControls = ComLate.Get(_popup, "Controls");
                HookButton(popupControls, "ツールウィンドウを表示(&W)", "SupremeVBE.Show", _showWindow);
                HookButton(popupControls, "バージョン情報(&A)", "SupremeVBE.About", _showAbout);
            }
            catch (Exception)
            {
                Remove();
                throw;
            }
        }

        public void Remove()
        {
            foreach (Hook hook in _hooks)
            {
                GC.KeepAlive(hook.Button);
                GC.KeepAlive(hook.Sink);
                try
                {
                    hook.Point.Unadvise(hook.Cookie);
                }
                catch (Exception ex)
                {
                    AddInLog.Info("コマンドバーのイベント解除に失敗しました。" + ex.Message);
                }
            }

            _hooks.Clear();
            if (_popup == null)
            {
                return;
            }

            try
            {
                ComLate.Call(_popup, "Delete");
            }
            catch (Exception ex)
            {
                AddInLog.Info("メニューの削除に失敗しました。" + ex.Message);
            }

            _popup = null;
        }

        private void HookButton(object controls, string caption, string tag, Action action)
        {
            object button = AddControl(controls, MsoControlButton, caption, tag);
            ComLate.Set(button, "Style", MsoButtonCaption);
            MenuCommandSink sink = new MenuCommandSink(delegate { Run(caption, action); });
            IConnectionPointContainer container = button as IConnectionPointContainer;
            if (container == null)
            {
                throw new InvalidOperationException("コマンドボタンが接続ポイントを公開していません。");
            }

            Guid iid = typeof(ICommandBarButtonEvents).GUID;
            IConnectionPoint point;
            container.FindConnectionPoint(ref iid, out point);
            int cookie;
            point.Advise(sink, out cookie);
            _hooks.Add(new Hook(button, point, cookie, sink));
        }

        private static void Run(string caption, Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                AddInLog.Error(caption + " の実行に失敗しました。", ex);
                MessageBox.Show(
                    caption + " に失敗しました。" + Environment.NewLine + ex.Message + Environment.NewLine + AddInLog.FilePath,
                    "SupremeVBE",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }

        private static object FindMenuBar(object commandBars)
        {
            try
            {
                return ComLate.Get(commandBars, "ActiveMenuBar");
            }
            catch (Exception ex)
            {
                AddInLog.Info("ActiveMenuBar が使えなかったため、メニューバーを探します。" + ex.Message);
            }

            int count = Convert.ToInt32(ComLate.Get(commandBars, "Count"), CultureInfo.InvariantCulture);
            for (int index = 1; index <= count; index++)
            {
                object bar = ComLate.Item(commandBars, index);
                int type = Convert.ToInt32(ComLate.Get(bar, "Type"), CultureInfo.InvariantCulture);
                if (type == MsoBarTypeMenuBar)
                {
                    return bar;
                }
            }

            throw new InvalidOperationException("VBE のメニューバーが見つかりません。");
        }

        private static object AddControl(object controls, int type, string caption, string tag)
        {
            object created = ComLate.Call(controls, "Add", type, Type.Missing, Type.Missing, Type.Missing, true);
            if (created == null)
            {
                throw new InvalidOperationException("CommandBar.Controls.Add が null を返しました。");
            }

            ComLate.Set(created, "Caption", caption);
            ComLate.Set(created, "Tag", tag);
            ComLate.Set(created, "Visible", true);
            return created;
        }

        private static void RemoveTagged(object controls)
        {
            int count = Convert.ToInt32(ComLate.Get(controls, "Count"), CultureInfo.InvariantCulture);
            for (int index = count; index >= 1; index--)
            {
                object control;
                try
                {
                    control = ComLate.Item(controls, index);
                }
                catch (Exception ex)
                {
                    AddInLog.Info("コマンドバー項目 " + index.ToString(CultureInfo.InvariantCulture) + " を読み飛ばします。" + ex.Message);
                    continue;
                }

                if (!ReadTag(control).StartsWith(TagPrefix, StringComparison.Ordinal))
                {
                    continue;
                }

                try
                {
                    ComLate.Call(control, "Delete");
                }
                catch (Exception ex)
                {
                    AddInLog.Info("既存の SupremeVBE メニューを削除できませんでした。" + ex.Message);
                }
            }
        }

        private static string ReadTag(object control)
        {
            try
            {
                object tag = ComLate.Get(control, "Tag");
                return tag as string ?? string.Empty;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        private sealed class Hook
        {
            public Hook(object button, IConnectionPoint point, int cookie, MenuCommandSink sink)
            {
                Button = button;
                Point = point;
                Cookie = cookie;
                Sink = sink;
            }

            public object Button { get; private set; }

            public IConnectionPoint Point { get; private set; }

            public int Cookie { get; private set; }

            public MenuCommandSink Sink { get; private set; }
        }
    }
}
