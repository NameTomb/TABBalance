using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace TabBalanceUI
{
    internal static class Theme
    {
        public static Color Bg0 = Hex("0E1116");
        public static Color Bg1 = Hex("151A21");
        public static Color Bg2 = Hex("1A212B");
        public static Color Bg3 = Hex("222A36");
        public static Color Line = Hex("252D3A");
        public static Color Line2 = Hex("313B4A");
        public static Color Fg = Hex("E9EDF3");
        public static Color Dim = Hex("8B96A6");
        public static Color Dim2 = Hex("5F6A7A");
        public static Color Accent = Hex("4E9CF5");
        public static Color Accent2 = Hex("2B6FBF");
        public static Color Gold = Hex("F0B23A");
        public static Color Green = Hex("3FBF84");
        public static Color Red = Hex("E05C4B");

        public static float S = 1f;
        public static int Px(float v) { int i = (int)Math.Round(v * S); return i < 1 ? 1 : i; }

        public static Font H1, H2, H3, Body, BodyB, Small, SmallB, Tiny, Num, NumB, Icon, IconBig;

        public static void Init(float scale)
        {
            S = scale;
            float b = 9f * scale;
            H1 = new Font("Microsoft YaHei UI", 15f * scale, FontStyle.Regular, GraphicsUnit.Point);
            H2 = new Font("Microsoft YaHei UI", 11.5f * scale, FontStyle.Regular, GraphicsUnit.Point);
            H3 = new Font("Microsoft YaHei UI", 10f * scale, FontStyle.Regular, GraphicsUnit.Point);
            Body = new Font("Microsoft YaHei UI", b, FontStyle.Regular, GraphicsUnit.Point);
            BodyB = new Font("Microsoft YaHei UI", b, FontStyle.Bold, GraphicsUnit.Point);
            Small = new Font("Microsoft YaHei UI", 8.25f * scale, FontStyle.Regular, GraphicsUnit.Point);
            SmallB = new Font("Microsoft YaHei UI", 8.25f * scale, FontStyle.Bold, GraphicsUnit.Point);
            Tiny = new Font("Microsoft YaHei UI", 7.5f * scale, FontStyle.Regular, GraphicsUnit.Point);
            Num = new Font("Consolas", 9.5f * scale, FontStyle.Regular, GraphicsUnit.Point);
            NumB = new Font("Consolas", 9.5f * scale, FontStyle.Bold, GraphicsUnit.Point);
            Icon = new Font("Segoe UI Symbol", 10f * scale, FontStyle.Regular, GraphicsUnit.Point);
            IconBig = new Font("Segoe UI Symbol", 12f * scale, FontStyle.Regular, GraphicsUnit.Point);
        }

        public static Color Hex(string s)
        {
            int v = int.Parse(s, System.Globalization.NumberStyles.HexNumber);
            return Color.FromArgb((v >> 16) & 0xFF, (v >> 8) & 0xFF, v & 0xFF);
        }

        public static Color Mix(Color a, Color b, double t)
        {
            t = t < 0 ? 0 : (t > 1 ? 1 : t);
            return Color.FromArgb(
                (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t),
                (int)Math.Round(a.B + (b.B - a.B) * t));
        }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            GraphicsPath p = new GraphicsPath();
            if (rad <= 0.5f) { p.AddRectangle(r); return p; }
            float d = rad * 2;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRound(Graphics g, RectangleF r, float rad, Color c)
        {
            using (GraphicsPath p = Round(r, rad))
            using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, p);
        }

        public static void StrokeRound(Graphics g, RectangleF r, float rad, Color c, float w)
        {
            using (GraphicsPath p = Round(r, rad))
            using (Pen pen = new Pen(c, w)) g.DrawPath(pen, p);
        }

        public static void Text(Graphics g, string s, Font f, Color c, RectangleF r, ContentAlignment align)
        {
            TextFormatFlags fl = TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsClipping;
            if (align == ContentAlignment.MiddleLeft || align == ContentAlignment.TopLeft || align == ContentAlignment.BottomLeft) fl |= TextFormatFlags.Left;
            else if (align == ContentAlignment.MiddleRight || align == ContentAlignment.TopRight || align == ContentAlignment.BottomRight) fl |= TextFormatFlags.Right;
            else fl |= TextFormatFlags.HorizontalCenter;
            if (align == ContentAlignment.MiddleLeft || align == ContentAlignment.MiddleCenter || align == ContentAlignment.MiddleRight) fl |= TextFormatFlags.VerticalCenter;
            else if (align == ContentAlignment.TopLeft || align == ContentAlignment.TopCenter || align == ContentAlignment.TopRight) fl |= TextFormatFlags.Top;
            else fl |= TextFormatFlags.Bottom;
            TextRenderer.DrawText(g, s, f, Rectangle.Round(r), c, fl);
        }

        public static void TextEllipsis(Graphics g, string s, Font f, Color c, RectangleF r, ContentAlignment align)
        {
            TextFormatFlags fl = TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.PreserveGraphicsClipping;
            if (align == ContentAlignment.MiddleLeft) fl |= TextFormatFlags.Left | TextFormatFlags.VerticalCenter;
            else if (align == ContentAlignment.MiddleRight) fl |= TextFormatFlags.Right | TextFormatFlags.VerticalCenter;
            else fl |= TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter;
            TextRenderer.DrawText(g, s, f, Rectangle.Round(r), c, fl);
        }

        public static void TextBlock(Graphics g, string s, Font f, Color c, RectangleF r)
        {
            TextFormatFlags fl = TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix
                | TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.PreserveGraphicsClipping;
            TextRenderer.DrawText(g, s ?? "", f, Rectangle.Round(r), c, fl);
        }

        public static int MeasureBlock(string s, Font f, int width)
        {
            return TextRenderer.MeasureText(s ?? "", f, new Size(width, 4000),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Height;
        }

        public static void Dot(Graphics g, float cx, float cy, float r, Color c)
        {
            using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, cx - r, cy - r, r * 2, r * 2);
        }
    }

    // ---------------------------------------------------------------- 按钮

    internal enum BtnKind { Primary, Ghost, Icon, Link }

    internal sealed class Btn : Control
    {
        public BtnKind Kind = BtnKind.Ghost;
        public Color Tint = Theme.Accent;
        public Color Surface = Color.Transparent;   // painted first: panels are flat colours
        public bool Selected;
        public bool Small;
        bool hover, down;

        public Btn()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Font = Theme.Body;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { down = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Surface != Color.Transparent)
            {
                using (SolidBrush sb = new SolidBrush(Surface)) g.FillRectangle(sb, 0, 0, Width, Height);
            }
            RectangleF r = new RectangleF(0, 0, Width - 1, Height - 1);
            float rad = Theme.Px(7);
            Color fg = Theme.Fg;
            bool on = Enabled;
            if (!on) fg = Theme.Dim2;

            if (Kind == BtnKind.Primary)
            {
                Color c1 = Selected ? Tint : Theme.Mix(Tint, Color.White, hover ? 0.10 : 0.0);
                if (down) c1 = Theme.Mix(Tint, Color.Black, 0.18);
                if (!on) c1 = Theme.Bg3;
                Theme.FillRound(g, r, rad, c1);
                fg = on ? Color.White : Theme.Dim2;
            }
            else if (Kind == BtnKind.Ghost)
            {
                if (Selected) Theme.FillRound(g, r, rad, Theme.Mix(Theme.Accent, Theme.Bg2, 0.75));
                else if (hover) Theme.FillRound(g, r, rad, Theme.Bg3);
                if (!Selected) Theme.StrokeRound(g, r, rad, hover ? Theme.Line2 : Theme.Line, 1f);
                if (Selected) fg = Theme.Fg;
                if (!on) fg = Theme.Dim2;
            }
            else if (Kind == BtnKind.Icon)
            {
                if (hover) Theme.FillRound(g, r, rad, down ? Theme.Bg3 : Theme.Mix(Theme.Bg3, Theme.Bg2, 0.4));
                fg = hover ? Theme.Fg : Theme.Dim;
                if (!on) fg = Theme.Dim2;
            }
            else
            {
                fg = hover ? Theme.Fg : Theme.Accent;
                if (!on) fg = Theme.Dim2;
            }

            Font f = Small ? Theme.Small : Theme.Body;
            if (Text == "✕" || Text == "—") f = Theme.IconBig;
            Theme.Text(g, Text, f, fg, r, ContentAlignment.MiddleCenter);
        }
    }

    // ---------------------------------------------------------------- 搜索框

    internal sealed class SearchBox : Control
    {
        readonly TextBox box;
        string placeholder = L.S("搜索", "Search");
        public event EventHandler Changed;

        public string Query { get { return box.Text; } }

        public SearchBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            box = new TextBox();
            box.BorderStyle = BorderStyle.None;
            box.BackColor = Theme.Bg2;
            box.ForeColor = Theme.Fg;
            box.Font = Theme.Body;
            box.TextChanged += delegate { if (Changed != null) Changed(this, EventArgs.Empty); Invalidate(); };
            Controls.Add(box);
            Height = Theme.Px(34);
        }

        public string Placeholder { get { return placeholder; } set { placeholder = value; Invalidate(); } }

        public void SetQuery(string q) { box.Text = q; }

        public void Clear() { box.Text = ""; }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            box.Location = new Point(Theme.Px(30), (Height - box.PreferredHeight) / 2);
            box.Width = Math.Max(10, Width - Theme.Px(42));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool focus = box.Focused;
            RectangleF r = new RectangleF(0, 0, Width - 1, Height - 1);
            Theme.FillRound(g, r, Theme.Px(8), focus ? Theme.Bg3 : Theme.Bg2);
            Theme.StrokeRound(g, r, Theme.Px(8), focus ? Theme.Accent2 : Theme.Line, 1f);
            // 放大镜
            float mx = Theme.Px(12), my = Height / 2f - Theme.Px(2), mr = Theme.Px(5);
            using (Pen pen = new Pen(focus ? Theme.Accent : Theme.Dim2, Theme.Px(1.6f)))
            {
                g.DrawEllipse(pen, mx - mr, my - mr, mr * 2, mr * 2);
                g.DrawLine(pen, mx + mr * 0.72f, my + mr * 0.72f, mx + mr * 1.9f, my + mr * 1.9f);
            }
            if (box.Text.Length == 0 && !focus)
                Theme.Text(g, placeholder, Theme.Body, Theme.Dim2, new RectangleF(Theme.Px(30), 0, Width - Theme.Px(40), Height), ContentAlignment.MiddleLeft);
        }

        protected override void OnMouseDown(MouseEventArgs e) { box.Focus(); base.OnMouseDown(e); }
    }
}
