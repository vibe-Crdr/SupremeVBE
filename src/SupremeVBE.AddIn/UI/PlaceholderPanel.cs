using System;
using System.Drawing;
using System.Windows.Forms;
using SupremeVBE.Diagnostics;

namespace SupremeVBE.UI
{
    internal sealed class PlaceholderPanel : UserControl
    {
        private readonly Label _body;
        private readonly Font _titleFont;
        private readonly Font _bodyFont;
        private string _status;

        public PlaceholderPanel()
        {
            _status = "まだ表示操作を受け取っていません。";
            _titleFont = CreateFont(12f, FontStyle.Bold);
            _bodyFont = CreateFont(9f, FontStyle.Regular);

            Dock = DockStyle.Fill;
            Padding = new Padding(12);
            BackColor = SystemColors.Window;

            var title = new Label
            {
                Text = "SupremeVBE",
                Font = _titleFont,
                Dock = DockStyle.Top,
                AutoSize = true,
                Padding = new Padding(0, 0, 0, 8),
                ForeColor = SystemColors.WindowText
            };

            _body = new Label
            {
                Font = _bodyFont,
                Dock = DockStyle.Fill,
                AutoSize = false,
                ForeColor = SystemColors.WindowText,
                Text = BuildBody()
            };

            Controls.Add(_body);
            Controls.Add(title);
        }

        public void SetStatus(string status)
        {
            _status = string.IsNullOrWhiteSpace(status) ? _status : status;
            if (!IsDisposed)
            {
                _body.Text = BuildBody();
            }
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                _titleFont.Dispose();
                _bodyFont.Dispose();
            }
        }

        private string BuildBody()
        {
            return "これはツールウィンドウのプレースホルダーです。"
                + Environment.NewLine + Environment.NewLine
                + "状態: " + _status
                + Environment.NewLine + Environment.NewLine
                + "バージョン " + AddInIds.Version
                + Environment.NewLine
                + "ログ: " + AddInLog.FilePath
                + Environment.NewLine + Environment.NewLine
                + "コードペインそのものは、まだ置き換えていません。"
                + "ドッキングできる場合は、他の VBE ウィンドウと同じように枠をドラッグできます。";
        }

        private static Font CreateFont(float size, FontStyle style)
        {
            try
            {
                return new Font("Yu Gothic UI", size, style, GraphicsUnit.Point);
            }
            catch (ArgumentException)
            {
                return new Font(SystemFonts.MessageBoxFont.FontFamily, size, style, GraphicsUnit.Point);
            }
        }
    }
}
