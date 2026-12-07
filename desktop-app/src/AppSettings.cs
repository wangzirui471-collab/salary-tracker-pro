using System;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace SalaryTrackerDesktop
{
    public sealed class AppSettings
    {
        public const int CurrentSettingsVersion = 2;
        public const string ModeDesktopInteractive = "desktop_interactive";
        public const string ModeWallpaperLayer = "wallpaper_layer";
        public const string ModeNormalWindow = "normal_window";
        private const string AutoStartRegKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AutoStartValueName = "SalaryTrackerProDesktop";

        public string WindowMode { get; set; }
        public int SettingsVersion { get; set; }
        public bool ShowTaskbarWidget { get; set; }
        public int TaskbarCustomX { get; set; }
        public string TaskbarDockMode { get; set; }
        public bool ShowDesktopNavBar { get; set; }
        public int NavBarCustomX { get; set; }
        public int NavBarCustomY { get; set; }
        public int TargetMonitorIndex { get; set; }
        public bool PreferLocalBackend { get; set; }

        public AppSettings()
        {
            WindowMode = ModeWallpaperLayer;
            SettingsVersion = 0;
            ShowTaskbarWidget = true;
            TaskbarCustomX = -1;
            TaskbarDockMode = "right";
            ShowDesktopNavBar = true;
            NavBarCustomX = -1;
            NavBarCustomY = -1;
            TargetMonitorIndex = 0;
            PreferLocalBackend = true;
        }

        public static AppSettings CreateDefault()
        {
            AppSettings s = new AppSettings();
            s.WindowMode = ModeWallpaperLayer;
            s.SettingsVersion = CurrentSettingsVersion;
            s.ShowDesktopNavBar = true;
            s.NavBarCustomX = -1;
            s.NavBarCustomY = -1;
            s.TargetMonitorIndex = 0;
            return s;
        }

        public static string GetUserDocumentsDataDir()
        {
            string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (string.IsNullOrEmpty(docs))
            {
                docs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Documents");
            }
            return Path.Combine(docs, "实时工资看板数据");
        }

        public static string GetUserConfigJsonPath()
        {
            return Path.Combine(GetUserDocumentsDataDir(), "salary-config.json");
        }

        public static string GetDataDirectory()
        {
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(localApp, "SalaryTrackerDesktop");
        }

        public static string GetSettingsFilePath()
        {
            return Path.Combine(GetDataDirectory(), "app-settings.json");
        }

        public static AppSettings Load()
        {
            try
            {
                string path = GetSettingsFilePath();
                if (!File.Exists(path))
                {
                    return CreateDefault();
                }
                string json = File.ReadAllText(path, Encoding.UTF8);
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                AppSettings loaded = serializer.Deserialize<AppSettings>(json);
                if (loaded == null)
                {
                    return CreateDefault();
                }
                if (string.IsNullOrEmpty(loaded.WindowMode) ||
                    (loaded.WindowMode != ModeDesktopInteractive &&
                     loaded.WindowMode != ModeWallpaperLayer &&
                     loaded.WindowMode != ModeNormalWindow))
                {
                    loaded.WindowMode = ModeWallpaperLayer;
                }
                if (string.IsNullOrEmpty(loaded.TaskbarDockMode) ||
                    (loaded.TaskbarDockMode != "right" &&
                     loaded.TaskbarDockMode != "left" &&
                     loaded.TaskbarDockMode != "center_left" &&
                     loaded.TaskbarDockMode != "custom"))
                {
                    loaded.TaskbarDockMode = "right";
                }
                if (loaded.SettingsVersion < CurrentSettingsVersion)
                {
                    loaded.WindowMode = ModeWallpaperLayer;
                    loaded.ShowDesktopNavBar = true;
                    loaded.SettingsVersion = CurrentSettingsVersion;
                    loaded.Save();
                }
                return loaded;
            }
            catch
            {
                return CreateDefault();
            }
        }

        public void Save()
        {
            try
            {
                string dir = GetDataDirectory();
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                string json = serializer.Serialize(this);
                File.WriteAllText(GetSettingsFilePath(), json, Encoding.UTF8);
            }
            catch
            {
            }
        }

        public static bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AutoStartRegKey, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(AutoStartValueName);
                    return val != null && !string.IsNullOrEmpty(val.ToString());
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool SetAutoStart(bool enabled, string exePath)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(AutoStartRegKey))
                {
                    if (key == null) return false;
                    if (enabled)
                    {
                        string quoted = string.Format("\"{0}\"", exePath);
                        key.SetValue(AutoStartValueName, quoted, RegistryValueKind.String);
                    }
                    else
                    {
                        if (key.GetValue(AutoStartValueName) != null)
                        {
                            key.DeleteValue(AutoStartValueName, false);
                        }
                    }
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
