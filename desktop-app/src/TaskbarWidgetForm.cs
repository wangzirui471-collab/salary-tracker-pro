using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace SalaryTrackerDesktop
{
    public sealed class TelemetrySnapshot
    {
        public double TodayEarned;
        public double TodayTarget;
        public double MonthEarned;
        public string StatusText;
        public string CountdownLabel;
        public string CountdownDigits;
        public double ProgressPct;
        public bool CheckedIn;
        public bool IsWorkDay;
        public string ActivePage;
        public string AccentColor;
        public string SecondaryColor;
        public bool IsLight;
        public bool PrivacyMode;
        public bool EcoMode;
        public string SkinName;

        public TelemetrySnapshot()
        {
            StatusText = "准备中";
            CountdownLabel = "今日工作进度";
            CountdownDigits = "--:--:--";
            ActivePage = "today";
            AccentColor = "#38bdf8";
            SecondaryColor = "#6366f1";
            SkinName = "";
        }
    }

    public sealed class TaskbarWidgetForm : Form
    {
        private TelemetrySnapshot _data;
        private readonly ToolTip _toolTip;
        private readonly Timer _syncTimer;
        private readonly ContextMenuStrip _contextMenu;

        private bool _dragging;
        private bool _movedEnough;
        private int _dragStartMouseX;
        private int _dragStartWindowX;
        private bool _hovered;
        private int _customX;
        private string _dockMode;
        private bool _enabledVisible;
        private Rectangle _lastTaskbarRect;
        private Rectangle _lastNotifyRect;

        public event EventHandler ToggleMainRequested;
        public event Action<int> CustomPositionCommitted;

        public TaskbarWidgetForm(ContextMenuStrip sharedMenu, string dockMode, int customX, bool visibleOnStart)
        {
            _data = new TelemetrySnapshot();
            _contextMenu = sharedMenu;
            _dockMode = string.IsNullOrEmpty(dockMode) ? "right" : dockMode;
            _customX = customX;
            _enabledVisible = visibleOnStart;

            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(226, 36);
            BackColor = Color.FromArgb(20, 26, 44);
            Cursor = Cursors.Hand;

            _toolTip = new ToolTip();
            _toolTip.InitialDelay = 350;
            _toolTip.ReshowDelay = 200;
            _toolTip.AutoPopDelay = 8000;

            _syncTimer = new Timer();
            _syncTimer.Interval = 900;
            _syncTimer.Tick += OnSyncTick;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= DesktopEmbedder.WS_EX_TOOLWINDOW |
                              DesktopEmbedder.WS_EX_NOACTIVATE |
                              DesktopEmbedder.WS_EX_TOPMOST;
                return cp;
            }
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        public void SetEnabledVisible(bool visible)
        {
            _enabledVisible = visible;
            if (!visible)
            {
                if (Visible) Hide();
                _syncTimer.Stop();
            }
            else
            {
                RepositionToTaskbar(true);
                _syncTimer.Start();
            }
        }

        public void SetCustomX(int customX)
        {
            _customX = customX;
            if (customX < 0 && _dockMode == "custom")
            {
                _dockMode = "right";
            }
            RepositionToTaskbar(true);
        }

        public void SetDockMode(string dockMode, int customX)
        {
            _dockMode = string.IsNullOrEmpty(dockMode) ? "right" : dockMode;
            _customX = customX;
            RepositionToTaskbar(true);
        }

        public void UpdateTelemetry(TelemetrySnapshot snapshot)
        {
            if (snapshot == null) return;
            _data = snapshot;
            if (IsHandleCreated && Visible)
            {
                Invalidate();
            }
            string tip;
            if (_data.PrivacyMode)
            {
                tip = string.Format(
                    "实时工资看板（隐私打码模式）\n当前进度：{0:F1}% · {1} {2}\n左键单击：呼出或贴回看板｜按住可左右拖动｜右键：菜单",
                    _data.ProgressPct,
                    string.IsNullOrEmpty(_data.CountdownLabel) ? _data.StatusText : _data.CountdownLabel,
                    _data.CountdownDigits);
            }
            else
            {
                tip = string.Format(
                    "今日已赚 ¥{0:F2} / 目标 ¥{1:F2}\n本月已赚 ¥{2:F2}\n{3}: {4}\n左键单击：呼出或贴回看板｜按住可左右拖动｜右键：菜单",
                    _data.TodayEarned, _data.TodayTarget, _data.MonthEarned,
                    string.IsNullOrEmpty(_data.CountdownLabel) ? _data.StatusText : _data.CountdownLabel,
                    _data.CountdownDigits);
            }
            if (_toolTip.GetToolTip(this) != tip)
            {
                _toolTip.SetToolTip(this, tip);
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (_enabledVisible)
            {
                RepositionToTaskbar(true);
                _syncTimer.Start();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _syncTimer.Stop();
            _toolTip.Dispose();
            base.OnFormClosing(e);
        }

        private void OnSyncTick(object sender, EventArgs e)
        {
            if (!_enabledVisible || _dragging) return;
            if (DesktopEmbedder.IsForegroundFullscreen(IntPtr.Zero, IsHandleCreated ? Handle : IntPtr.Zero))
            {
                if (Visible) Hide();
                return;
            }
            RepositionToTaskbar(false);
        }

        public void RepositionToTaskbar(bool forceShow)
        {
            if (!_enabledVisible || !IsHandleCreated) return;

            Rectangle taskbarRect;
            Rectangle notifyRect;
            DesktopEmbedder.GetTaskbarGeometry(out taskbarRect, out notifyRect);

            if (!forceShow && taskbarRect == _lastTaskbarRect && notifyRect == _lastNotifyRect && Visible)
            {
                DesktopEmbedder.SetWindowPos(Handle, DesktopEmbedder.HWND_TOPMOST, 0, 0, 0, 0,
                    DesktopEmbedder.SWP_NOMOVE | DesktopEmbedder.SWP_NOSIZE | DesktopEmbedder.SWP_NOACTIVATE);
                return;
            }

            _lastTaskbarRect = taskbarRect;
            _lastNotifyRect = notifyRect;

            float scale = 1.0f;
            try
            {
                using (Graphics g = CreateGraphics())
                {
                    scale = Math.Max(1.0f, g.DpiX / 96.0f);
                }
            }
            catch
            {
            }

            int h = Math.Max(30, Math.Min(taskbarRect.Height - 6, (int)(36 * scale)));
            int w = (int)(228 * scale);

            int x;
            if (_dockMode == "custom" && _customX >= 0)
            {
                x = Math.Max(taskbarRect.Left + 8, Math.Min(_customX, taskbarRect.Right - w - 8));
            }
            else if (_dockMode == "left")
            {
                x = taskbarRect.Left + (int)(168 * scale);
            }
            else if (_dockMode == "center_left")
            {
                x = taskbarRect.Left + Math.Max((int)(180 * scale), taskbarRect.Width / 4 - w / 2);
            }
            else if (notifyRect.Width > 0 && notifyRect.Left > taskbarRect.Left + 120)
            {
                x = notifyRect.Left - w - 10;
            }
            else
            {
                x = taskbarRect.Right - w - (int)(195 * scale);
            }
            x = Math.Max(taskbarRect.Left + 8, Math.Min(x, taskbarRect.Right - w - 8));
            int y = taskbarRect.Top + (taskbarRect.Height - h) / 2;

            Size = new Size(w, h);
            Location = new Point(x, y);
            UpdateRegionRounded(w, h, (int)(10 * scale));

            if (!Visible)
            {
                DesktopEmbedder.SetWindowPos(Handle, DesktopEmbedder.HWND_TOPMOST, x, y, w, h,
                    DesktopEmbedder.SWP_NOACTIVATE | DesktopEmbedder.SWP_SHOWWINDOW);
                Show();
            }
            else
            {
                DesktopEmbedder.SetWindowPos(Handle, DesktopEmbedder.HWND_TOPMOST, x, y, w, h,
                    DesktopEmbedder.SWP_NOACTIVATE);
            }
        }

        private void UpdateRegionRounded(int w, int h, int r)
        {
            using (GraphicsPath path = AppIconHelper.CreateRoundedRect(0f, 0f, w, h, r))
            {
                Region prev = Region;
                Region = new Region(path);
                if (prev != null) prev.Dispose();
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hovered = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                _dragging = true;
                _movedEnough = false;
                _dragStartMouseX = Cursor.Position.X;
                _dragStartWindowX = Left;
            }
            else if (e.Button == MouseButtons.Right && _contextMenu != null)
            {
                _contextMenu.Show(Cursor.Position);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_dragging) return;
            int deltaX = Cursor.Position.X - _dragStartMouseX;
            if (Math.Abs(deltaX) > 5)
            {
                _movedEnough = true;
            }
            if (_movedEnough)
            {
                Rectangle tb;
                Rectangle nr;
                DesktopEmbedder.GetTaskbarGeometry(out tb, out nr);
                int nx = Math.Max(tb.Left + 8, Math.Min(_dragStartWindowX + deltaX, tb.Right - Width - 8));
                Left = nx;
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || !_dragging) return;
            _dragging = false;
            if (_movedEnough)
            {
                _customX = Left;
                _dockMode = "custom";
                if (CustomPositionCommitted != null)
                {
                    CustomPositionCommitted(_customX);
                }
            }
            else
            {
                if (ToggleMainRequested != null)
                {
                    ToggleMainRequested(this, EventArgs.Empty);
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            bool lightBar = DesktopEmbedder.IsSystemLightTaskbar();
            Color accent = ParseHexColor(_data.AccentColor, Color.FromArgb(56, 189, 248));
            Color secondary = ParseHexColor(_data.SecondaryColor, Color.FromArgb(99, 102, 241));

            Color bgStart = lightBar
                ? (_hovered ? Color.FromArgb(255, 255, 255, 255) : Color.FromArgb(245, 244, 247, 252))
                : (_hovered ? Color.FromArgb(255, 34, 42, 68) : Color.FromArgb(245, 22, 27, 44));
            Color bgEnd = lightBar
                ? (_hovered ? Color.FromArgb(255, 238, 244, 255) : Color.FromArgb(245, 230, 236, 248))
                : (_hovered ? Color.FromArgb(255, 24, 30, 52) : Color.FromArgb(245, 16, 20, 34));
            Color borderColor = lightBar
                ? Color.FromArgb(_hovered ? 170 : 110, 100, 116, 139)
                : Color.FromArgb(_hovered ? 160 : 90, 255, 255, 255);
            Color primaryText = lightBar ? Color.FromArgb(15, 23, 42) : Color.FromArgb(248, 250, 252);
            Color mutedText = lightBar ? Color.FromArgb(71, 85, 105) : Color.FromArgb(186, 198, 218);

            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            float scale = Height / 36.0f;
            float radius = 9.0f * scale;

            using (GraphicsPath bgPath = AppIconHelper.CreateRoundedRect(0.5f, 0.5f, Width - 1.5f, Height - 1.5f, radius))
            using (LinearGradientBrush bgBrush = new LinearGradientBrush(rect, bgStart, bgEnd, 20f))
            using (Pen borderPen = new Pen(borderColor, 1f))
            {
                g.FillPath(bgBrush, bgPath);
                g.DrawPath(borderPen, bgPath);
            }

            // 左侧迷你圆形徽标
            int badgeSize = (int)(18 * scale);
            int badgeX = (int)(8 * scale);
            int badgeY = (Height - badgeSize) / 2;
            using (LinearGradientBrush iconBrush = new LinearGradientBrush(
                new Rectangle(badgeX, badgeY, badgeSize, badgeSize), accent, secondary, 45f))
            {
                g.FillEllipse(iconBrush, badgeX, badgeY, badgeSize, badgeSize);
            }
            using (Font yenFont = new Font("Microsoft YaHei", Math.Max(7f, 9.5f * scale), FontStyle.Bold, GraphicsUnit.Pixel))
            using (StringFormat centerSf = new StringFormat())
            using (SolidBrush whiteBrush = new SolidBrush(Color.White))
            {
                centerSf.Alignment = StringAlignment.Center;
                centerSf.LineAlignment = StringAlignment.Center;
                g.DrawString("¥", yenFont, whiteBrush, new RectangleF(badgeX, badgeY, badgeSize, badgeSize), centerSf);
            }

            int textLeft = badgeX + badgeSize + (int)(7 * scale);
            int textRight = Width - (int)(8 * scale);
            int textW = Math.Max(40, textRight - textLeft);

            string moneyText = _data.PrivacyMode ? "专注模式" : string.Format("¥{0:F2}", _data.TodayEarned);
            string rightMain = _data.IsWorkDay ? _data.CountdownDigits : "今日休息";
            if (string.IsNullOrEmpty(rightMain)) rightMain = "--:--:--";

            using (Font moneyFont = new Font("Microsoft YaHei", Math.Max(8f, 12.0f * scale), FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font timeFont = new Font("Consolas", Math.Max(7.5f, 10.5f * scale), FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font subFont = new Font("Microsoft YaHei", Math.Max(7f, 9.2f * scale), FontStyle.Regular, GraphicsUnit.Pixel))
            using (SolidBrush moneyBrush = new SolidBrush(lightBar ? Color.FromArgb(2, 132, 199) : accent))
            using (SolidBrush timeBrush = new SolidBrush(primaryText))
            using (SolidBrush subBrush = new SolidBrush(mutedText))
            using (StringFormat rightSf = new StringFormat())
            {
                rightSf.Alignment = StringAlignment.Far;
                rightSf.LineAlignment = StringAlignment.Near;
                float topY = 3.5f * scale;
                g.DrawString(moneyText, moneyFont, moneyBrush, new RectangleF(textLeft, topY, textW, 16f * scale));
                g.DrawString(rightMain, timeFont, timeBrush, new RectangleF(textLeft, topY + 1f * scale, textW, 15f * scale), rightSf);

                string subLeft = string.Format("{0} · {1:F1}%", _data.StatusText, _data.ProgressPct);
                g.DrawString(subLeft, subFont, subBrush, new RectangleF(textLeft, 18.5f * scale, textW, 13f * scale));
            }

            // 底部细进度条
            float barX = 8f * scale;
            float barW = Width - 16f * scale;
            float barY = Height - 4.0f * scale;
            float barH = Math.Max(2.0f, 2.2f * scale);
            double pct = Math.Max(0.0, Math.Min(100.0, _data.ProgressPct)) / 100.0;
            using (SolidBrush trackBrush = new SolidBrush(Color.FromArgb(45, mutedText)))
            {
                g.FillRectangle(trackBrush, barX, barY, barW, barH);
            }
            if (pct > 0.005)
            {
                float fillW = Math.Max(4f, (float)(barW * pct));
                using (LinearGradientBrush fillBrush = new LinearGradientBrush(
                    new RectangleF(barX, barY, fillW, barH), accent, secondary, 0f))
                {
                    g.FillRectangle(fillBrush, barX, barY, fillW, barH);
                }
            }
        }

        private static Color ParseHexColor(string hex, Color fallback)
        {
            try
            {
                if (!string.IsNullOrEmpty(hex) && hex.StartsWith("#") && (hex.Length == 7 || hex.Length == 4))
                {
                    return ColorTranslator.FromHtml(hex);
                }
            }
            catch
            {
            }
            return fallback;
        }
    }
}
