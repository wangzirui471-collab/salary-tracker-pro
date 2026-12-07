using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace SalaryTrackerDesktop
{
    public static class DesktopEmbedder
    {
        public static readonly IntPtr HWND_TOP = new IntPtr(0);
        public static readonly IntPtr HWND_BOTTOM = new IntPtr(1);
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);

        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_NOACTIVATE = 0x08000000;
        public const int WS_EX_TOPMOST = 0x00000008;
        public const int WS_EX_LAYERED = 0x00080000;

        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOZORDER = 0x0004;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_SHOWWINDOW = 0x0040;
        public const uint SWP_FRAMECHANGED = 0x0020;

        public const int WM_WINDOWPOSCHANGING = 0x0046;
        public const int WM_SYSCOMMAND = 0x0112;
        public const int SC_MINIMIZE = 0xF020;
        public const int LWA_ALPHA = 0x00000002;

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct WINDOWPOS
        {
            public IntPtr hwnd;
            public IntPtr hwndInsertAfter;
            public int x;
            public int y;
            public int cx;
            public int cy;
            public uint flags;
        }

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string lpszClass, string lpszWindow);

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SendMessageTimeout(
            IntPtr hWnd, uint Msg, UIntPtr wParam, IntPtr lParam,
            uint fuFlags, uint uTimeout, out UIntPtr lpdwResult);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetParent(IntPtr hWndChild, IntPtr hWndNewParent);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr GetParent(IntPtr hWnd);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        public static extern bool ScreenToClient(IntPtr hWnd, ref POINT lpPoint);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr", SetLastError = true)]
        private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr", SetLastError = true)]
        private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint crKey, byte bAlpha, uint dwFlags);

        [DllImport("user32.dll")]
        public static extern bool RedrawWindow(IntPtr hWnd, IntPtr lprcUpdate, IntPtr hrgnUpdate, uint flags);

        public static long GetExStyle(IntPtr hwnd)
        {
            return GetWindowLongPtr64(hwnd, GWL_EXSTYLE).ToInt64();
        }

        public static void SetExStyle(IntPtr hwnd, long exStyle)
        {
            SetWindowLongPtr64(hwnd, GWL_EXSTYLE, new IntPtr(exStyle));
        }

        public static void ApplyToolWindowStyle(IntPtr hwnd, bool layered)
        {
            long style = GetExStyle(hwnd);
            style |= WS_EX_TOOLWINDOW;
            if (layered)
            {
                style |= WS_EX_LAYERED;
            }
            else
            {
                style &= ~((long)WS_EX_LAYERED);
            }
            SetExStyle(hwnd, style);
            if (layered)
            {
                SetLayeredWindowAttributes(hwnd, 0, 255, LWA_ALPHA);
            }
        }

        public static void DetachFromDesktop(Form form)
        {
            if (form == null || !form.IsHandleCreated) return;
            IntPtr hwnd = form.Handle;
            IntPtr currentParent = GetParent(hwnd);
            if (currentParent != IntPtr.Zero)
            {
                SetParent(hwnd, IntPtr.Zero);
                IntPtr progman = FindWindow("Progman", null);
                if (progman != IntPtr.Zero)
                {
                    RedrawWindow(progman, IntPtr.Zero, IntPtr.Zero, 0x0001 | 0x0080 | 0x0100);
                }
            }
        }

        public static void ApplyInteractiveDesktopMode(Form form)
        {
            if (form == null) return;
            DetachFromDesktop(form);

            Rectangle work = Screen.PrimaryScreen.WorkingArea;
            form.FormBorderStyle = FormBorderStyle.None;
            form.ShowInTaskbar = false;
            form.TopMost = false;
            form.WindowState = FormWindowState.Normal;
            form.Bounds = work;

            if (form.IsHandleCreated)
            {
                ApplyToolWindowStyle(form.Handle, false);
                SetWindowPos(form.Handle, HWND_BOTTOM, work.Left, work.Top, work.Width, work.Height,
                    SWP_NOACTIVATE | SWP_SHOWWINDOW | SWP_FRAMECHANGED);
            }
        }

        public static bool ApplyWallpaperLayerMode(Form form)
        {
            if (form == null || !form.IsHandleCreated) return false;
            try
            {
                IntPtr progman = FindWindow("Progman", null);
                if (progman == IntPtr.Zero)
                {
                    return false;
                }

                UIntPtr result;
                SendMessageTimeout(progman, 0x052C, new UIntPtr(0x0D), new IntPtr(1), 0x0000, 1000, out result);

                Rectangle work = Screen.PrimaryScreen.WorkingArea;
                form.FormBorderStyle = FormBorderStyle.None;
                form.ShowInTaskbar = false;
                form.TopMost = false;
                form.WindowState = FormWindowState.Normal;

                // 情况 1：Windows 11 24H2 / Build 26100-26300 Raised Desktop，SHELLDLL_DefView 直接在 Progman 下
                IntPtr defViewInProgman = FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (defViewInProgman != IntPtr.Zero)
                {
                    IntPtr hwnd = form.Handle;
                    ApplyToolWindowStyle(hwnd, true);
                    IntPtr prev = SetParent(hwnd, progman);
                    if (prev == IntPtr.Zero && Marshal.GetLastWin32Error() != 0)
                    {
                        return false;
                    }
                    POINT pt = new POINT();
                    pt.X = work.Left;
                    pt.Y = work.Top;
                    ScreenToClient(progman, ref pt);
                    SetWindowPos(hwnd, defViewInProgman, pt.X, pt.Y, work.Width, work.Height,
                        SWP_NOACTIVATE | SWP_SHOWWINDOW | SWP_FRAMECHANGED);
                    return true;
                }

                // 情况 2：传统 Win10 / Win11 23H2 结构，顶层兄弟 WorkerW
                IntPtr workerW = IntPtr.Zero;
                EnumWindows(delegate(IntPtr topHandle, IntPtr lParam)
                {
                    IntPtr p = FindWindowEx(topHandle, IntPtr.Zero, "SHELLDLL_DefView", null);
                    if (p != IntPtr.Zero)
                    {
                        workerW = FindWindowEx(IntPtr.Zero, topHandle, "WorkerW", null);
                    }
                    return true;
                }, IntPtr.Zero);

                if (workerW != IntPtr.Zero)
                {
                    IntPtr hwnd = form.Handle;
                    ApplyToolWindowStyle(hwnd, false);
                    SetParent(hwnd, workerW);
                    POINT pt = new POINT();
                    pt.X = work.Left;
                    pt.Y = work.Top;
                    ScreenToClient(workerW, ref pt);
                    SetWindowPos(hwnd, HWND_TOP, pt.X, pt.Y, work.Width, work.Height,
                        SWP_NOACTIVATE | SWP_SHOWWINDOW | SWP_FRAMECHANGED);
                    return true;
                }

                return false;
            }
            catch
            {
                return false;
            }
        }

        public static void ApplyNormalWindowMode(Form form)
        {
            if (form == null) return;
            DetachFromDesktop(form);

            Rectangle work = Screen.PrimaryScreen.WorkingArea;
            int w = Math.Min(1340, Math.Max(960, work.Width - 100));
            int h = Math.Min(860, Math.Max(660, work.Height - 80));
            int x = work.Left + (work.Width - w) / 2;
            int y = work.Top + (work.Height - h) / 2;

            form.FormBorderStyle = FormBorderStyle.Sizable;
            form.ShowInTaskbar = true;
            form.TopMost = false;
            form.WindowState = FormWindowState.Normal;
            form.Bounds = new Rectangle(x, y, w, h);

            if (form.IsHandleCreated)
            {
                long style = GetExStyle(form.Handle);
                style &= ~((long)WS_EX_TOOLWINDOW);
                style &= ~((long)WS_EX_LAYERED);
                SetExStyle(form.Handle, style);
                SetWindowPos(form.Handle, HWND_TOP, x, y, w, h, SWP_SHOWWINDOW | SWP_FRAMECHANGED);
            }
            form.Activate();
        }

        public static void BringTemporarilyToFront(Form form)
        {
            if (form == null || !form.IsHandleCreated) return;
            DetachFromDesktop(form);
            Rectangle work = Screen.PrimaryScreen.WorkingArea;
            form.FormBorderStyle = FormBorderStyle.None;
            form.WindowState = FormWindowState.Normal;
            form.Bounds = work;
            ApplyToolWindowStyle(form.Handle, false);
            SetWindowPos(form.Handle, HWND_TOPMOST, work.Left, work.Top, work.Width, work.Height, SWP_SHOWWINDOW);
            SetWindowPos(form.Handle, HWND_NOTOPMOST, work.Left, work.Top, work.Width, work.Height, SWP_SHOWWINDOW);
            form.Activate();
        }

        public static bool GetTaskbarGeometry(out Rectangle taskbarRect, out Rectangle notifyRect)
        {
            taskbarRect = Rectangle.Empty;
            notifyRect = Rectangle.Empty;

            IntPtr tray = FindWindow("Shell_TrayWnd", null);
            if (tray != IntPtr.Zero)
            {
                RECT tr;
                if (GetWindowRect(tray, out tr) && (tr.Right - tr.Left) > 0 && (tr.Bottom - tr.Top) > 0)
                {
                    taskbarRect = new Rectangle(tr.Left, tr.Top, tr.Right - tr.Left, tr.Bottom - tr.Top);
                    IntPtr notify = FindWindowEx(tray, IntPtr.Zero, "TrayNotifyWnd", null);
                    if (notify != IntPtr.Zero)
                    {
                        RECT nr;
                        if (GetWindowRect(notify, out nr) && (nr.Right - nr.Left) > 0)
                        {
                            notifyRect = new Rectangle(nr.Left, nr.Top, nr.Right - nr.Left, nr.Bottom - nr.Top);
                        }
                    }
                    return true;
                }
            }

            Rectangle bounds = Screen.PrimaryScreen.Bounds;
            Rectangle work = Screen.PrimaryScreen.WorkingArea;
            int barH = Math.Max(40, bounds.Bottom - work.Bottom);
            taskbarRect = new Rectangle(bounds.Left, bounds.Bottom - barH, bounds.Width, barH);
            return false;
        }

        public static bool IsSystemLightTaskbar()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", false))
                {
                    if (key == null) return false;
                    object val = key.GetValue("SystemUsesLightTheme");
                    return val != null && Convert.ToInt32(val) == 1;
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool IsForegroundFullscreen(IntPtr selfMainHwnd, IntPtr selfWidgetHwnd)
        {
            try
            {
                IntPtr fg = GetForegroundWindow();
                if (fg == IntPtr.Zero || fg == selfMainHwnd || fg == selfWidgetHwnd) return false;
                if (!IsWindowVisible(fg)) return false;

                StringBuilder cls = new StringBuilder(128);
                GetClassName(fg, cls, 128);
                string c = cls.ToString();
                if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "Shell_SecondaryTrayWnd")
                {
                    return false;
                }

                RECT r;
                if (!GetWindowRect(fg, out r)) return false;
                Rectangle screen = Screen.PrimaryScreen.Bounds;
                return r.Left <= screen.Left && r.Top <= screen.Top &&
                       r.Right >= screen.Right && r.Bottom >= screen.Bottom;
            }
            catch
            {
                return false;
            }
        }
    }
}
