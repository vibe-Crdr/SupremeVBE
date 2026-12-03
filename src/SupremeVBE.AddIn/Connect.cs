using System;
using System.Globalization;
using System.Runtime.InteropServices;
using SupremeVBE.Com;
using SupremeVBE.Diagnostics;
using SupremeVBE.UI;

namespace SupremeVBE
{
    [ComVisible(true)]
    [Guid(AddInIds.ConnectClsid)]
    [ProgId(AddInIds.ConnectProgId)]
    [ClassInterface(ClassInterfaceType.None)]
    [ComDefaultInterface(typeof(IDTExtensibility2))]
    public sealed class Connect : IDTExtensibility2
    {
        private object _application;
        private object _addIn;
        private VbeMenu _menu;
        private ToolWindowController _windows;
        private bool _deferUi;
        private bool _uiReady;
        private bool _tornDown;

        public void OnConnection(object application, ext_ConnectMode connectMode, object addInInst, ref Array custom)
        {
            try
            {
                _application = application;
                _addIn = addInInst;
                AddInLog.Info("OnConnection mode=" + Describe(connectMode));
                switch (connectMode)
                {
                    case ext_ConnectMode.ext_cm_Startup:
                        _deferUi = true;
                        break;
                    case ext_ConnectMode.ext_cm_AfterStartup:
                    case ext_ConnectMode.ext_cm_External:
                    case ext_ConnectMode.ext_cm_CommandLine:
                    case ext_ConnectMode.ext_cm_Solution:
                    case ext_ConnectMode.ext_cm_UISetup:
                        InitializeUi();
                        break;
                    default:
                        throw UnknownConnectMode(connectMode);
                }
            }
            catch (Exception ex)
            {
                AddInLog.Error("OnConnection に失敗しました。", ex);
            }
        }

        public void OnDisconnection(ext_DisconnectMode removeMode, ref Array custom)
        {
            try
            {
                AddInLog.Info("OnDisconnection mode=" + Describe(removeMode));
                Teardown("OnDisconnection");
            }
            catch (Exception ex)
            {
                AddInLog.Error("OnDisconnection に失敗しました。", ex);
            }
        }

        public void OnAddInsUpdate(ref Array custom)
        {
            AddInLog.Info("OnAddInsUpdate");
        }

        public void OnStartupComplete(ref Array custom)
        {
            try
            {
                AddInLog.Info("OnStartupComplete");
                if (_deferUi)
                {
                    InitializeUi();
                }
            }
            catch (Exception ex)
            {
                AddInLog.Error("OnStartupComplete に失敗しました。", ex);
            }
        }

        public void OnBeginShutdown(ref Array custom)
        {
            try
            {
                AddInLog.Info("OnBeginShutdown");
                Teardown("OnBeginShutdown");
            }
            catch (Exception ex)
            {
                AddInLog.Error("OnBeginShutdown に失敗しました。", ex);
            }
        }

        private void InitializeUi()
        {
            if (_uiReady || _tornDown || _application == null || _addIn == null)
            {
                return;
            }

            AddInLog.Info("UI を初期化します。");
            try
            {
                object version = ComLate.Get(_application, "Version");
                AddInLog.Info("VBE version " + version);
            }
            catch (Exception ex)
            {
                AddInLog.Info("VBE のバージョンを読めませんでした。" + ex.Message);
            }

            var windows = new ToolWindowController(_application, _addIn);
            var menu = new VbeMenu(_application, windows.Show, windows.ShowAbout);
            menu.Install();
            _windows = windows;
            _menu = menu;
            _uiReady = true;
            AddInLog.Info("UI を初期化しました。ログ: " + AddInLog.FilePath);
        }

        private void Teardown(string reason)
        {
            if (_tornDown)
            {
                return;
            }

            _tornDown = true;
            AddInLog.Info("後始末を開始します。" + reason);
            try
            {
                if (_menu != null)
                {
                    _menu.Remove();
                }
            }
            catch (Exception ex)
            {
                AddInLog.Error("メニューの後始末に失敗しました。", ex);
            }

            try
            {
                if (_windows != null)
                {
                    _windows.Close();
                }
            }
            catch (Exception ex)
            {
                AddInLog.Error("ウィンドウの後始末に失敗しました。", ex);
            }

            _menu = null;
            _windows = null;
            _uiReady = false;
        }

        private static string Describe(ext_ConnectMode mode)
        {
            switch (mode)
            {
                case ext_ConnectMode.ext_cm_AfterStartup:
                    return "AfterStartup";
                case ext_ConnectMode.ext_cm_Startup:
                    return "Startup";
                case ext_ConnectMode.ext_cm_External:
                    return "External";
                case ext_ConnectMode.ext_cm_CommandLine:
                    return "CommandLine";
                case ext_ConnectMode.ext_cm_Solution:
                    return "Solution";
                case ext_ConnectMode.ext_cm_UISetup:
                    return "UISetup";
                default:
                    return UnknownConnectMode(mode).Message;
            }
        }

        private static string Describe(ext_DisconnectMode mode)
        {
            switch (mode)
            {
                case ext_DisconnectMode.ext_dm_HostShutdown:
                    return "HostShutdown";
                case ext_DisconnectMode.ext_dm_UserClosed:
                    return "UserClosed";
                case ext_DisconnectMode.ext_dm_UISetupComplete:
                    return "UISetupComplete";
                case ext_DisconnectMode.ext_dm_SolutionClosed:
                    return "SolutionClosed";
                default:
                    return UnknownDisconnectMode(mode).Message;
            }
        }

        private static ArgumentOutOfRangeException UnknownConnectMode(ext_ConnectMode mode)
        {
            return new ArgumentOutOfRangeException(
                "mode",
                mode,
                "未対応の ext_ConnectMode です。" + ((int)mode).ToString(CultureInfo.InvariantCulture));
        }

        private static ArgumentOutOfRangeException UnknownDisconnectMode(ext_DisconnectMode mode)
        {
            return new ArgumentOutOfRangeException(
                "mode",
                mode,
                "未対応の ext_DisconnectMode です。" + ((int)mode).ToString(CultureInfo.InvariantCulture));
        }
    }
}
