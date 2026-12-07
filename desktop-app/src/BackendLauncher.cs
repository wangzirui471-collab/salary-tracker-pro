using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Threading;

namespace SalaryTrackerDesktop
{
    public sealed class BackendLauncher
    {
        public const string LocalDesktopUrl = "http://localhost:8080/?mode=desktop&client=winapp";
        public const string OnlineDesktopUrl = "https://wangzirui471-collab.github.io/salary-tracker-pro/?mode=desktop&client=winapp";
        private const string HealthUrl = "http://127.0.0.1:8080/api/state";

        private Process _ownedBackendProcess;

        public string LastBackendModeText { get; private set; }

        public BackendLauncher()
        {
            LastBackendModeText = "在线网页版";
        }

        public static bool IsLocalBackendAlive(int timeoutMs)
        {
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(HealthUrl);
                req.Method = "GET";
                req.Timeout = timeoutMs;
                req.ReadWriteTimeout = timeoutMs;
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    return (int)resp.StatusCode >= 200 && (int)resp.StatusCode < 300;
                }
            }
            catch
            {
                return false;
            }
        }

        public string ResolveStartUrl(bool preferLocal, bool tryAutoStart)
        {
            if (!preferLocal)
            {
                LastBackendModeText = "在线网页版";
                return OnlineDesktopUrl;
            }

            if (IsLocalBackendAlive(700))
            {
                LastBackendModeText = "本机服务端已连接";
                return LocalDesktopUrl;
            }

            if (tryAutoStart && TryStartLocalBackend())
            {
                for (int i = 0; i < 24; i++)
                {
                    if (IsLocalBackendAlive(500))
                    {
                        LastBackendModeText = "本机服务端已自动启动";
                        return LocalDesktopUrl;
                    }
                    Thread.Sleep(250);
                }
            }

            LastBackendModeText = "已自动切换在线版";
            return OnlineDesktopUrl;
        }

        public static string FindBackendJarPath()
        {
            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] candidates = new string[]
            {
                Path.GetFullPath(Path.Combine(exeDir, @"..\..\backend\target\salary-tracker-backend-1.0.0.jar")),
                Path.GetFullPath(Path.Combine(exeDir, @"..\backend\target\salary-tracker-backend-1.0.0.jar")),
                Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, @"backend\target\salary-tracker-backend-1.0.0.jar")),
                @"C:\Users\21203\.gemini\antigravity\scratch\salary-tracker-pro\backend\target\salary-tracker-backend-1.0.0.jar"
            };

            for (int i = 0; i < candidates.Length; i++)
            {
                if (File.Exists(candidates[i]))
                {
                    return candidates[i];
                }
            }
            return null;
        }

        private static string FindJavawExecutable()
        {
            string javaHome = Environment.GetEnvironmentVariable("JAVA_HOME");
            if (!string.IsNullOrEmpty(javaHome))
            {
                string candidate = Path.Combine(javaHome, "bin", "javaw.exe");
                if (File.Exists(candidate)) return candidate;
                string javaCandidate = Path.Combine(javaHome, "bin", "java.exe");
                if (File.Exists(javaCandidate)) return javaCandidate;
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

        private bool TryStartLocalBackend()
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
                psi.Arguments = string.Format("-jar \"{0}\"", jarPath);
                psi.WorkingDirectory = string.IsNullOrEmpty(backendRoot) ? targetDir : backendRoot;
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                psi.EnvironmentVariables["SALARY_DATA_DIR"] = AppSettings.GetUserDocumentsDataDir();

                _ownedBackendProcess = Process.Start(psi);
                return _ownedBackendProcess != null;
            }
            catch
            {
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
