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
        private readonly ContextMenuStrip _menu;
        private readonly TaskbarWidgetForm _taskbarWidget;
        private readonly JavaScriptSerializer _json;
        private readonly Timer _wallpaperGuardTimer;

        private ToolStripMenuItem _miToggleFront;
        private ToolStripMenuItem _miModeInteractive;
        private ToolStripMenuItem _miModeWallpaper;
        private ToolStripMenuItem _miModeNormal;
        private ToolStripMenuItem _miTaskbarWidget;
        private ToolStripMenuItem _miDockRight;
        private ToolStripMenuItem _miDockLeft;
        private ToolStripMenuItem _miDockCenterLeft;
        private ToolStripMenuItem _miPrivacyMode;
        private ToolStripMenuItem _miEcoMode;
        private ToolStripMenuItem _miAutoStart;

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

            _menu = BuildContextMenu();
            _taskbarWidget = new TaskbarWidgetForm(_menu, _settings.TaskbarDockMode, _settings.TaskbarCustomX, _settings.ShowTaskbarWidget);
            _taskbarWidget.ToggleMainRequested += OnToggleFrontRequested;
            _taskbarWidget.CustomPositionCommitted += OnTaskbarCustomXCommitted;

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

        private ContextMenuStrip BuildContextMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();

            _miToggleFront = new ToolStripMenuItem("🖥️ 浮到最前操作看板 (Alt+Shift+W)", null, OnToggleFrontRequested);
            menu.Items.Add(_miToggleFront);
            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem modeRoot = new ToolStripMenuItem("🧩 桌面嵌入形态");
            _miModeWallpaper = new ToolStripMenuItem("🖼️ 嵌入桌面壁纸底层（推荐：桌面图标在上方可点击）", null, delegate { SwitchWindowMode(AppSettings.ModeWallpaperLayer); });
            _miModeNormal = new ToolStripMenuItem("🪟 独立标准窗口（常规窗口）", null, delegate { SwitchWindowMode(AppSettings.ModeNormalWindow); });
            _miModeInteractive = new ToolStripMenuItem("🖥️ 桌面可交互铺满（置底但不穿透图标）", null, delegate { SwitchWindowMode(AppSettings.ModeDesktopInteractive); });
            modeRoot.DropDownItems.Add(_miModeWallpaper);
            modeRoot.DropDownItems.Add(_miModeNormal);
            modeRoot.DropDownItems.Add(_miModeInteractive);
            menu.Items.Add(modeRoot);

            ToolStripMenuItem pageRoot = new ToolStripMenuItem("🧭 打开指定页面");
            pageRoot.DropDownItems.Add(new ToolStripMenuItem("今日实时双表盘", null, delegate { NavigateWebPage("today"); }));
            pageRoot.DropDownItems.Add(new ToolStripMenuItem("月度工资总览", null, delegate { NavigateWebPage("month"); }));
            pageRoot.DropDownItems.Add(new ToolStripMenuItem("算账与攒钱计划", null, delegate { NavigateWebPage("finance"); }));
            pageRoot.DropDownItems.Add(new ToolStripMenuItem("皮肤与 24 种风格", null, delegate { NavigateWebPage("theme"); }));
            pageRoot.DropDownItems.Add(new ToolStripMenuItem("工资与排班设置", null, delegate { NavigateWebPage("settings"); }));
            menu.Items.Add(pageRoot);

            menu.Items.Add(new ToolStripMenuItem("📐 调整表盘位置与大小", null, delegate { CallWebAction("toggleLayoutEdit", null, true); }));
            menu.Items.Add(new ToolStripMenuItem("➡️ 躲开左侧桌面图标布局", null, delegate { CallWebAction("applyAvoidLeftLayout", null, false); }));
            menu.Items.Add(new ToolStripMenuItem("🎨 换下一张壁纸", null, delegate { CallWebAction("nextWallpaper", null, false); }));
            menu.Items.Add(new ToolStripMenuItem("☀️ 打开今日签到 (+20元)", null, delegate { CallWebAction("openCheckIn", null, true); }));
            menu.Items.Add(new ToolStripSeparator());

            _miPrivacyMode = new ToolStripMenuItem("🙈 隐私打码模式 / 老板键 (Alt+Shift+P)", null, delegate { CallWebAction("togglePrivacy", null, false); });
            menu.Items.Add(_miPrivacyMode);
            _miEcoMode = new ToolStripMenuItem("🔋 省电降帧模式", null, delegate { CallWebAction("toggleEcoMode", null, false); });
            menu.Items.Add(_miEcoMode);

            _miTaskbarWidget = new ToolStripMenuItem("📊 显示底部任务栏实时小条", null, OnToggleTaskbarWidget);
            menu.Items.Add(_miTaskbarWidget);

            ToolStripMenuItem dockRoot = new ToolStripMenuItem("↔️ 任务栏小条停靠位置");
            _miDockRight = new ToolStripMenuItem("靠右停靠（默认）", null, delegate { SetTaskbarDockMode("right"); });
            _miDockLeft = new ToolStripMenuItem("靠左停靠", null, delegate { SetTaskbarDockMode("left"); });
            _miDockCenterLeft = new ToolStripMenuItem("居中偏左", null, delegate { SetTaskbarDockMode("center_left"); });
            dockRoot.DropDownItems.Add(_miDockRight);
            dockRoot.DropDownItems.Add(_miDockLeft);
            dockRoot.DropDownItems.Add(_miDockCenterLeft);
            menu.Items.Add(dockRoot);

            _miAutoStart = new ToolStripMenuItem("🚀 开机自动启动", null, OnToggleAutoStart);
            menu.Items.Add(_miAutoStart);
            menu.Items.Add(new ToolStripSeparator());

            menu.Items.Add(new ToolStripMenuItem("🔄 刷新看板网页", null, delegate { ReloadWebPage(); }));
            menu.Items.Add(new ToolStripMenuItem("❌ 退出桌面看板", null, delegate { ExitApplication(); }));
            return menu;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            ApplyConfiguredWindowMode();
            _taskbarWidget.Show();
            _taskbarWidget.SetEnabledVisible(_settings.ShowTaskbarWidget);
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
            catch
            {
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
                payload["autoStart"] = AppSettings.IsAutoStartEnabled();
                string jsonStr = _json.Serialize(payload);
                string script = string.Format("window.__salaryDesktopAction && window.__salaryDesktopAction('syncClientState', {0});", jsonStr);
                _webView.CoreWebView2.ExecuteScriptAsync(script);
            }
            catch
            {
            }
        }

        private void CallWebAction(string action, string arg, bool bringFrontIfNeeded)
        {
            if (bringFrontIfNeeded && _settings.WindowMode != AppSettings.ModeNormalWindow && !_isTemporarilyRaised)
            {
                _isTemporarilyRaised = true;
                DesktopEmbedder.BringTemporarilyToFront(this);
                RefreshMenuChecks();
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
            RefreshMenuChecks();
            SyncClientStateToWeb();
        }

        private void ApplyConfiguredWindowMode()
        {
            if (_settings.WindowMode == AppSettings.ModeWallpaperLayer)
            {
                bool ok = DesktopEmbedder.ApplyWallpaperLayerMode(this);
                if (!ok)
                {
                    _settings.WindowMode = AppSettings.ModeDesktopInteractive;
                    _settings.Save();
                    DesktopEmbedder.ApplyInteractiveDesktopMode(this);
                }
                else if (!_balloonShown)
                {
                    _balloonShown = true;
                    try
                    {
                        _trayIcon.ShowBalloonTip(3500,
                            "实时工资看板已嵌入壁纸层",
                            "桌面上的软件图标都正常浮在上方可直接双击；想操作导航条或换壁纸，点一下底部任务栏金额小条或按 Alt+Shift+W 即可浮上来！",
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
                DesktopEmbedder.ApplyInteractiveDesktopMode(this);
            }
        }

        private void OnWallpaperGuardTick(object sender, EventArgs e)
        {
            if (_exitingExplicitly || !IsHandleCreated) return;
            if (!_isTemporarilyRaised && _settings.WindowMode == AppSettings.ModeWallpaperLayer && !DesktopEmbedder.IsAttachedToDesktop(this))
            {
                DesktopEmbedder.ApplyWallpaperLayerMode(this);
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
                DesktopEmbedder.BringTemporarilyToFront(this);
            }
            RefreshMenuChecks();
            SyncClientStateToWeb();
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

        private void OnToggleAutoStart(object sender, EventArgs e)
        {
            bool target = !AppSettings.IsAutoStartEnabled();
            AppSettings.SetAutoStart(target, Application.ExecutablePath);
            RefreshMenuChecks();
            SyncClientStateToWeb();
        }

        private void RefreshMenuChecks()
        {
            _miModeInteractive.Checked = _settings.WindowMode == AppSettings.ModeDesktopInteractive;
            _miModeWallpaper.Checked = _settings.WindowMode == AppSettings.ModeWallpaperLayer;
            _miModeNormal.Checked = _settings.WindowMode == AppSettings.ModeNormalWindow;
            _miTaskbarWidget.Checked = _settings.ShowTaskbarWidget;
            _miDockRight.Checked = _settings.TaskbarDockMode == "right";
            _miDockLeft.Checked = _settings.TaskbarDockMode == "left";
            _miDockCenterLeft.Checked = _settings.TaskbarDockMode == "center_left";
            _miPrivacyMode.Checked = _lastPrivacyMode;
            _miEcoMode.Checked = _lastEcoMode;
            _miAutoStart.Checked = AppSettings.IsAutoStartEnabled();

            if (_settings.WindowMode == AppSettings.ModeNormalWindow)
            {
                _miToggleFront.Text = "🖥️ 显示主看板窗口 (Alt+Shift+W)";
            }
            else
            {
                _miToggleFront.Text = _isTemporarilyRaised
                    ? "📌 贴回壁纸底层（露出桌面图标） (Alt+Shift+W)"
                    : "🖥️ 浮到最前操作看板 (Alt+Shift+W)";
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
