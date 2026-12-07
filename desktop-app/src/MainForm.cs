using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace SalaryTrackerDesktop
{
    public sealed class MainForm : Form
    {
        private const int HotKeyToggleId = 1001;
        private const int HotKeyPrivacyId = 1002;

        private readonly AppSettings _settings;
        private readonly BackendLauncher _backendLauncher;
        private readonly WebView2 _webView;
        private readonly NotifyIcon _trayIcon;
        private readonly TrayMenuBuilder _menuBuilder;
        private readonly ContextMenuStrip _menu;
        private readonly TaskbarWidgetForm _taskbarWidget;
        private readonly DesktopNavBarForm _desktopNavBar;
        private readonly JavaScriptSerializer _json;
        private readonly Timer _wallpaperGuardTimer;

        private bool _isTemporarilyRaised;
        private bool _exitingExplicitly;
        private bool _webReady;
        private bool _balloonShown;
        private bool _lastPrivacyMode;
        private bool _lastEcoMode;
        private bool _lastPowerOccluded;
        private string _startUrl;

        public MainForm(AppSettings settings)
        {
            _settings = settings;
            _backendLauncher = new BackendLauncher();
            _json = new JavaScriptSerializer();

            Text = "实时工资看板";
            BackColor = Color.FromArgb(11, 17, 32);
            Icon = AppIconHelper.CreateManagedAppIcon(48);

            TrayMenuCallbacks menuCallbacks = new TrayMenuCallbacks();
            menuCallbacks.ToggleFront = delegate { OnToggleFrontRequested(this, EventArgs.Empty); };
            menuCallbacks.SwitchWindowMode = SwitchWindowMode;
            menuCallbacks.NavigateWebPage = NavigateWebPage;
            menuCallbacks.CallWebAction = CallWebAction;
            menuCallbacks.ToggleDesktopNavBar = delegate { OnToggleDesktopNavBar(this, EventArgs.Empty); };
            menuCallbacks.ToggleTaskbarWidget = delegate { OnToggleTaskbarWidget(this, EventArgs.Empty); };
            menuCallbacks.SetTaskbarDockMode = SetTaskbarDockMode;
            menuCallbacks.SwitchTargetMonitor = SwitchTargetMonitor;
            menuCallbacks.OpenUserDataFolder = OpenUserDataFolder;
            menuCallbacks.ToggleAutoStart = delegate { OnToggleAutoStart(this, EventArgs.Empty); };
            menuCallbacks.ReloadWebPage = ReloadWebPage;
            menuCallbacks.ExitApplication = ExitApplication;

            _menuBuilder = new TrayMenuBuilder(menuCallbacks);
            _menu = _menuBuilder.Menu;
            _taskbarWidget = new TaskbarWidgetForm(_menu, _settings.TaskbarDockMode, _settings.TaskbarCustomX, _settings.ShowTaskbarWidget);
            _taskbarWidget.ToggleMainRequested += OnToggleFrontRequested;
            _taskbarWidget.CustomPositionCommitted += OnTaskbarCustomXCommitted;

            _desktopNavBar = new DesktopNavBarForm(
                _menu,
                _settings.TargetMonitorIndex,
                _settings.ShowDesktopNavBar && _settings.WindowMode == AppSettings.ModeWallpaperLayer,
                _settings.NavBarCustomX,
                _settings.NavBarCustomY);
            _desktopNavBar.ActionRequested += OnDesktopNavBarAction;
            _desktopNavBar.PositionCommitted += OnNavBarPositionCommitted;

            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = AppIconHelper.CreateManagedAppIcon(32);
            _trayIcon.Text = "实时工资看板（加载中...）";
            _trayIcon.ContextMenuStrip = _menu;
            _trayIcon.Visible = true;
            _trayIcon.MouseClick += OnTrayMouseClick;

            _webView = new WebView2();
            _webView.Dock = DockStyle.Fill;
            _webView.DefaultBackgroundColor = Color.FromArgb(11, 17, 32);
            Controls.Add(_webView);

            _wallpaperGuardTimer = new Timer();
            _wallpaperGuardTimer.Interval = 2500;
            _wallpaperGuardTimer.Tick += OnWallpaperGuardTick;
            _wallpaperGuardTimer.Start();

            RefreshMenuChecks();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            ApplyConfiguredWindowMode();
            _taskbarWidget.Show();
            _taskbarWidget.SetEnabledVisible(_settings.ShowTaskbarWidget);
            _desktopNavBar.Show();
            UpdateDesktopNavBarVisibility();
            InitializeWebViewAndBackendAsync();
        }

        private async void InitializeWebViewAndBackendAsync()
        {
            try
            {
                string userData = Path.Combine(AppSettings.GetDataDirectory(), "WebView2Data");
                if (!Directory.Exists(userData))
                {
                    Directory.CreateDirectory(userData);
                }

                CoreWebView2Environment env = await CoreWebView2Environment.CreateAsync(null, userData);
                await _webView.EnsureCoreWebView2Async(env);

                _webView.CoreWebView2.Settings.IsStatusBarEnabled = false;
                _webView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
                _webView.CoreWebView2.WebMessageReceived += OnWebMessageReceived;
                _webView.CoreWebView2.NavigationCompleted += OnWebNavigationCompleted;

                _startUrl = _backendLauncher.ResolveStartUrl(_settings.PreferLocalBackend, true);
                _trayIcon.Text = string.Format("实时工资看板 · {0}", _backendLauncher.LastBackendModeText);
                _webView.CoreWebView2.Navigate(_startUrl);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    string.Format("初始化内置浏览器内核失败：{0}\n请确认系统已安装 Microsoft Edge WebView2 运行时。", ex.Message),
                    "实时工资看板", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnWebNavigationCompleted(object sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            _webReady = e.IsSuccess;
            if (_webReady)
            {
                SyncClientStateToWeb();
            }
            else
            {
                AppLogger.Warn("内置浏览器页面加载未成功: Status=" + e.WebErrorStatus);
            }
        }

        private void OnWebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                string raw = e.TryGetWebMessageAsString();
                if (string.IsNullOrEmpty(raw)) return;
                Dictionary<string, object> msg = _json.DeserializeObject(raw) as Dictionary<string, object>;
                if (msg == null || !msg.ContainsKey("type")) return;
                string type = Convert.ToString(msg["type"]);

                if (type == "telemetry")
                {
                    TelemetrySnapshot snap = new TelemetrySnapshot();
                    snap.TodayEarned = GetDouble(msg, "todayEarned", 0);
                    snap.TodayTarget = GetDouble(msg, "todayTarget", 0);
                    snap.MonthEarned = GetDouble(msg, "monthEarned", 0);
                    snap.StatusText = GetString(msg, "statusText", "实时统计");
                    snap.CountdownLabel = GetString(msg, "countdownLabel", "");
                    snap.CountdownDigits = GetString(msg, "countdownDigits", "--:--:--");
                    snap.ProgressPct = GetDouble(msg, "progressPct", 0);
                    snap.CheckedIn = GetBool(msg, "checkedIn", false);
                    snap.IsWorkDay = GetBool(msg, "isWorkDay", true);
                    snap.ActivePage = GetString(msg, "activePage", "today");
                    snap.PrivacyMode = GetBool(msg, "privacyMode", false);
                    snap.EcoMode = GetBool(msg, "ecoMode", false);
                    snap.AccentColor = GetString(msg, "accentColor", "#38bdf8");
                    snap.SecondaryColor = GetString(msg, "secondaryColor", "#6366f1");
                    snap.IsLight = GetBool(msg, "isLight", false);
                    snap.SkinName = GetString(msg, "skinName", "");

                    if (snap.PrivacyMode != _lastPrivacyMode || snap.EcoMode != _lastEcoMode)
                    {
                        _lastPrivacyMode = snap.PrivacyMode;
                        _lastEcoMode = snap.EcoMode;
                        RefreshMenuChecks();
                    }

                    _taskbarWidget.UpdateTelemetry(snap);
                    _desktopNavBar.UpdateThemeAndPrivacy(
                        snap.PrivacyMode,
                        snap.IsLight,
                        GetBool(msg, "carouselEnabled", true),
                        snap.AccentColor,
                        snap.SecondaryColor);

                    string trayText = snap.PrivacyMode
                        ? string.Format("实时工资看板（隐私模式）\n{0} {1}", snap.StatusText, snap.CountdownDigits)
                        : string.Format("今日 ¥{0:F2} | 本月 ¥{1:F0}\n{2} {3}",
                            snap.TodayEarned, snap.MonthEarned, snap.StatusText, snap.CountdownDigits);
                    if (trayText.Length > 63)
                    {
                        trayText = trayText.Substring(0, 63);
                    }
                    _trayIcon.Text = trayText;
                }
                else if (type == "cmd")
                {
                    string action = GetString(msg, "action", "");
                    object value = msg.ContainsKey("value") ? msg["value"] : null;
                    HandleWebCommand(action, value);
                }
            }
            catch (Exception ex)
            {
                AppLogger.Warn("处理前端桥接消息失败", ex);
            }
        }

        private void HandleWebCommand(string action, object value)
        {
            if (action == "setWindowMode" && value != null)
            {
                SwitchWindowMode(Convert.ToString(value));
            }
            else if (action == "returnToWallpaper")
            {
                SwitchWindowMode(AppSettings.ModeWallpaperLayer);
            }
            else if (action == "openDataFolder")
            {
                OpenUserDataFolder();
            }
            else if (action == "saveLocalConfigFile" && value != null)
            {
                SaveLocalConfigJson(value);
            }
            else if (action == "loadLocalConfigFile")
            {
                PushLocalConfigFileToWeb();
            }
            else if (action == "toggleTaskbarWidget")
            {
                bool on = value != null ? Convert.ToBoolean(value) : !_settings.ShowTaskbarWidget;
                _settings.ShowTaskbarWidget = on;
                _settings.Save();
                _taskbarWidget.SetEnabledVisible(on);
                RefreshMenuChecks();
                SyncClientStateToWeb();
            }
            else if (action == "toggleAutoStart")
            {
                bool on = value != null ? Convert.ToBoolean(value) : !AppSettings.IsAutoStartEnabled();
                AppSettings.SetAutoStart(on, Application.ExecutablePath);
                RefreshMenuChecks();
                SyncClientStateToWeb();
            }
        }

        private void SyncClientStateToWeb()
        {
            if (!_webReady || _webView == null || _webView.CoreWebView2 == null) return;
            try
            {
                Dictionary<string, object> payload = new Dictionary<string, object>();
                payload["windowMode"] = _settings.WindowMode;
                payload["isRaised"] = _isTemporarilyRaised;
                payload["showTaskbarWidget"] = _settings.ShowTaskbarWidget;
                payload["showDesktopNavBar"] = _settings.ShowDesktopNavBar;
                payload["autoStart"] = AppSettings.IsAutoStartEnabled();
                payload["localDataPath"] = AppSettings.GetUserConfigJsonPath();
                string jsonStr = _json.Serialize(payload);
                string script = string.Format("window.__salaryDesktopAction && window.__salaryDesktopAction('syncClientState', {0});", jsonStr);
                _webView.CoreWebView2.ExecuteScriptAsync(script);
            }
            catch (Exception ex)
            {
                AppLogger.Warn("同步桌面状态给前端失败", ex);
            }
        }

        private void OpenUserDataFolder()
        {
            try
            {
                string dir = AppSettings.GetUserDocumentsDataDir();
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                System.Diagnostics.Process.Start("explorer.exe", dir);
            }
            catch (Exception ex)
            {
                AppLogger.Warn("打开本地数据文件夹失败", ex);
            }
        }

        private void SaveLocalConfigJson(object configObj)
        {
            try
            {
                string dir = AppSettings.GetUserDocumentsDataDir();
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string jsonStr = _json.Serialize(configObj);
                File.WriteAllText(AppSettings.GetUserConfigJsonPath(), jsonStr, System.Text.Encoding.UTF8);
                string nowStr = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                if (_webReady && _webView != null && _webView.CoreWebView2 != null)
                {
                    string sc = string.Format("window.__salaryDesktopAction && window.__salaryDesktopAction('localFileSaved', {0});", _json.Serialize(nowStr));
                    _webView.CoreWebView2.ExecuteScriptAsync(sc);
                }
            }
            catch (Exception ex)
            {
                AppLogger.Warn("保存本地配置备份文件失败", ex);
            }
        }

        private void PushLocalConfigFileToWeb()
        {
            try
            {
                string path = AppSettings.GetUserConfigJsonPath();
                if (!File.Exists(path) || !_webReady || _webView == null || _webView.CoreWebView2 == null) return;
                string raw = File.ReadAllText(path, System.Text.Encoding.UTF8);
                if (string.IsNullOrEmpty(raw)) return;
                // 先反序列化检验 JSON 合法性再重新序列化注入，禁止把未校验文本直接拼入 JS 执行
                object parsedObj = _json.DeserializeObject(raw);
                if (parsedObj == null) return;
                string safeJson = _json.Serialize(parsedObj);
                string script = string.Format("window.__salaryDesktopAction && window.__salaryDesktopAction('applyLocalConfigFile', {0});", safeJson);
                _webView.CoreWebView2.ExecuteScriptAsync(script);
            }
            catch (Exception ex)
            {
                AppLogger.Warn("读取并推送本地配置文件至网页失败", ex);
            }
        }

        private void OnDesktopNavBarAction(string cmd, string arg)
        {
            if (cmd == "open_page")
            {
                NavigateWebPage(arg);
            }
            else if (cmd == "edit_layout")
            {
                CallWebAction("toggleLayoutEdit", null, true);
            }
            else if (cmd == "prev_wallpaper")
            {
                CallWebAction("prevWallpaper", null, false);
            }
            else if (cmd == "next_wallpaper")
            {
                CallWebAction("nextWallpaper", null, false);
            }
            else if (cmd == "toggle_carousel")
            {
                CallWebAction("toggleCarousel", null, false);
            }
            else if (cmd == "toggle_privacy")
            {
                CallWebAction("togglePrivacy", null, false);
            }
        }

        private void UpdateDesktopNavBarVisibility()
        {
            if (_desktopNavBar == null || _desktopNavBar.IsDisposed) return;
            bool visible = _settings.ShowDesktopNavBar &&
                           !_isTemporarilyRaised &&
                           (_settings.WindowMode == AppSettings.ModeWallpaperLayer || _settings.WindowMode == AppSettings.ModeDesktopInteractive);
            _desktopNavBar.SetVisibilityState(visible);
        }

        private void CallWebAction(string action, string arg, bool bringFrontIfNeeded)
        {
            if (bringFrontIfNeeded && _settings.WindowMode != AppSettings.ModeNormalWindow && !_isTemporarilyRaised)
            {
                _isTemporarilyRaised = true;
                DesktopEmbedder.BringTemporarilyToFront(this, _settings.TargetMonitorIndex);
                UpdateDesktopNavBarVisibility();
                RefreshMenuChecks();
                SyncClientStateToWeb();
            }
            if (!_webReady || _webView == null || _webView.CoreWebView2 == null) return;
            try
            {
                string argJs = arg == null ? "null" : _json.Serialize(arg);
                string script = string.Format("window.__salaryDesktopAction && window.__salaryDesktopAction({0}, {1});",
                    _json.Serialize(action), argJs);
                _webView.CoreWebView2.ExecuteScriptAsync(script);
            }
            catch
            {
            }
        }

        private void NavigateWebPage(string page)
        {
            CallWebAction("navigate", page, true);
        }

        private void ReloadWebPage()
        {
            if (_webView != null && _webView.CoreWebView2 != null)
            {
                _webView.CoreWebView2.Reload();
            }
        }

        public void SwitchWindowMode(string mode)
        {
            if (mode != AppSettings.ModeDesktopInteractive &&
                mode != AppSettings.ModeWallpaperLayer &&
                mode != AppSettings.ModeNormalWindow)
            {
                mode = AppSettings.ModeDesktopInteractive;
            }
            _settings.WindowMode = mode;
            _settings.Save();
            _isTemporarilyRaised = false;
            ApplyConfiguredWindowMode();
            UpdateDesktopNavBarVisibility();
            RefreshMenuChecks();
            SyncClientStateToWeb();
        }

        private void ApplyConfiguredWindowMode()
        {
            if (_settings.WindowMode == AppSettings.ModeWallpaperLayer)
            {
                bool ok = DesktopEmbedder.ApplyWallpaperLayerMode(this, _settings.TargetMonitorIndex);
                if (!ok)
                {
                    _settings.WindowMode = AppSettings.ModeDesktopInteractive;
                    _settings.Save();
                    DesktopEmbedder.ApplyInteractiveDesktopMode(this, _settings.TargetMonitorIndex);
                }
                else if (!_balloonShown)
                {
                    _balloonShown = true;
                    try
                    {
                        _trayIcon.ShowBalloonTip(3500,
                            "实时工资看板已嵌入壁纸层",
                            "桌面顶边正中已放置可点击导航条，桌面软件图标都在上方正常双击！点操作条或按 Alt+Shift+W 即可浮起编辑，按 Esc 贴回。",
                            ToolTipIcon.Info);
                    }
                    catch
                    {
                    }
                }
            }
            else if (_settings.WindowMode == AppSettings.ModeNormalWindow)
            {
                DesktopEmbedder.ApplyNormalWindowMode(this);
            }
            else
            {
                DesktopEmbedder.ApplyInteractiveDesktopMode(this, _settings.TargetMonitorIndex);
            }
        }

        private void OnWallpaperGuardTick(object sender, EventArgs e)
        {
            if (_exitingExplicitly || !IsHandleCreated) return;
            if (!_isTemporarilyRaised && _settings.WindowMode == AppSettings.ModeWallpaperLayer && !DesktopEmbedder.IsAttachedToDesktop(this))
            {
                DesktopEmbedder.ApplyWallpaperLayerMode(this, _settings.TargetMonitorIndex);
            }

            bool shouldPause = !_isTemporarilyRaised &&
                               (_settings.WindowMode == AppSettings.ModeWallpaperLayer || _settings.WindowMode == AppSettings.ModeDesktopInteractive) &&
                               DesktopEmbedder.IsDesktopOccluded(Handle, _taskbarWidget.IsHandleCreated ? _taskbarWidget.Handle : IntPtr.Zero);
            if (shouldPause != _lastPowerOccluded)
            {
                _lastPowerOccluded = shouldPause;
                if (_webReady && _webView != null && _webView.CoreWebView2 != null)
                {
                    try
                    {
                        string sc = string.Format("window.__salaryDesktopAction && window.__salaryDesktopAction('setPowerPause', {0});",
                            shouldPause ? "true" : "false");
                        _webView.CoreWebView2.ExecuteScriptAsync(sc);
                    }
                    catch
                    {
                    }
                }
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                DesktopEmbedder.RegisterHotKey(Handle, HotKeyToggleId, DesktopEmbedder.MOD_ALT | DesktopEmbedder.MOD_SHIFT, (uint)Keys.W);
                DesktopEmbedder.RegisterHotKey(Handle, HotKeyPrivacyId, DesktopEmbedder.MOD_ALT | DesktopEmbedder.MOD_SHIFT, (uint)Keys.P);
            }
            catch
            {
            }
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            try
            {
                if (IsHandleCreated)
                {
                    DesktopEmbedder.UnregisterHotKey(Handle, HotKeyToggleId);
                    DesktopEmbedder.UnregisterHotKey(Handle, HotKeyPrivacyId);
                }
            }
            catch
            {
            }
            base.OnHandleDestroyed(e);
        }

        private void OnTrayMouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                OnToggleFrontRequested(sender, EventArgs.Empty);
            }
        }

        private void OnToggleFrontRequested(object sender, EventArgs e)
        {
            if (_settings.WindowMode == AppSettings.ModeNormalWindow)
            {
                if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
                Show();
                Activate();
                return;
            }

            if (_isTemporarilyRaised)
            {
                _isTemporarilyRaised = false;
                ApplyConfiguredWindowMode();
            }
            else
            {
                _isTemporarilyRaised = true;
                DesktopEmbedder.BringTemporarilyToFront(this, _settings.TargetMonitorIndex);
            }
            UpdateDesktopNavBarVisibility();
            RefreshMenuChecks();
            SyncClientStateToWeb();
        }

        private void OnToggleDesktopNavBar(object sender, EventArgs e)
        {
            _settings.ShowDesktopNavBar = !_settings.ShowDesktopNavBar;
            _settings.Save();
            UpdateDesktopNavBarVisibility();
            RefreshMenuChecks();
            SyncClientStateToWeb();
        }

        private void SwitchTargetMonitor(int monitorIndex)
        {
            _settings.TargetMonitorIndex = monitorIndex;
            _settings.NavBarCustomX = -1;
            _settings.NavBarCustomY = -1;
            _settings.Save();
            _desktopNavBar.SetMonitorIndex(monitorIndex);
            if (_settings.WindowMode != AppSettings.ModeNormalWindow)
            {
                if (_isTemporarilyRaised)
                {
                    DesktopEmbedder.BringTemporarilyToFront(this, monitorIndex);
                }
                else
                {
                    ApplyConfiguredWindowMode();
                }
            }
            RefreshMenuChecks();
        }

        private void OnToggleTaskbarWidget(object sender, EventArgs e)
        {
            _settings.ShowTaskbarWidget = !_settings.ShowTaskbarWidget;
            _settings.Save();
            _taskbarWidget.SetEnabledVisible(_settings.ShowTaskbarWidget);
            RefreshMenuChecks();
            SyncClientStateToWeb();
        }

        private void SetTaskbarDockMode(string mode)
        {
            _settings.TaskbarDockMode = mode;
            if (mode != "custom")
            {
                _settings.TaskbarCustomX = -1;
            }
            _settings.Save();
            _taskbarWidget.SetDockMode(mode, _settings.TaskbarCustomX);
            RefreshMenuChecks();
        }

        private void OnTaskbarCustomXCommitted(int x)
        {
            _settings.TaskbarCustomX = x;
            _settings.TaskbarDockMode = "custom";
            _settings.Save();
            RefreshMenuChecks();
        }

        private void OnNavBarPositionCommitted(int x, int y)
        {
            _settings.NavBarCustomX = x;
            _settings.NavBarCustomY = y;
            _settings.Save();
        }

        private void OnToggleAutoStart(object sender, EventArgs e)
        {
            bool target = !AppSettings.IsAutoStartEnabled();
            AppSettings.SetAutoStart(target, Application.ExecutablePath);
            RefreshMenuChecks();
            SyncClientStateToWeb();
        }

        private void RefreshMenuChecks()
        {
            if (_menuBuilder != null)
            {
                _menuBuilder.RefreshChecks(_settings, _isTemporarilyRaised, _lastPrivacyMode, _lastEcoMode);
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == DesktopEmbedder.WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                if (id == HotKeyToggleId)
                {
                    OnToggleFrontRequested(this, EventArgs.Empty);
                    return;
                }
                if (id == HotKeyPrivacyId)
                {
                    CallWebAction("togglePrivacy", null, false);
                    return;
                }
            }
            if (m.Msg == DesktopEmbedder.WM_WINDOWPOSCHANGING &&
                _settings.WindowMode == AppSettings.ModeDesktopInteractive &&
                !_isTemporarilyRaised)
            {
                DesktopEmbedder.WINDOWPOS wp = (DesktopEmbedder.WINDOWPOS)System.Runtime.InteropServices.Marshal.PtrToStructure(
                    m.LParam, typeof(DesktopEmbedder.WINDOWPOS));
                wp.hwndInsertAfter = DesktopEmbedder.HWND_BOTTOM;
                wp.flags &= ~DesktopEmbedder.SWP_NOZORDER;
                System.Runtime.InteropServices.Marshal.StructureToPtr(wp, m.LParam, true);
            }
            else if (m.Msg == DesktopEmbedder.WM_SYSCOMMAND &&
                     (m.WParam.ToInt32() & 0xFFF0) == DesktopEmbedder.SC_MINIMIZE &&
                     _settings.WindowMode == AppSettings.ModeDesktopInteractive &&
                     !_isTemporarilyRaised)
            {
                // 在桌面贴片底层模式下防止被一键最小化消失，贴回最底部继续充当桌面壁纸
                if (IsHandleCreated)
                {
                    DesktopEmbedder.SetWindowPos(Handle, DesktopEmbedder.HWND_BOTTOM, 0, 0, 0, 0,
                        DesktopEmbedder.SWP_NOMOVE | DesktopEmbedder.SWP_NOSIZE | DesktopEmbedder.SWP_NOACTIVATE);
                }
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_exitingExplicitly && e.CloseReason == CloseReason.UserClosing)
            {
                // 点击独立窗口关闭按钮时，自动贴回壁纸最底层（不遮挡桌面图标）
                e.Cancel = true;
                SwitchWindowMode(AppSettings.ModeWallpaperLayer);
                return;
            }
            base.OnFormClosing(e);
        }

        public void ExitApplication()
        {
            _exitingExplicitly = true;
            try
            {
                _wallpaperGuardTimer.Stop();
                _wallpaperGuardTimer.Dispose();
                if (IsHandleCreated)
                {
                    DesktopEmbedder.UnregisterHotKey(Handle, HotKeyToggleId);
                    DesktopEmbedder.UnregisterHotKey(Handle, HotKeyPrivacyId);
                }
            }
            catch
            {
            }
            try
            {
                DesktopEmbedder.DetachFromDesktop(this);
            }
            catch
            {
            }
            try
            {
                if (_desktopNavBar != null && !_desktopNavBar.IsDisposed)
                {
                    _desktopNavBar.Close();
                    _desktopNavBar.Dispose();
                }
                if (_taskbarWidget != null && !_taskbarWidget.IsDisposed)
                {
                    _taskbarWidget.Close();
                    _taskbarWidget.Dispose();
                }
            }
            catch
            {
            }
            try
            {
                if (_trayIcon != null)
                {
                    _trayIcon.Visible = false;
                    _trayIcon.Dispose();
                }
            }
            catch
            {
            }
            _backendLauncher.ShutdownOwnedBackend();
            Application.Exit();
        }

        private static double GetDouble(Dictionary<string, object> d, string k, double defVal)
        {
            if (!d.ContainsKey(k) || d[k] == null) return defVal;
            double v;
            return double.TryParse(Convert.ToString(d[k]), out v) ? v : defVal;
        }

        private static bool GetBool(Dictionary<string, object> d, string k, bool defVal)
        {
            if (!d.ContainsKey(k) || d[k] == null) return defVal;
            bool v;
            return bool.TryParse(Convert.ToString(d[k]), out v) ? v : defVal;
        }

        private static string GetString(Dictionary<string, object> d, string k, string defVal)
        {
            if (!d.ContainsKey(k) || d[k] == null) return defVal;
            return Convert.ToString(d[k]);
        }
    }
}
