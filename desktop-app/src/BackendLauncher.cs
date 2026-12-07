using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace SalaryTrackerDesktop
{
    public sealed class BackendLauncher
    {
        public const int DefaultPort = 8080;
        public const string LocalDesktopUrl = "http://localhost:8080/?mode=desktop&client=winapp";

        private Process _ownedBackendProcess;

        public string LastBackendModeText { get; private set; }
        public int ActivePort { get; private set; }

        public BackendLauncher()
        {
            LastBackendModeText = "准备本机服务";
            ActivePort = DefaultPort;
        }

        public static string BuildDesktopUrl(int port)
        {
            return string.Format("http://localhost:{0}/?mode=desktop&client=winapp", port);
        }

        private static string BuildHealthUrl(int port)
        {
            return string.Format("http://127.0.0.1:{0}/api/state", port);
        }

        public static bool IsLocalBackendAlive(int timeoutMs)
        {
            return IsSalaryBackendAliveAtPort(DefaultPort, timeoutMs);
        }

        public static bool IsSalaryBackendAliveAtPort(int port, int timeoutMs)
        {
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(BuildHealthUrl(port));
                req.Method = "GET";
                req.Timeout = timeoutMs;
                req.ReadWriteTimeout = timeoutMs;
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    if ((int)resp.StatusCode < 200 || (int)resp.StatusCode >= 300) return false;
                    Stream stream = resp.GetResponseStream();
                    if (stream == null) return false;
                    using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                    {
                        string body = reader.ReadToEnd();
                        // 确认确实是“实时工资看板”接口，防止 8080 被其他本地软件误认
                        return body.IndexOf("todayDateKey", StringComparison.OrdinalIgnoreCase) >= 0 ||
                               body.IndexOf("storagePath", StringComparison.OrdinalIgnoreCase) >= 0;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.Warn("启动本机后端服务进程失败", ex);
                return false;
            }
        }

        private static bool IsTcpPortInUse(int port)
        {
            try
            {
                IPGlobalProperties props = IPGlobalProperties.GetIPGlobalProperties();
                IPEndPoint[] listeners = props.GetActiveTcpListeners();
                for (int i = 0; i < listeners.Length; i++)
                {
                    if (listeners[i].Port == port) return true;
                }
            }
            catch
            {
            }

            try
            {
                using (TcpClient client = new TcpClient())
                {
                    IAsyncResult ar = client.BeginConnect("127.0.0.1", port, null, null);
                    bool ok = ar.AsyncWaitHandle.WaitOne(120, false);
                    if (ok && client.Connected)
                    {
                        client.EndConnect(ar);
                        return true;
                    }
                }
            }
            catch
            {
            }
            return false;
        }

        private static int FindAvailablePort(int preferredStart, int maxPort)
        {
            for (int p = preferredStart; p <= maxPort; p++)
            {
                if (!IsTcpPortInUse(p)) return p;
            }
            return preferredStart;
        }

        public string ResolveStartUrl(bool preferLocal, bool tryAutoStart)
        {
            // 先扫描常用端口上是否已有正在运行的实时工资看板后端
            for (int p = DefaultPort; p <= 8090; p++)
            {
                if (IsSalaryBackendAliveAtPort(p, p == DefaultPort ? 650 : 220))
                {
                    ActivePort = p;
                    LastBackendModeText = p == DefaultPort
                        ? "本机服务端已连接"
                        : string.Format("本机服务已连接 (:{0})", p);
                    return BuildDesktopUrl(p);
                }
            }

            if (tryAutoStart)
            {
                int targetPort = IsTcpPortInUse(DefaultPort)
                    ? FindAvailablePort(DefaultPort + 1, 8099)
                    : DefaultPort;

                if (TryStartLocalBackend(targetPort))
                {
                    for (int i = 0; i < 32; i++)
                    {
                        if (IsSalaryBackendAliveAtPort(targetPort, 450))
                        {
                            ActivePort = targetPort;
                            LastBackendModeText = targetPort == DefaultPort
                                ? "本机服务端已自动启动"
                                : string.Format("避让端口冲突，已启动于 :{0}", targetPort);
                            return BuildDesktopUrl(targetPort);
                        }
                        Thread.Sleep(250);
                    }
                }
            }

            LastBackendModeText = "本地服务未就绪（引导页）";
            return WriteFallbackGuideHtml(preferLocal);
        }

        private static string WriteFallbackGuideHtml(bool preferLocal)
        {
            try
            {
                string dir = AppSettings.GetDataDirectory();
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string filePath = Path.Combine(dir, "offline-fallback.html");
                string jarHint = FindBackendJarPath();
                string hintDetail = string.IsNullOrEmpty(jarHint)
                    ? "未在程序附近找到 salary-tracker-backend-1.0.0.jar 服务包。"
                    : string.Format("已找到服务包：{0}，请确认本机已安装 Java 17 或以上运行环境（javaw.exe）。", jarHint);

                string html = "<!DOCTYPE html><html lang='zh-CN'><head><meta charset='utf-8'/><title>实时工资看板 - 本地服务提示</title>"
                    + "<style>body{margin:0;min-height:100vh;display:grid;place-items:center;background:#0b1120;color:#e2e8f0;font-family:'Microsoft YaHei',sans-serif;}"
                    + ".card{max-width:520px;padding:28px 32px;border-radius:20px;background:rgba(30,41,59,.88);border:1px solid rgba(56,189,248,.35);box-shadow:0 24px 60px rgba(0,0,0,.5);line-height:1.7;}"
                    + "h2{margin:0 0 12px;color:#38bdf8;font-size:20px;}p{margin:8px 0;font-size:14px;color:#cbd5e1;}"
                    + ".tip{margin-top:14px;padding:12px 14px;border-radius:12px;background:rgba(15,23,42,.7);font-size:13px;word-break:break-all;}"
                    + "button{margin-top:18px;padding:9px 18px;border-radius:10px;border:none;background:#38bdf8;color:#0f172a;font-weight:700;cursor:pointer;}</style>"
                    + "</head><body><div class='card'><h2>💼 实时工资看板 · 本机服务暂未启动</h2>"
                    + "<p>当前本地 8080～8099 端口均未检测到已启动的工资看板服务端，程序已安全切换为本地引导页（不再跳转外部失效链接）。</p>"
                    + "<div class='tip'>" + EscapeHtml(hintDetail)
                    + (preferLocal ? "" : "<br/>提示：可在托盘右键菜单中确认使用本机服务。") + "</div>"
                    + "<button onclick=\"location.href='http://localhost:8080/?mode=desktop&client=winapp'\">🔄 尝试重新连接 localhost:8080</button>"
                    + "</div></body></html>";

                File.WriteAllText(filePath, html, Encoding.UTF8);
                return new Uri(filePath).AbsoluteUri;
            }
            catch (Exception ex)
            {
                AppLogger.Warn("清理旧兜底页失败，使用默认本机地址", ex);
                return LocalDesktopUrl;
            }
        }

        private static string EscapeHtml(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            return text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
        }

        public static string FindBackendJarPath()
        {
            string envJar = Environment.GetEnvironmentVariable("SALARY_BACKEND_JAR");
            if (!string.IsNullOrEmpty(envJar) && File.Exists(envJar))
            {
                return envJar;
            }

            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] candidates = new string[]
            {
                Path.GetFullPath(Path.Combine(exeDir, "salary-tracker-backend-1.0.0.jar")),
                Path.GetFullPath(Path.Combine(exeDir, @"..\..\backend\target\salary-tracker-backend-1.0.0.jar")),
                Path.GetFullPath(Path.Combine(exeDir, @"..\backend\target\salary-tracker-backend-1.0.0.jar")),
                Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, @"backend\target\salary-tracker-backend-1.0.0.jar"))
            };

            for (int i = 0; i < candidates.Length; i++)
            {
                if (File.Exists(candidates[i]))
                {
                    return candidates[i];
                }
            }
            return "";
        }

        public static string FindJavawExecutable()
        {
            string javaHome = Environment.GetEnvironmentVariable("JAVA_HOME");
            if (!string.IsNullOrEmpty(javaHome))
            {
                string cand = Path.Combine(javaHome, "bin", "javaw.exe");
                if (File.Exists(cand)) return cand;
            }

            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string[] dirs = new string[]
            {
                Path.Combine(programFiles, "Eclipse Adoptium"),
                Path.Combine(programFiles, "Java")
            };
            for (int i = 0; i < dirs.Length; i++)
            {
                if (Directory.Exists(dirs[i]))
                {
                    try
                    {
                        string[] found = Directory.GetFiles(dirs[i], "javaw.exe", SearchOption.AllDirectories);
                        if (found != null && found.Length > 0)
                        {
                            return found[0];
                        }
                    }
                    catch
                    {
                    }
                }
            }
            return "javaw.exe";
        }

        private bool TryStartLocalBackend(int port)
        {
            try
            {
                string jarPath = FindBackendJarPath();
                if (string.IsNullOrEmpty(jarPath))
                {
                    return false;
                }
                string targetDir = Path.GetDirectoryName(jarPath);
                string backendRoot = Path.GetDirectoryName(targetDir);
                string javaw = FindJavawExecutable();

                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = javaw;
                psi.Arguments = string.Format("-Xms32m -Xmx128m -XX:+UseSerialGC -jar \"{0}\" --server.port={1}", jarPath, port);
                psi.WorkingDirectory = string.IsNullOrEmpty(backendRoot) ? targetDir : backendRoot;
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                psi.EnvironmentVariables["SALARY_DATA_DIR"] = AppSettings.GetUserDocumentsDataDir();

                _ownedBackendProcess = Process.Start(psi);
                return _ownedBackendProcess != null;
            }
            catch (Exception ex)
            {
                AppLogger.Warn("启动本机后端服务进程失败", ex);
                return false;
            }
        }

        public void ShutdownOwnedBackend()
        {
            try
            {
                if (_ownedBackendProcess != null && !_ownedBackendProcess.HasExited)
                {
                    _ownedBackendProcess.Kill();
                }
            }
            catch
            {
            }
            finally
            {
                _ownedBackendProcess = null;
            }
        }
    }
}
