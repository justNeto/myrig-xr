// MyRig XR - theme (navy and light blue, orange when a game is connected) and owner-drawn controls.
// Plain WinForms + GDI+, no extra dependencies. Sizes scale with the control font, so the
// look holds at other DPI settings.

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace XRWindowPanels
{
    static class Theme
    {
        public static readonly Color Rail = Color.FromArgb(11, 22, 38);      // sidebar
        public static readonly Color Bg = Color.FromArgb(15, 29, 48);
        public static readonly Color Card = Color.FromArgb(22, 40, 63);
        public static readonly Color Line = Color.FromArgb(36, 59, 88);
        public static readonly Color Fg = Color.FromArgb(237, 243, 249);
        public static readonly Color Muted = Color.FromArgb(157, 177, 200);
        public static readonly Color Disabled = Color.FromArgb(98, 120, 146);
        public static readonly Color Accent = Color.FromArgb(156, 205, 238);
        public static readonly Color AccentHover = Color.FromArgb(186, 221, 245);
        public static readonly Color AccentDown = Color.FromArgb(126, 178, 214);
        public static readonly Color Ink = Color.FromArgb(11, 26, 44);       // text on the accent
        public static readonly Color Livery = Color.FromArgb(255, 106, 43);  // only for "a game is connected"
        public static readonly Color Ok = Color.FromArgb(98, 214, 168);
        public static readonly Color OkBg = Color.FromArgb(26, 66, 68);
        public static readonly Color Wait = Color.FromArgb(248, 204, 82);
        public static readonly Color WaitBg = Color.FromArgb(66, 60, 44);
        public static readonly Color OffBg = Color.FromArgb(33, 58, 88);
        public static readonly Color Danger = Color.FromArgb(255, 100, 128);
        public static readonly Color Btn = Color.FromArgb(33, 58, 88);
        public static readonly Color BtnHover = Color.FromArgb(43, 74, 110);
        public static readonly Color BtnDown = Color.FromArgb(27, 48, 74);
        public static readonly Color BtnOff = Color.FromArgb(25, 45, 69);
        public static readonly Color Input = Color.FromArgb(15, 29, 48);
        public static readonly Color InputLine = Color.FromArgb(49, 77, 111);
        public static readonly Color Polygon = Color.FromArgb(0, 103, 192);  // crop lines, over any picture
        public static readonly Color Coffee = Color.FromArgb(255, 221, 0);

        public const string IconFont = "Segoe MDL2 Assets";
        public const string DisplayFont = "Bahnschrift";  // ships with Windows 10 1709+; GDI+ falls back by itself

        public static readonly float Dpi = ScreenDpi();
        static float ScreenDpi() { using (var g = Graphics.FromHwnd(IntPtr.Zero)) return g.DpiX; }

        // Menus follow the theme too. Call once, before the first window.
        public static void Init() { ToolStripManager.Renderer = new MenuRenderer(); }

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string app, string ids);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int value, int size);

        public static void DarkScrollBars(IntPtr h)
        {
            try { SetWindowTheme(h, "DarkMode_Explorer", null); } catch (Exception) { }
        }

        public static void DarkTitleBar(IntPtr h)
        {
            try
            {
                int on = 1, rail = ColorTranslator.ToWin32(Rail);
                DwmSetWindowAttribute(h, 20, ref on, 4);    // dark mode (Windows 10 2004+)
                DwmSetWindowAttribute(h, 35, ref rail, 4);  // caption color (Windows 11; ignored before)
            }
            catch (Exception) { }
        }

        // 1.0 at Segoe UI 9pt / 96 dpi.
        public static float Scale(Control c) { return c.Font.Height / 15f; }

        public static GraphicsPath Round(RectangleF r, float radius)
        {
            var p = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 0) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Fill(Graphics g, RectangleF r, float radius, Color fill, Color line)
        {
            using (var path = Round(r, radius))
            {
                using (var b = new SolidBrush(fill)) g.FillPath(b, path);
                if (line != Color.Empty) using (var pen = new Pen(line)) g.DrawPath(pen, path);
            }
        }

        public static void Smooth(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        }

        public static Color ParentBack(Control c)
        {
            return c.Parent != null ? c.Parent.BackColor : Bg;
        }
    }

    // Base of every window of the app: colors, title bar and scaling with the display's DPI.
    class ThemedForm : Form
    {
        public ThemedForm()
        {
            Font = new Font("Segoe UI", 9f);
            AutoScaleMode = AutoScaleMode.None;  // Ready() does it, evenly (font scaling stretches one side more)
            BackColor = Theme.Bg;
            ForeColor = Theme.Fg;
        }

        // Layout pixels per pixel at 96 dpi.
        protected static float LayoutScale { get { return Theme.Dpi / 96f; } }

        bool _ready;
        // The constructors place everything for 96 dpi; this scales it once.
        protected void Ready()
        {
            if (_ready) return;
            _ready = true;
            if (LayoutScale == 1f) return;
            Scale(new SizeF(LayoutScale, LayoutScale));
            int room = Screen.PrimaryScreen.WorkingArea.Height;
            if (Height <= room) return;
            AutoScroll = true;  // a small screen with a big scale
            Size = new Size(Width + SystemInformation.VerticalScrollBarWidth, room);
        }
        protected override void CreateHandle() { Ready(); base.CreateHandle(); }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Theme.DarkTitleBar(Handle); }
    }

    class MenuRenderer : ToolStripProfessionalRenderer
    {
        class Colors : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground { get { return Theme.Card; } }
            public override Color ImageMarginGradientBegin { get { return Theme.Card; } }
            public override Color ImageMarginGradientMiddle { get { return Theme.Card; } }
            public override Color ImageMarginGradientEnd { get { return Theme.Card; } }
            public override Color MenuBorder { get { return Theme.InputLine; } }
            public override Color MenuItemBorder { get { return Theme.BtnHover; } }
            public override Color MenuItemSelected { get { return Theme.BtnHover; } }
            public override Color SeparatorDark { get { return Theme.Line; } }
            public override Color SeparatorLight { get { return Theme.Card; } }
        }

        public MenuRenderer() : base(new Colors()) { RoundedEdges = false; }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = !e.Item.Enabled ? Theme.Disabled : (e.Item.ForeColor == SystemColors.ControlText ? Theme.Fg : e.Item.ForeColor);
            base.OnRenderItemText(e);
        }
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) { e.ArrowColor = Theme.Muted; base.OnRenderArrow(e); }
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            using (var f = new Font(Theme.IconFont, 9f))
                TextRenderer.DrawText(e.Graphics, "\uE73E", f, e.ImageRectangle, Theme.Accent,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    // Base for fully owner-drawn controls.
    class Painted : Control
    {
        public Painted()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }
        protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Theme.ParentBack(this)); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
    }

    // ------------------------------------------------------------------ Buttons
    enum ButtonStyle { Normal, Accent, Ghost, Nav, Swatch }

    class RoundButton : Button
    {
        bool _hover, _down;
        ButtonStyle _style;
        Color _swatch = Color.Black;

        public ButtonStyle Style { get { return _style; } set { _style = value; Invalidate(); } }
        public Color SwatchColor { get { return _swatch; } set { _swatch = value; Invalidate(); } }
        public string IconGlyph;  // optional Segoe MDL2 Assets glyph, before the text (or alone)
        public Color IconColor = Color.Empty;

        public RoundButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = _down = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { _down = true; Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _down = false; Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Theme.ParentBack(this));
            Theme.Smooth(g);
            float s = Theme.Scale(this);
            Color fill, line, fore;
            switch (_style)
            {
                case ButtonStyle.Accent:
                    fill = _down ? Theme.AccentDown : (_hover ? Theme.AccentHover : Theme.Accent);
                    line = Color.Empty; fore = Theme.Ink; break;
                case ButtonStyle.Ghost:
                case ButtonStyle.Nav:
                    fill = _down ? Theme.BtnDown : (_hover ? Theme.Btn : Theme.ParentBack(this));
                    line = Color.Empty; fore = _hover ? Theme.Fg : (_style == ButtonStyle.Nav ? Color.FromArgb(196, 211, 227) : Theme.Muted); break;
                case ButtonStyle.Swatch:
                    fill = _swatch; line = Theme.Muted; fore = Color.Empty; break;
                default:
                    fill = _down ? Theme.BtnDown : (_hover ? Theme.BtnHover : Theme.Btn);
                    line = Color.Empty; fore = Theme.Fg; break;
            }
            if (!Enabled)
            {
                if (_style != ButtonStyle.Swatch) fill = Theme.BtnOff;
                fore = Theme.Disabled;
            }
            Theme.Fill(g, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 6 * s, fill, line);
            if (Focused && ShowFocusCues)
                using (var path = Theme.Round(new RectangleF(1.5f, 1.5f, Width - 3.5f, Height - 3.5f), 5 * s))
                using (var pen = new Pen(_style == ButtonStyle.Accent ? Theme.Ink : Theme.Accent, 1.5f)) g.DrawPath(pen, path);
            if (_style == ButtonStyle.Swatch) return;

            const TextFormatFlags mid = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            using (var bold = _style == ButtonStyle.Accent ? new Font(Font, FontStyle.Bold) : null)
            {
                var font = bold ?? Font;
                var rc = ClientRectangle;
                if (string.IsNullOrEmpty(IconGlyph))
                {
                    rc.Inflate(-(int)(4 * s), 0);
                    TextRenderer.DrawText(g, Text, font, rc, fore, mid | TextFormatFlags.HorizontalCenter);
                    return;
                }
                Color ic = Enabled && IconColor != Color.Empty ? IconColor : fore;
                using (var f = new Font(Theme.IconFont, Font.SizeInPoints * (Text.Length > 0 ? 1.15f : 1f)))
                {
                    if (Text.Length == 0) { TextRenderer.DrawText(g, IconGlyph, f, rc, ic, mid | TextFormatFlags.HorizontalCenter); return; }
                    int iw = (int)(24 * s), left;
                    if (_style == ButtonStyle.Nav) left = (int)(8 * s);
                    else left = Math.Max((int)(4 * s), (Width - iw - TextRenderer.MeasureText(g, Text, font).Width) / 2);
                    TextRenderer.DrawText(g, IconGlyph, f, new Rectangle(left, 0, iw, Height), ic, mid | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
                    TextRenderer.DrawText(g, Text, font, new Rectangle(left + iw, 0, Width - left - iw - (int)(2 * s), Height), fore, mid);
                }
            }
        }
    }

    // Hold-to-repeat button (position controls).
    class RepeatButton : RoundButton
    {
        readonly Timer _timer = new Timer();
        public event EventHandler Step;

        public RepeatButton()
        {
            _timer.Tick += delegate { _timer.Interval = 60; Fire(); };
        }
        void Fire() { if (Step != null) Step(this, EventArgs.Empty); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Fire();
            _timer.Interval = 400;
            _timer.Start();
        }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _timer.Stop(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _timer.Stop(); }
        protected override void Dispose(bool disposing) { if (disposing) _timer.Dispose(); base.Dispose(disposing); }
    }

    // ------------------------------------------------------------------ Toggle switch (a CheckBox underneath)
    class Toggle : CheckBox
    {
        bool _hover;

        public Toggle()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            AutoSize = false;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Theme.ParentBack(this));
            Theme.Smooth(g);
            float s = Theme.Scale(this);
            float tw = 36 * s, th = 18 * s;
            var track = new RectangleF(0.5f, (Height - th) / 2f, tw, th);
            bool on = Checked;
            Color fill = on ? (Enabled ? (_hover ? Theme.AccentHover : Theme.Accent) : Theme.Disabled) : (_hover && Enabled ? Theme.BtnHover : Theme.Btn);
            Color line = on || !Enabled ? Color.Empty : Theme.InputLine;
            Theme.Fill(g, track, th / 2, fill, line);

            float k = (on ? 14 : 12) * s;
            float kx = on ? track.Right - k - 3 * s : track.X + 3 * s + (_hover ? 0.5f * s : 0);
            using (var b = new SolidBrush(on ? Theme.Ink : (Enabled ? Theme.Muted : Theme.Disabled)))
                g.FillEllipse(b, kx, track.Y + (th - k) / 2f, k, k);

            if (Focused && ShowFocusCues)
                using (var path = Theme.Round(RectangleF.Inflate(track, 0, 2), th / 2 + 2))
                using (var pen = new Pen(on ? Theme.Fg : Theme.Accent, 1.5f)) g.DrawPath(pen, path);

            var rc = new Rectangle((int)(tw + 9 * s), 0, Width - (int)(tw + 9 * s), Height);
            TextRenderer.DrawText(g, Text, Font, rc, Enabled ? Theme.Fg : Theme.Disabled,
                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }

    // ------------------------------------------------------------------ Segmented control
    class Segmented : Painted
    {
        string[] _items = new string[0];
        int _sel = -1;
        public event EventHandler SelectedIndexChanged;

        public Segmented() { Cursor = Cursors.Hand; }

        public string[] Items { get { return _items; } set { _items = value; Invalidate(); } }

        public int SelectedIndex
        {
            get { return _sel; }
            set
            {
                if (value == _sel) return;
                _sel = value;
                Invalidate();
                if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
            }
        }

        int[] SegmentWidths()
        {
            float s = Theme.Scale(this);
            var w = new int[_items.Length];
            for (int i = 0; i < _items.Length; i++)
                w[i] = TextRenderer.MeasureText(_items[i], Font).Width + (int)(16 * s);
            return w;
        }

        public int PreferredWidth()
        {
            int total = (int)(4 * Theme.Scale(this));
            foreach (int w in SegmentWidths()) total += w;
            return total;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Enabled || e.Button != MouseButtons.Left) return;
            int x = (int)(2 * Theme.Scale(this));
            var w = SegmentWidths();
            for (int i = 0; i < w.Length; i++)
            {
                if (e.X >= x && e.X < x + w[i]) { SelectedIndex = i; return; }
                x += w[i];
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Smooth(g);
            float s = Theme.Scale(this);
            var w = SegmentWidths();
            int total = PreferredWidth();
            Theme.Fill(g, new RectangleF(0.5f, 0.5f, total - 1, Height - 1.5f), 7 * s, Theme.Rail, Color.Empty);
            float x = 2 * s;
            for (int i = 0; i < w.Length; i++)
            {
                var r = new RectangleF(x, 2 * s, w[i], Height - 4 * s - 1);
                bool on = i == _sel;
                if (on) Theme.Fill(g, r, 5 * s, Enabled ? Theme.Accent : Theme.BtnOff, Color.Empty);
                Color fore = !Enabled ? Theme.Disabled : (on ? Theme.Ink : Theme.Muted);
                using (var f = on ? new Font(Font, FontStyle.Bold) : new Font(Font, FontStyle.Regular))
                    TextRenderer.DrawText(g, _items[i], f, Rectangle.Round(r), fore,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                x += w[i];
            }
        }
    }

    // ------------------------------------------------------------------ Slider
    class FlatSlider : Painted
    {
        int _min, _max = 100, _value;
        bool _drag;
        public event EventHandler ValueChanged;

        public FlatSlider()
        {
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
            Cursor = Cursors.Hand;
        }

        public int Minimum { get { return _min; } set { _min = value; Value = _value; Invalidate(); } }
        public int Maximum { get { return _max; } set { _max = value; Value = _value; Invalidate(); } }
        public int Value
        {
            get { return _value; }
            set
            {
                int v = Math.Max(_min, Math.Min(_max, value));
                if (v == _value) return;
                _value = v;
                Invalidate();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }

        float KnobR { get { return 7 * Theme.Scale(this); } }

        void SetFromX(int x)
        {
            float r = KnobR, w = Width - 2 * r;
            if (w <= 0 || _max <= _min) return;
            Value = _min + (int)Math.Round((x - r) / w * (_max - _min));
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Enabled || e.Button != MouseButtons.Left) return;
            Focus();
            _drag = true;
            SetFromX(e.X);
        }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (_drag) SetFromX(e.X); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _drag = false; }
        protected override bool IsInputKey(Keys k) { return k == Keys.Left || k == Keys.Right || base.IsInputKey(k); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Left) Value--;
            else if (e.KeyCode == Keys.Right) Value++;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Smooth(g);
            float s = Theme.Scale(this), r = KnobR, cy = Height / 2f;
            float x0 = r, x1 = Width - r;
            float t = _max > _min ? (float)(_value - _min) / (_max - _min) : 0;
            float kx = x0 + (x1 - x0) * t;
            Color acc = Enabled ? Theme.Accent : Theme.Disabled;
            Theme.Fill(g, new RectangleF(x0, cy - 2 * s, x1 - x0, 4 * s), 2 * s, Theme.Btn, Color.Empty);
            if (kx > x0) Theme.Fill(g, new RectangleF(x0, cy - 2 * s, kx - x0, 4 * s), 2 * s, acc, Color.Empty);
            float kr = r * (_drag ? 1f : 0.88f);
            using (var b = new SolidBrush(acc)) g.FillEllipse(b, kx - kr, cy - kr, 2 * kr, 2 * kr);
            using (var b = new SolidBrush(Theme.Card)) g.FillEllipse(b, kx - kr * 0.36f, cy - kr * 0.36f, kr * 0.72f, kr * 0.72f);
        }
    }

    // ------------------------------------------------------------------ Card (rounded group with a caption)
    class Card : Panel
    {
        public string Caption = "";

        public Card()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Card;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Theme.ParentBack(this));
            Theme.Smooth(g);
            float s = Theme.Scale(this);
            Theme.Fill(g, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 10 * s, Theme.Card, Color.Empty);
            PaintBack(g, s);
            if (Caption.Length > 0)
                using (var f = new Font(Theme.DisplayFont, Font.SizeInPoints * 1.28f, FontStyle.Bold))
                    TextRenderer.DrawText(g, Caption, f, new Point((int)(13 * s), (int)(10 * s)), Theme.Fg);
        }

        protected virtual void PaintBack(Graphics g, float s) { }
    }

    // Top card: the slanted stripe turns orange while a VR game is connected.
    class HeroCard : Card
    {
        bool _live;
        public bool Live { get { return _live; } set { if (_live != value) { _live = value; Invalidate(); } } }

        protected override void PaintBack(Graphics g, float s)
        {
            float x = Width - 196 * s, h = Height - 1, slant = h * 0.42f;
            Stripe(g, x - 7 * s, 58 * s, slant, h, _live ? Color.FromArgb(70, Theme.Livery) : Color.FromArgb(27, 48, 74));
            Stripe(g, x, 44 * s, slant, h, _live ? Theme.Livery : Theme.Btn);
        }

        static void Stripe(Graphics g, float x, float w, float slant, float h, Color c)
        {
            using (var b = new SolidBrush(c))
                g.FillPolygon(b, new[] { new PointF(x + slant, 0), new PointF(x + slant + w, 0), new PointF(x + w, h), new PointF(x, h) });
        }
    }

    // ------------------------------------------------------------------ Drop-down list
    class FlatCombo : ComboBox
    {
        bool _hover;

        [StructLayout(LayoutKind.Sequential)]
        struct ComboInfo { public int Size, L1, T1, R1, B1, L2, T2, R2, B2, State; public IntPtr Combo, Edit, List; }
        [DllImport("user32.dll")] static extern bool GetComboBoxInfo(IntPtr h, ref ComboInfo info);

        public FlatCombo()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            DropDownStyle = ComboBoxStyle.DropDownList;
            DrawMode = DrawMode.OwnerDrawFixed;
            FlatStyle = FlatStyle.Flat;
            BackColor = Theme.Input;
            ForeColor = Theme.Fg;
            MaxDropDownItems = 14;
            ItemHeight = 22;
        }

        protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); ItemHeight = (int)(22 * Theme.Scale(this)); }
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            var info = new ComboInfo { Size = Marshal.SizeOf(typeof(ComboInfo)) };
            if (GetComboBoxInfo(Handle, ref info) && info.List != IntPtr.Zero) Theme.DarkScrollBars(info.List);
        }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
        protected override void OnSelectedIndexChanged(EventArgs e) { base.OnSelectedIndexChanged(e); Invalidate(); }
        protected override void OnDropDownClosed(EventArgs e) { base.OnDropDownClosed(e); Invalidate(); }

        protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Theme.ParentBack(this)); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Smooth(g);
            float s = Theme.Scale(this);
            Theme.Fill(g, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 6 * s, Enabled ? Theme.Input : Theme.BtnOff,
                       !Enabled ? Color.Empty : Focused ? Theme.Accent : _hover ? Theme.Muted : Theme.InputLine);
            int bw = (int)(26 * s);
            string text = SelectedIndex >= 0 ? GetItemText(Items[SelectedIndex]) : (string)Tag ?? "";  // Tag: hint while nothing is picked
            TextRenderer.DrawText(g, text, Font, new Rectangle((int)(6 * s), 0, Width - bw - (int)(6 * s), Height),
                !Enabled ? Theme.Disabled : SelectedIndex >= 0 ? Theme.Fg : Theme.Muted,
                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            using (var f = new Font(Theme.IconFont, Font.SizeInPoints * 0.8f))
                TextRenderer.DrawText(g, "\uE70D", f, new Rectangle(Width - bw, 0, bw - (int)(2 * s), Height), Enabled ? Theme.Muted : Theme.Disabled,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            bool sel = (e.State & DrawItemState.Selected) != 0;
            using (var b = new SolidBrush(sel ? Theme.Accent : Theme.Input)) e.Graphics.FillRectangle(b, e.Bounds);
            var r = e.Bounds;
            r.X += (int)(6 * Theme.Scale(this));
            r.Width -= (int)(6 * Theme.Scale(this));
            TextRenderer.DrawText(e.Graphics, GetItemText(Items[e.Index]), Font, r, sel ? Theme.Ink : Theme.Fg,
                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    // ------------------------------------------------------------------ Number box
    class NumberBox : NumericUpDown
    {
        public NumberBox()
        {
            BorderStyle = BorderStyle.FixedSingle;
            BackColor = Theme.Input;
            ForeColor = Theme.Fg;
            Controls[0].Paint += PaintArrows;  // the up/down buttons
            Controls[0].MouseUp += delegate { Controls[0].Invalidate(); };
        }

        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); BackColor = Enabled ? Theme.Input : Theme.BtnOff; Controls[0].Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            using (var b = new SolidBrush(BackColor)) g.FillRectangle(b, ClientRectangle);
            using (var p = new Pen(Enabled ? Theme.InputLine : Theme.BtnOff)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        }

        // Windows Forms puts the text at the top; these are the moments when it does.
        protected override void OnLayout(LayoutEventArgs e) { base.OnLayout(e); CenterText(); }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); CenterText(); }
        protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); CenterText(); }

        void CenterText()
        {
            if (Controls.Count < 2) return;  // still in the base constructor
            // Only the place: changing its size makes the base class lay it out again.
            Controls[1].Location = new Point((int)(5 * Theme.Scale(this)), 3);
        }

        void PaintArrows(object o, PaintEventArgs e)
        {
            var c = (Control)o;
            var g = e.Graphics;
            float s = Theme.Scale(this), cx = c.Width / 2f, half = c.Height / 2f;
            var at = c.PointToClient(MousePosition);
            bool over = Enabled && c.ClientRectangle.Contains(at);
            g.Clear(BackColor);
            if (over)
                using (var b = new SolidBrush(MouseButtons == MouseButtons.Left ? Theme.BtnDown : Theme.BtnHover))
                    g.FillRectangle(b, 0, at.Y < half ? 0 : half, c.Width, half);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(Enabled ? Theme.Muted : Theme.Disabled))
            {
                float w = 3.5f * s, h = 3.5f * s, up = half / 2, dn = half * 1.5f;
                g.FillPolygon(b, new[] { new PointF(cx - w, up + h / 2), new PointF(cx + w, up + h / 2), new PointF(cx, up - h / 2) });
                g.FillPolygon(b, new[] { new PointF(cx - w, dn - h / 2), new PointF(cx + w, dn - h / 2), new PointF(cx, dn + h / 2) });
            }
        }
    }

    // ------------------------------------------------------------------ Rounded text field
    class RoundField : Painted
    {
        public readonly TextBox Box = new TextBox();

        public RoundField()
        {
            Box.BorderStyle = BorderStyle.None;
            Box.BackColor = Theme.Input;
            Box.ForeColor = Theme.Fg;
            Controls.Add(Box);
            Box.GotFocus += delegate { Invalidate(); };
            Box.LostFocus += delegate { Invalidate(); };
            Cursor = Cursors.IBeam;
        }

        protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); Box.Font = Font; LayoutBox(); }
        protected override void OnResize(EventArgs e) { base.OnResize(e); LayoutBox(); }
        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Box.BackColor = Enabled ? Theme.Input : Theme.BtnOff;
        }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); Box.Focus(); }

        void LayoutBox()
        {
            int pad = (int)(8 * Theme.Scale(this));
            Box.SetBounds(pad, (Height - Box.Height) / 2, Width - 2 * pad, Box.Height);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Smooth(g);
            float s = Theme.Scale(this);
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Theme.Fill(g, r, 6 * s, Enabled ? Theme.Input : Theme.BtnOff,
                       !Enabled ? Color.Empty : Box.Focused ? Theme.Accent : Theme.InputLine);
        }
    }

    // ------------------------------------------------------------------ Status chip
    enum ChipKind { Ok, Wait, Off }

    class Chip : Painted
    {
        ChipKind _kind;
        public ChipKind Kind { get { return _kind; } set { _kind = value; Invalidate(); } }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            using (var f = new Font(Font, FontStyle.Bold))
                Width = TextRenderer.MeasureText(Text, f).Width + (int)(18 * Theme.Scale(this));
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Smooth(g);
            Color bg = _kind == ChipKind.Ok ? Theme.OkBg : (_kind == ChipKind.Wait ? Theme.WaitBg : Theme.OffBg);
            Color fg = _kind == ChipKind.Ok ? Theme.Ok : (_kind == ChipKind.Wait ? Theme.Wait : Theme.Muted);
            Theme.Fill(g, new RectangleF(0, 0, Width - 1, Height - 1), (Height - 1) / 2f, bg, Color.Empty);
            using (var f = new Font(Font, FontStyle.Bold))
                TextRenderer.DrawText(g, Text, f, ClientRectangle, fg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    // ------------------------------------------------------------------ Panel list (sidebar)
    enum DotKind { Ok, Wait, Idle, Off }

    class PanelRow
    {
        public string Name, Detail;
        public DotKind Dot;
    }

    class PanelList : ListBox
    {
        public Func<object, PanelRow> Describe;

        public PanelList()
        {
            DrawMode = DrawMode.OwnerDrawFixed;
            BorderStyle = BorderStyle.None;
            IntegralHeight = false;
            SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Theme.DarkScrollBars(Handle); }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            ItemHeight = Font.Height * 2 + (int)(14 * Theme.Scale(this));
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= Items.Count) return;
            var g = e.Graphics;
            float s = Theme.Scale(this);
            using (var b = new SolidBrush(BackColor)) g.FillRectangle(b, e.Bounds);
            Theme.Smooth(g);
            bool sel = (e.State & DrawItemState.Selected) != 0;
            var r = new RectangleF(e.Bounds.X + 0.5f, e.Bounds.Y + 2 * s, e.Bounds.Width - 1.5f, e.Bounds.Height - 4 * s);
            if (sel) Theme.Fill(g, r, 7 * s, Theme.Accent, Color.Empty);

            var row = Describe != null ? Describe(Items[e.Index]) : new PanelRow { Name = Items[e.Index].ToString(), Detail = "" };
            float d = 8 * s, dx = r.X + 12 * s, dy = r.Y + (r.Height - d) / 2;
            // Darker dots over the light selected row.
            Color dot = row.Dot == DotKind.Ok ? (sel ? Color.FromArgb(8, 104, 70) : Theme.Ok)
                      : row.Dot == DotKind.Wait ? (sel ? Color.FromArgb(150, 78, 0) : Theme.Wait)
                      : (sel ? Color.FromArgb(58, 88, 118) : Theme.Muted);
            if (row.Dot == DotKind.Off) using (var p = new Pen(dot, 1.5f * s)) g.DrawEllipse(p, dx, dy, d, d);
            else using (var b = new SolidBrush(dot)) g.FillEllipse(b, dx, dy, d, d);

            int tx = (int)(dx + d + 9 * s), tw = (int)(r.Right - tx - 6 * s);
            int lh = Font.Height;
            int ty = (int)(r.Y + (r.Height - 2 * lh) / 2);
            using (var f = new Font(Font, FontStyle.Bold))
                TextRenderer.DrawText(g, row.Name, f, new Rectangle(tx, ty, tw, lh), sel ? Theme.Ink : Theme.Fg,
                    TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            using (var f = new Font(Font.FontFamily, Font.SizeInPoints * 0.9f))
                TextRenderer.DrawText(g, row.Detail, f, new Rectangle(tx, ty + lh, tw, lh), sel ? Color.FromArgb(40, 66, 94) : Theme.Muted,
                    TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }
}
