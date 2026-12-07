using System;
using System.IO;
using System.Text;

namespace SalaryTrackerDesktop
{
    public static class AppLogger
    {
        private const long MaxLogBytes = 512 * 1024;
        private static readonly object SyncLock = new object();

        public static string GetLogFilePath()
        {
            return Path.Combine(AppSettings.GetDataDirectory(), "desktop.log");
        }

        public static void Info(string message)
        {
            Write("INFO", message, null);
        }

        public static void Warn(string message)
        {
            Write("WARN", message, null);
        }

        public static void Warn(string message, Exception ex)
        {
            Write("WARN", message, ex);
        }

        public static void Error(string message, Exception ex)
        {
            Write("ERROR", message, ex);
        }

        private static void Write(string level, string message, Exception ex)
        {
            try
            {
                lock (SyncLock)
                {
                    string dir = AppSettings.GetDataDirectory();
                    if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    string path = GetLogFilePath();
                    if (File.Exists(path))
                    {
                        FileInfo fi = new FileInfo(path);
                        if (fi.Length > MaxLogBytes)
                        {
                            string oldPath = path + ".old";
                            if (File.Exists(oldPath)) File.Delete(oldPath);
                            File.Move(path, oldPath);
                        }
                    }

                    string line = string.Format("[{0}] [{1}] {2}",
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), level, message ?? "");
                    if (ex != null)
                    {
                        line = line + " | " + ex.GetType().Name + ": " + ex.Message;
                    }
                    File.AppendAllText(path, line + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch
            {
                // 日志模块本身禁止反向抛出异常干扰桌面主界面
            }
        }
    }
}
