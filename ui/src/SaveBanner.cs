using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TabBalanceUI
{
    /// <summary>“还有改动没写进游戏”的金色横条，整条可点，直接保存。</summary>
    internal sealed class SaveBanner : Control
    {
        public string Message = "";
        public event EventHandler Save;
        bool hover;

        public SaveBanner()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Visible = false;
            Font = Theme.Body;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (Save != null) Save(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color top = hover ? Theme.Mix(Theme.Gold, Color.White, 0.06) : Theme.Gold;
            Color bottom = hover ? Theme.Mix(Theme.Gold, Theme.Bg1, 0.55) : Theme.Mix(Theme.Gold, Theme.Bg1, 0.68);
            using (LinearGradientBrush b = new LinearGradientBrush(
                new Rectangle(0, 0, Math.Max(1, Width), Math.Max(1, Height)), top, bottom, 90f))
                g.FillRectangle(b, 0, 0, Width, Height);

            float cy = Height / 2f;
            Theme.Dot(g, Theme.Px(26), cy, Theme.Px(4), Color.White);

            Theme.Text(g, Message, Theme.BodyB, Color.FromArgb(38, 30, 12),
                new RectangleF(Theme.Px(40), 0, Width - Theme.Px(220), Height), ContentAlignment.MiddleLeft);

            string btn = L.S("立即写入游戏  →", "Save to game  →");
            float bw = TextRenderer.MeasureText(btn, Theme.BodyB).Width + Theme.Px(28);
            RectangleF r = new RectangleF(Width - Theme.Px(20) - bw, cy - Theme.Px(15), bw, Theme.Px(30));
            Theme.FillRound(g, r, Theme.Px(7), Color.FromArgb(46, 36, 14));
            Theme.Text(g, btn, Theme.BodyB, Color.White, r, ContentAlignment.MiddleCenter);
        }
    }
}
