using System;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace SalaryTrackerDesktop
{
    public static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        public static int Main(string[] args)
        {
            if (HasArg(args, "--export-icon"))
            {
                string outPath = args.Length >= 2 ? args[1] : System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app.ico");
                AppIconHelper.SaveIcoFile(outPath);
                return 0;
            }
            if (HasArg(args, "--self-test"))
            {
                return RunSelfTest();
            }

            try
            {
                SetProcessDPIAware();
            }
            catch
            {
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool createdNew;
            using (Mutex singleInstance = new Mutex(true, "Local\\SalaryTrackerProDesktop_SingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show("实时工资看板已经在桌面或右下角托盘运行中！\n可以点击电脑右下角托盘图标或底部任务栏小条呼出看板。",
                        "实时工资看板", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return 0;
                }

                AppSettings settings = AppSettings.Load();
                using (MainForm form = new MainForm(settings))
                {
                    Application.Run(form);
                }
            }
            return 0;
        }

        private static bool HasArg(string[] args, string flag)
        {
            if (args == null) return false;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static int RunSelfTest()
        {
            System.Text.StringBuilder report = new System.Text.StringBuilder();
            Action<string> log = delegate(string line)
            {
                report.AppendLine(line);
                Console.WriteLine(line);
            };
            try
            {
                log("=== 实时工资看板桌面端自检开始 ===");

                AppSettings cfg = AppSettings.Load();
                log(string.Format("[PASS] 配置加载成功: 版本=v{0}, 默认模式={1}, 顶部操作条={2}, 底部小条={3}, 停靠={4}",
                    cfg.SettingsVersion, cfg.WindowMode, cfg.ShowDesktopNavBar, cfg.ShowTaskbarWidget, cfg.TaskbarDockMode));
                log(string.Format("[PASS] 统一本地数据路径: {0}", AppSettings.GetUserConfigJsonPath()));

                bool autoStart = AppSettings.IsAutoStartEnabled();
                log(string.Format("[PASS] 开机自启注册表只读检测: {0}", autoStart ? "已启用" : "未启用(默认)"));

                byte[] ico = AppIconHelper.BuildIcoBytes();
                using (Icon ic = AppIconHelper.CreateManagedAppIcon(32))
                {
                    log(string.Format("[PASS] 品牌图标生成正常: ICO大小={0} 字节, 尺寸={1}x{2}", ico.Length, ic.Width, ic.Height));
                }

                BackendLauncher launcher = new BackendLauncher();
                bool alive = BackendLauncher.IsLocalBackendAlive(400);
                string jar = BackendLauncher.FindBackendJarPath();
                string resolvedUrl = launcher.ResolveStartUrl(true, false);
                log(string.Format("[PASS] 服务端检测正常: 本地存活={0}, Jar存在={1}, 启动地址={2}",
                    alive, !string.IsNullOrEmpty(jar), resolvedUrl));

                Rectangle tb;
                Rectangle nr;
                DesktopEmbedder.GetTaskbarGeometry(out tb, out nr);
                bool occ = DesktopEmbedder.IsDesktopOccluded(IntPtr.Zero, IntPtr.Zero);
                Screen[] allScreens = Screen.AllScreens;
                log(string.Format("[PASS] 桌面与多屏探测完成: 显示器数={0}, 任务栏={1}, 深浅色={2}, 遮挡={3}",
                    allScreens != null ? allScreens.Length : 1, tb, DesktopEmbedder.IsSystemLightTaskbar() ? "浅色" : "深色", occ));

                using (ContextMenuStrip m = new ContextMenuStrip())
                using (TaskbarWidgetForm widget = new TaskbarWidgetForm(m, cfg.TaskbarDockMode, cfg.TaskbarCustomX, false))
                using (DesktopNavBarForm navBar = new DesktopNavBarForm(m, cfg.TargetMonitorIndex, false, cfg.NavBarCustomX, cfg.NavBarCustomY))
                {
                    TelemetrySnapshot snap = new TelemetrySnapshot();
                    snap.TodayEarned = 73.52;
                    snap.TodayTarget = 190.0;
                    snap.MonthEarned = 833.52;
                    snap.StatusText = "测试运行";
                    snap.CountdownDigits = "01:17:46";
                    snap.ProgressPct = 31.5;
                    snap.PrivacyMode = true;
                    widget.UpdateTelemetry(snap);
                    navBar.UpdateThemeAndPrivacy(true, true, false, "#38bdf8", "#6366f1");
                    log("[PASS] 底部任务栏小条与桌面顶部可点击操作条初始化通过");
                }

                string wv2Runtime = CoreWebView2Environment.GetAvailableBrowserVersionString();
                log(string.Format("[PASS] 微软 WebView2 内核与运行时校验通过: 版本={0}, 控件类型={1}",
                    wv2Runtime, typeof(WebView2).FullName));

                log("=== 全部自检项通过 ===");
                string logDir = AppSettings.GetDataDirectory();
                if (!System.IO.Directory.Exists(logDir)) System.IO.Directory.CreateDirectory(logDir);
                System.IO.File.WriteAllText(System.IO.Path.Combine(logDir, "self-test.log"), report.ToString(), System.Text.Encoding.UTF8);
                return 0;
            }
            catch (Exception ex)
            {
                string err = "[FAIL] 自检失败: " + ex.ToString();
                report.AppendLine(err);
                Console.Error.WriteLine(err);
                try
                {
                    string logDir = AppSettings.GetDataDirectory();
                    if (!System.IO.Directory.Exists(logDir)) System.IO.Directory.CreateDirectory(logDir);
                    System.IO.File.WriteAllText(System.IO.Path.Combine(logDir, "self-test.log"), report.ToString(), System.Text.Encoding.UTF8);
                }
                catch { }
                return 1;
            }
        }
    }
}
