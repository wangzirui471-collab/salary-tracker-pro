using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace SalaryTrackerDesktop
{
    public sealed class TrayMenuCallbacks
    {
        public Action ToggleFront;
        public Action<string> SwitchWindowMode;
        public Action<string> NavigateWebPage;
        public Action<string, string, bool> CallWebAction;
        public Action ToggleDesktopNavBar;
        public Action ToggleTaskbarWidget;
        public Action<string> SetTaskbarDockMode;
        public Action<int> SwitchTargetMonitor;
        public Action OpenUserDataFolder;
        public Action ToggleAutoStart;
        public Action ReloadWebPage;
        public Action ExitApplication;
    }

    public sealed class TrayMenuBuilder
    {
        private readonly ContextMenuStrip _menu;
        private readonly ToolStripMenuItem _miToggleFront;
        private readonly ToolStripMenuItem _miModeInteractive;
        private readonly ToolStripMenuItem _miModeWallpaper;
        private readonly ToolStripMenuItem _miModeNormal;
        private readonly ToolStripMenuItem _miDesktopNavBar;
        private readonly ToolStripMenuItem _miTaskbarWidget;
        private readonly ToolStripMenuItem _miDockRight;
        private readonly ToolStripMenuItem _miDockLeft;
        private readonly ToolStripMenuItem _miDockCenterLeft;
        private readonly ToolStripMenuItem _miPrivacyMode;
        private readonly ToolStripMenuItem _miEcoMode;
        private readonly ToolStripMenuItem _miAutoStart;
        private readonly List<ToolStripMenuItem> _monitorItems = new List<ToolStripMenuItem>();

        public ContextMenuStrip Menu
        {
            get { return _menu; }
        }

        public TrayMenuBuilder(TrayMenuCallbacks cb)
        {
            _menu = new ContextMenuStrip();

            _miToggleFront = new ToolStripMenuItem("🖥️ 浮到最前操作看板 (Alt+Shift+W)", null, delegate { cb.ToggleFront(); });
            _menu.Items.Add(_miToggleFront);
            _menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem modeRoot = new ToolStripMenuItem("🧩 桌面嵌入形态");
            _miModeWallpaper = new ToolStripMenuItem("🖼️ 嵌入桌面壁纸底层（推荐：桌面图标在上方可点击）", null, delegate { cb.SwitchWindowMode(AppSettings.ModeWallpaperLayer); });
            _miModeNormal = new ToolStripMenuItem("🪟 独立标准窗口（常规窗口）", null, delegate { cb.SwitchWindowMode(AppSettings.ModeNormalWindow); });
            _miModeInteractive = new ToolStripMenuItem("🖥️ 桌面可交互铺满（置底但不穿透图标）", null, delegate { cb.SwitchWindowMode(AppSettings.ModeDesktopInteractive); });
            modeRoot.DropDownItems.Add(_miModeWallpaper);
            modeRoot.DropDownItems.Add(_miModeNormal);
            modeRoot.DropDownItems.Add(_miModeInteractive);
            _menu.Items.Add(modeRoot);

            ToolStripMenuItem pageRoot = new ToolStripMenuItem("🧭 打开指定页面");
            pageRoot.DropDownItems.Add(new ToolStripMenuItem("今日实时双表盘", null, delegate { cb.NavigateWebPage("today"); }));
            pageRoot.DropDownItems.Add(new ToolStripMenuItem("月度工资总览", null, delegate { cb.NavigateWebPage("month"); }));
            pageRoot.DropDownItems.Add(new ToolStripMenuItem("算账与攒钱计划", null, delegate { cb.NavigateWebPage("finance"); }));
            pageRoot.DropDownItems.Add(new ToolStripMenuItem("皮肤与高定主题", null, delegate { cb.NavigateWebPage("theme"); }));
            pageRoot.DropDownItems.Add(new ToolStripMenuItem("工资与排班设置", null, delegate { cb.NavigateWebPage("settings"); }));
            _menu.Items.Add(pageRoot);

            _menu.Items.Add(new ToolStripMenuItem("📐 调整表盘位置与大小", null, delegate { cb.CallWebAction("toggleLayoutEdit", null, true); }));
            _menu.Items.Add(new ToolStripMenuItem("➡️ 躲开左侧桌面图标布局", null, delegate { cb.CallWebAction("applyAvoidLeftLayout", null, false); }));
            _menu.Items.Add(new ToolStripMenuItem("🎨 换下一张壁纸", null, delegate { cb.CallWebAction("nextWallpaper", null, false); }));
            _menu.Items.Add(new ToolStripMenuItem("☀️ 打开今日签到", null, delegate { cb.CallWebAction("openCheckIn", null, true); }));
            _menu.Items.Add(new ToolStripSeparator());

            _miPrivacyMode = new ToolStripMenuItem("🙈 隐私打码模式 / 老板键 (Alt+Shift+P)", null, delegate { cb.CallWebAction("togglePrivacy", null, false); });
            _menu.Items.Add(_miPrivacyMode);
            _miEcoMode = new ToolStripMenuItem("🔋 省电降帧模式", null, delegate { cb.CallWebAction("toggleEcoMode", null, false); });
            _menu.Items.Add(_miEcoMode);

            _miDesktopNavBar = new ToolStripMenuItem("🧭 显示桌面顶部可点击操作条", null, delegate { cb.ToggleDesktopNavBar(); });
            _menu.Items.Add(_miDesktopNavBar);
            _miTaskbarWidget = new ToolStripMenuItem("📊 显示底部任务栏实时小条", null, delegate { cb.ToggleTaskbarWidget(); });
            _menu.Items.Add(_miTaskbarWidget);

            ToolStripMenuItem dockRoot = new ToolStripMenuItem("↔️ 任务栏小条停靠位置");
            _miDockRight = new ToolStripMenuItem("靠右停靠（默认）", null, delegate { cb.SetTaskbarDockMode("right"); });
            _miDockLeft = new ToolStripMenuItem("靠左停靠", null, delegate { cb.SetTaskbarDockMode("left"); });
            _miDockCenterLeft = new ToolStripMenuItem("居中偏左", null, delegate { cb.SetTaskbarDockMode("center_left"); });
            dockRoot.DropDownItems.Add(_miDockRight);
            dockRoot.DropDownItems.Add(_miDockLeft);
            dockRoot.DropDownItems.Add(_miDockCenterLeft);
            _menu.Items.Add(dockRoot);

            Screen[] screens = Screen.AllScreens;
            if (screens != null && screens.Length > 1)
            {
                ToolStripMenuItem monRoot = new ToolStripMenuItem("🖥️ 投放显示器");
                for (int i = 0; i < screens.Length; i++)
                {
                    int monIdx = i;
                    string label = string.Format("显示器 {0} ({1}×{2}){3}",
                        i + 1, screens[i].Bounds.Width, screens[i].Bounds.Height, screens[i].Primary ? " [主屏]" : "");
                    ToolStripMenuItem miMon = new ToolStripMenuItem(label, null, delegate { cb.SwitchTargetMonitor(monIdx); });
                    miMon.Tag = monIdx;
                    _monitorItems.Add(miMon);
                    monRoot.DropDownItems.Add(miMon);
                }
                _menu.Items.Add(monRoot);
            }

            _menu.Items.Add(new ToolStripMenuItem("📂 打开本地数据文件夹", null, delegate { cb.OpenUserDataFolder(); }));
            _miAutoStart = new ToolStripMenuItem("🚀 开机自动启动", null, delegate { cb.ToggleAutoStart(); });
            _menu.Items.Add(_miAutoStart);
            _menu.Items.Add(new ToolStripSeparator());

            _menu.Items.Add(new ToolStripMenuItem("🔄 刷新看板网页", null, delegate { cb.ReloadWebPage(); }));
            _menu.Items.Add(new ToolStripMenuItem("❌ 退出桌面看板", null, delegate { cb.ExitApplication(); }));
        }

        public void RefreshChecks(AppSettings settings, bool isTemporarilyRaised, bool privacyMode, bool ecoMode)
        {
            _miModeInteractive.Checked = settings.WindowMode == AppSettings.ModeDesktopInteractive;
            _miModeWallpaper.Checked = settings.WindowMode == AppSettings.ModeWallpaperLayer;
            _miModeNormal.Checked = settings.WindowMode == AppSettings.ModeNormalWindow;
            _miDesktopNavBar.Checked = settings.ShowDesktopNavBar;
            _miTaskbarWidget.Checked = settings.ShowTaskbarWidget;
            _miDockRight.Checked = settings.TaskbarDockMode == "right";
            _miDockLeft.Checked = settings.TaskbarDockMode == "left";
            _miDockCenterLeft.Checked = settings.TaskbarDockMode == "center_left";
            _miPrivacyMode.Checked = privacyMode;
            _miEcoMode.Checked = ecoMode;
            _miAutoStart.Checked = AppSettings.IsAutoStartEnabled();

            for (int i = 0; i < _monitorItems.Count; i++)
            {
                int idx = (int)_monitorItems[i].Tag;
                _monitorItems[i].Checked = (idx == settings.TargetMonitorIndex);
            }

            if (settings.WindowMode == AppSettings.ModeNormalWindow)
            {
                _miToggleFront.Text = "🖥️ 显示主看板窗口 (Alt+Shift+W)";
            }
            else
            {
                _miToggleFront.Text = isTemporarilyRaised
                    ? "📌 贴回壁纸底层（露出桌面图标） (Alt+Shift+W)"
                    : "🖥️ 浮到最前操作看板 (Alt+Shift+W)";
            }
        }
    }
}
