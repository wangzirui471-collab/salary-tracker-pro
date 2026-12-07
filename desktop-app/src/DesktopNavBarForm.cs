using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SalaryTrackerDesktop
{
    public sealed class NavBarItem
    {
        public string Command;
        public string Arg;
        public string Label;
        public Rectangle Rect;
    }

    public sealed class DesktopNavBarForm : Form
    {
        private readonly ContextMenuStrip _contextMenu;
        private readonly List<NavBarItem> _items;
        private readonly Timer _guardTimer;

        private bool _shouldBeVisible;
        private bool _privacyMode;
        private bool _isLight;
        private bool _carouselEnabled;
        private int _monitorIndex;
        private Color _accentColor;
        private Color _secondaryColor;
        private int _hoveredIndex;
        private bool _dragging;
        private bool _movedEnough;
        private Point _dragStartMouse;
        private Point _dragStartPos;
        private bool _hasCustomPos;
        private int _customX;
        private int _customY;
        private Rectangle _gripRect;

        public event Action<string, string> ActionRequested;
        public event Action<int, int> PositionCommitted;

        public DesktopNavBarForm(ContextMenuStrip sharedMenu, int monitorIndex, bool visibleOnStart)
            : this(sharedMenu, monitorIndex, visibleOnStart, -1, -1)
        {
        }

        public DesktopNavBarForm(ContextMenuStrip sharedMenu, int monitorIndex, bool visibleOnStart, int customX, int customY)
        {
            _contextMenu = sharedMenu;
            _monitorIndex = monitorIndex;
            _shouldBeVisible = visibleOnStart;
            _carouselEnabled = true;
            _customX = customX;
            _customY = customY;
            _hasCustomPos = (customX >= 0 && customY >= 0);
            _accentColor = Color.FromArgb(56, 189, 248);
            _secondaryColor = Color.FromArgb(99, 102, 241);
            _hoveredIndex = -1;

            _items = new List<NavBarItem>();
            AddItem("open_page", "month", "月总览");
            AddItem("open_page", "finance", "算账");
            AddItem("open_page", "theme", "换皮肤");
            AddItem("open_page", "settings", "设置");
            AddItem("edit_layout", "", "调表盘");
            AddItem("prev_wallpaper", "", "◀");
            AddItem("next_wallpaper", "", "换壁纸");
            AddItem("toggle_carousel", "", "⏸ 暂停");
            AddItem("toggle_privacy", "", "防偷看");

            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.FromArgb(14, 20, 38);
            Cursor = Cursors.Hand;

            _guardTimer = new Timer();
            _guardTimer.Interval = 2000;
            _guardTimer.Tick += OnGuardTick;
            _guardTimer.Start();
        }

        private void AddItem(string cmd, string arg, string label)
        {
            NavBarItem item = new NavBarItem();
            item.Command = cmd;
            item.Arg = arg;
            item.Label = label;
            _items.Add(item);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= DesktopEmbedder.WS_EX_TOOLWINDOW | DesktopEmbedder.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        public void SetMonitorIndex(int monitorIndex)
        {
            if (_monitorIndex != monitorIndex)
            {
                _monitorIndex = monitorIndex;
                _hasCustomPos = false;
                _customX = -1;
                _customY = -1;
                if (_shouldBeVisible && IsHandleCreated)
                {
                    RepositionAndPlaceBottom(true);
                }
            }
        }

        public void SetVisibilityState(bool shouldShow)
        {
            _shouldBeVisible = shouldShow;
            if (!shouldShow)
            {
                if (Visible) Hide();
            }
            else if (IsHandleCreated)
            {
                RepositionAndPlaceBottom(true);
            }
        }

        public void UpdateThemeAndPrivacy(bool privacyMode, string accentHex, string secondaryHex)
        {
            UpdateThemeAndPrivacy(privacyMode, _isLight, _carouselEnabled, accentHex, secondaryHex);
        }

        public void UpdateThemeAndPrivacy(bool privacyMode, bool isLight, bool carouselEnabled, string accentHex, string secondaryHex)
        {
            bool labelChanged = (_privacyMode != privacyMode) || (_carouselEnabled != carouselEnabled);
            bool changed = labelChanged || (_isLight != isLight);
            _privacyMode = privacyMode;
            _isLight = isLight;
            _carouselEnabled = carouselEnabled;

            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].Command == "toggle_privacy")
                {
                    _items[i].Label = privacyMode ? "已隐私" : "防偷看";
                }
                else if (_items[i].Command == "toggle_carousel")
                {
                    _items[i].Label = carouselEnabled ? "⏸ 暂停" : "▶ 轮播";
                }
            }

            Color nextA = ParseHexColor(accentHex, _accentColor);
            Color nextS = ParseHexColor(secondaryHex, _secondaryColor);
            if (nextA != _accentColor || nextS != _secondaryColor)
            {
                _accentColor = nextA;
                _secondaryColor = nextS;
                changed = true;
            }
            if (changed && IsHandleCreated)
            {
                BackColor = _isLight ? Color.FromArgb(242, 246, 250) : Color.FromArgb(14, 20, 38);
                if (labelChanged)
                {
                    RecalculateLayout();
                    if (Visible) RepositionAndPlaceBottom(false);
                }
                if (Visible) Invalidate();
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            RecalculateLayout();
            if (_shouldBeVisible)
            {
                RepositionAndPlaceBottom(true);
            }
            else
            {
                Hide();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _guardTimer.Stop();
            _guardTimer.Dispose();
            base.OnFormClosing(e);
        }

        private void OnGuardTick(object sender, EventArgs e)
        {
            if (!_shouldBeVisible || _dragging || !IsHandleCreated) return;
            if (WindowState == FormWindowState.Minimized)
            {
                WindowState = FormWindowState.Normal;
            }
            if (!Visible)
            {
                RepositionAndPlaceBottom(true);
            }
            else
            {
                DesktopEmbedder.SetWindowPos(Handle, DesktopEmbedder.HWND_BOTTOM, 0, 0, 0, 0,
                    DesktopEmbedder.SWP_NOMOVE | DesktopEmbedder.SWP_NOSIZE | DesktopEmbedder.SWP_NOACTIVATE);
            }
        }

        private float GetDpiScale()
        {
            try
            {
                using (Graphics g = CreateGraphics())
                {
                    return Math.Max(1.0f, g.DpiX / 96.0f);
                }
            }
            catch
            {
                return 1.0f;
            }
        }

        private void RecalculateLayout()
        {
            float scale = GetDpiScale();
            int h = (int)(36 * scale);
            int padX = (int)(10 * scale);
            int gap = (int)(4 * scale);
            int gripW = (int)(20 * scale);

            int curX = padX;
            _gripRect = new Rectangle(curX, (int)(5 * scale), gripW, h - (int)(10 * scale));
            curX += gripW + gap;

            using (Graphics g = CreateGraphics())
            using (Font btnFont = new Font("Microsoft YaHei", Math.Max(9f, 11.5f * scale), FontStyle.Bold, GraphicsUnit.Pixel))
            {
                for (int i = 0; i < _items.Count; i++)
                {
                    SizeF sz = g.MeasureString(_items[i].Label, btnFont);
                    int bw = (int)Math.Ceiling(sz.Width) + (int)(16 * scale);
                    int bh = h - (int)(10 * scale);
                    _items[i].Rect = new Rectangle(curX, (h - bh) / 2, bw, bh);
                    curX += bw + gap;
                }
            }

            int totalW = curX + padX - gap;
            Size = new Size(totalW, h);
            using (GraphicsPath path = AppIconHelper.CreateRoundedRect(0f, 0f, totalW, h, h / 2.0f))
            {
                Region prev = Region;
                Region = new Region(path);
                if (prev != null) prev.Dispose();
            }
        }

        public void RepositionAndPlaceBottom(bool forceShow)
        {
            if (!_shouldBeVisible || !IsHandleCreated) return;
            RecalculateLayout();

            Screen sc = DesktopEmbedder.GetTargetScreen(_monitorIndex);
            Rectangle work = sc.WorkingArea;
            float scale = GetDpiScale();

            int targetX = _customX >= 0 ? _customX : Left;
            int targetY = _customY >= 0 ? _customY : Top;

            int x = _hasCustomPos
                ? Math.Max(work.Left + 8, Math.Min(targetX, work.Right - Width - 8))
                : work.Left + (work.Width - Width) / 2;
            int y = _hasCustomPos
                ? Math.Max(work.Top + 6, Math.Min(targetY, work.Bottom - Height - 8))
                : work.Top + (int)(12 * scale);

            if (_hasCustomPos)
            {
                _customX = x;
                _customY = y;
            }

            Location = new Point(x, y);
            uint flags = DesktopEmbedder.SWP_NOACTIVATE | (forceShow ? DesktopEmbedder.SWP_SHOWWINDOW : 0u);
            if (!Visible && forceShow)
            {
                Show();
            }
            DesktopEmbedder.SetWindowPos(Handle, DesktopEmbedder.HWND_BOTTOM, x, y, Width, Height, flags);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == DesktopEmbedder.WM_WINDOWPOSCHANGING)
            {
                DesktopEmbedder.WINDOWPOS wp = (DesktopEmbedder.WINDOWPOS)Marshal.PtrToStructure(
                    m.LParam, typeof(DesktopEmbedder.WINDOWPOS));
                wp.hwndInsertAfter = DesktopEmbedder.HWND_BOTTOM;
                wp.flags &= ~DesktopEmbedder.SWP_NOZORDER;
                Marshal.StructureToPtr(wp, m.LParam, true);
            }
            else if (m.Msg == DesktopEmbedder.WM_SYSCOMMAND &&
                     (m.WParam.ToInt32() & 0xFFF0) == DesktopEmbedder.SC_MINIMIZE &&
                     _shouldBeVisible)
            {
                if (IsHandleCreated)
                {
                    DesktopEmbedder.SetWindowPos(Handle, DesktopEmbedder.HWND_BOTTOM, 0, 0, 0, 0,
                        DesktopEmbedder.SWP_NOMOVE | DesktopEmbedder.SWP_NOSIZE | DesktopEmbedder.SWP_NOACTIVATE);
                }
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Right && _contextMenu != null)
            {
                _contextMenu.Show(Cursor.Position);
                return;
            }
            if (e.Button != MouseButtons.Left) return;

            int idx = HitTestItem(e.Location);
            if (idx >= 0)
            {
                if (ActionRequested != null)
                {
                    ActionRequested(_items[idx].Command, _items[idx].Arg);
                }
                return;
            }

            _dragging = true;
            _movedEnough = false;
            _dragStartMouse = Cursor.Position;
            _dragStartPos = Location;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging)
            {
                int dx = Cursor.Position.X - _dragStartMouse.X;
                int dy = Cursor.Position.Y - _dragStartMouse.Y;
                if (Math.Abs(dx) > 4 || Math.Abs(dy) > 4) _movedEnough = true;
                if (_movedEnough)
                {
                    Rectangle work = DesktopEmbedder.GetTargetScreen(_monitorIndex).WorkingArea;
                    int nx = Math.Max(work.Left + 8, Math.Min(_dragStartPos.X + dx, work.Right - Width - 8));
                    int ny = Math.Max(work.Top + 6, Math.Min(_dragStartPos.Y + dy, work.Bottom - Height - 8));
                    Location = new Point(nx, ny);
                }
                return;
            }

            int nextHover = HitTestItem(e.Location);
            if (nextHover != _hoveredIndex)
            {
                _hoveredIndex = nextHover;
                Cursor = _hoveredIndex >= 0 ? Cursors.Hand : Cursors.SizeAll;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_dragging && e.Button == MouseButtons.Left)
            {
                _dragging = false;
                if (_movedEnough)
                {
                    _hasCustomPos = true;
                    _customX = Location.X;
                    _customY = Location.Y;
                    if (PositionCommitted != null)
                    {
                        PositionCommitted(_customX, _customY);
                    }
                }
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoveredIndex != -1)
            {
                _hoveredIndex = -1;
                Invalidate();
            }
        }

        private int HitTestItem(Point pt)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].Rect.Contains(pt)) return i;
            }
            return -1;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            float scale = GetDpiScale();
            float r = Height / 2.0f;

            Color bgTop = _isLight ? Color.FromArgb(240, 248, 250, 252) : Color.FromArgb(242, 16, 22, 42);
            Color bgBot = _isLight ? Color.FromArgb(240, 234, 240, 248) : Color.FromArgb(242, 24, 32, 58);
            Color borderCol = _isLight ? Color.FromArgb(95, 15, 23, 42) : Color.FromArgb(115, 255, 255, 255);
            Color dotCol = _isLight ? Color.FromArgb(145, 71, 85, 105) : Color.FromArgb(145, 203, 213, 225);
            Color normalTextCol = _isLight ? Color.FromArgb(242, 15, 23, 42) : Color.FromArgb(236, 226, 232, 240);

            using (GraphicsPath bgPath = AppIconHelper.CreateRoundedRect(0.5f, 0.5f, Width - 1.5f, Height - 1.5f, r))
            using (LinearGradientBrush bgBrush = new LinearGradientBrush(
                new Rectangle(0, 0, Width, Height),
                bgTop,
                bgBot, 15f))
            using (Pen borderPen = new Pen(borderCol, 1.1f))
            {
                g.FillPath(bgBrush, bgPath);
                g.DrawPath(borderPen, bgPath);
            }

            // 左侧小抓手圆点（提示桌面用户可拖动该操作条）
            using (SolidBrush dotBrush = new SolidBrush(dotCol))
            {
                float dotSize = Math.Max(2.2f, 2.5f * scale);
                float gx = _gripRect.Left + _gripRect.Width * 0.3f;
                float gy = Height / 2.0f;
                for (int row = -1; row <= 1; row++)
                {
                    g.FillEllipse(dotBrush, gx, gy + row * 4.5f * scale - dotSize / 2f, dotSize, dotSize);
                    g.FillEllipse(dotBrush, gx + 4.5f * scale, gy + row * 4.5f * scale - dotSize / 2f, dotSize, dotSize);
                }
            }

            using (Font btnFont = new Font("Microsoft YaHei", Math.Max(9f, 11.5f * scale), FontStyle.Bold, GraphicsUnit.Pixel))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;

                for (int i = 0; i < _items.Count; i++)
                {
                    NavBarItem it = _items[i];
                    bool isActiveHighlight = (it.Command == "toggle_privacy" && _privacyMode) ||
                                             (it.Command == "toggle_carousel" && !_carouselEnabled);
                    bool isHover = (i == _hoveredIndex);

                    if (isActiveHighlight || isHover)
                    {
                        using (GraphicsPath pill = AppIconHelper.CreateRoundedRect(
                            it.Rect.Left, it.Rect.Top, it.Rect.Width, it.Rect.Height, it.Rect.Height / 2.0f))
                        using (Brush pillBrush = isActiveHighlight
                            ? (Brush)new LinearGradientBrush(it.Rect, _accentColor, _secondaryColor, 0f)
                            : (Brush)new SolidBrush(Color.FromArgb(_isLight ? 160 : 65, _accentColor)))
                        {
                            g.FillPath(pillBrush, pill);
                        }
                    }

                    using (SolidBrush txtBrush = new SolidBrush(isHover || isActiveHighlight
                        ? Color.White
                        : normalTextCol))
                    {
                        g.DrawString(it.Label, btnFont, txtBrush, it.Rect, sf);
                    }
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
