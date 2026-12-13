using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TabBalanceUI
{
    internal sealed class NavItem
    {
        public string Key;
        public string Title;
        public int Count;
        public int Changed;
        public int Level;
        public bool IsSection;
    }

    internal sealed class NavList : Control
    {
        public readonly List<NavItem> Items = new List<NavItem>();
        public string Selected = "all";
        public event EventHandler SelectedChanged;
        int hover = -1;
        int scroll;

        public NavList()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg1;
        }

        int H(int i) { return Theme.Px(Items[i].Level == 0 ? 34 : 28); }

        int TotalH()
        {
            int h = Theme.Px(6);
            for (int i = 0; i < Items.Count; i++) h += H(i);
            return h;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Bg1);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int y = Theme.Px(6) - scroll;
            for (int i = 0; i < Items.Count; i++)
            {
                NavItem it = Items[i];
                int h = H(i);
                RectangleF r = new RectangleF(Theme.Px(8), y, Width - Theme.Px(16), h);
                bool sel = it.Key == Selected;
                if (sel) Theme.FillRound(g, r, Theme.Px(7), Theme.Mix(Theme.Accent, Theme.Bg1, 0.84));
                else if (i == hover) Theme.FillRound(g, r, Theme.Px(7), Theme.Bg2);
                if (sel)
                {
                    using (SolidBrush b = new SolidBrush(Theme.Accent))
                        g.FillRectangle(b, r.X + Theme.Px(1), y + h / 2 - Theme.Px(8), Theme.Px(3), Theme.Px(16));
                }

                float x = r.X + (it.Level == 0 ? Theme.Px(14) : Theme.Px(28));
                Color fg = sel ? Theme.Fg : (it.Level == 0 ? Theme.Dim : Theme.Dim2);
                Font f = it.Level == 0 ? Theme.Body : Theme.Small;
                Theme.TextEllipsis(g, it.Title, f, fg, new RectangleF(x, y, r.Width - Theme.Px(60), h), ContentAlignment.MiddleLeft);

                string cnt = it.Count.ToString();
                Color cc = it.Changed > 0 ? Theme.Gold : Theme.Dim2;
                Theme.Text(g, cnt, Theme.Tiny, cc, new RectangleF(r.Right - Theme.Px(52), y, Theme.Px(42), h), ContentAlignment.MiddleRight);
                if (it.Changed > 0 && it.Key != "all")
                {
                    Theme.Dot(g, r.Right - Theme.Px(58), y + h / 2f, Theme.Px(2.5f), Theme.Gold);
                }
                y += h;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = HitTest(e.Y);
            if (idx != hover) { hover = idx; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hover = -1;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int idx = HitTest(e.Y);
            if (idx < 0) return;
            Selected = Items[idx].Key;
            Invalidate();
            if (SelectedChanged != null) SelectedChanged(this, EventArgs.Empty);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            int max = Math.Max(0, TotalH() - Height);
            scroll -= e.Delta / 120 * Theme.Px(48);
            if (scroll < 0) scroll = 0;
            if (scroll > max) scroll = max;
            Invalidate();
        }

        int HitTest(int y)
        {
            int cy = Theme.Px(6) - scroll;
            for (int i = 0; i < Items.Count; i++)
            {
                int h = H(i);
                if (y >= cy && y < cy + h) return i;
                cy += h;
            }
            return -1;
        }
    }

    // ---------------------------------------------------------------- 深色小对话框

    internal sealed class Dlg : Form
    {
        string body = "";

        internal Dlg(string title, string text, string ok, bool cancel)
        {
            Text = title;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Bg1;
            ShowInTaskbar = false;
            Width = Theme.Px(500);
            body = text ?? "";
            DoubleBuffered = true;

            int bodyW = Width - Theme.Px(48);
            int bodyH = Math.Max(Theme.Px(24), Theme.MeasureBlock(body, Theme.Body, bodyW));
            Height = Theme.Px(52) + bodyH + Theme.Px(34) + Theme.Px(56);
            if (Height > Theme.Px(560)) Height = Theme.Px(560);

            Btn b1 = new Btn();
            b1.Text = ok;
            b1.Kind = BtnKind.Primary;
            b1.Tint = Theme.Accent;
            b1.Surface = Theme.Bg1;
            b1.BackColor = Theme.Bg1;
            b1.Bounds = new Rectangle(Width - Theme.Px(cancel ? 210 : 122), Height - Theme.Px(56), Theme.Px(96), Theme.Px(34));
            b1.Click += delegate { DialogResult = DialogResult.OK; Close(); };
            Controls.Add(b1);

            if (cancel)
            {
                Btn b2 = new Btn();
                b2.Text = L.S("取消", "Cancel");
                b2.Kind = BtnKind.Ghost;
                b2.Surface = Theme.Bg1;
                b2.BackColor = Theme.Bg1;
                b2.Bounds = new Rectangle(Width - Theme.Px(320), Height - Theme.Px(56), Theme.Px(96), Theme.Px(34));
                b2.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
                Controls.Add(b2);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Theme.StrokeRound(g, new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), Theme.Px(10), Theme.Line2, 1f);
            Theme.Text(g, Text, Theme.H3, Theme.Fg, new RectangleF(Theme.Px(24), Theme.Px(18), Width - Theme.Px(48), Theme.Px(26)), ContentAlignment.MiddleLeft);
            Theme.TextBlock(g, body, Theme.Body, Theme.Dim,
                new RectangleF(Theme.Px(24), Theme.Px(52), Width - Theme.Px(48), Height - Theme.Px(52) - Theme.Px(72)));
        }

        public static bool Show(IWin32Window owner, string title, string text, string okText)
        {
            using (Dlg d = new Dlg(title, text, okText, true)) return d.ShowDialog(owner) == DialogResult.OK;
        }

        public static void Info(IWin32Window owner, string title, string text)
        {
            using (Dlg d = new Dlg(title, text, L.S("知道了", "OK"), false)) d.ShowDialog(owner);
        }

        public static Dlg Make(string title, string text, string okText, bool cancel)
        {
            return new Dlg(title, text, okText, cancel);
        }
    }
}
