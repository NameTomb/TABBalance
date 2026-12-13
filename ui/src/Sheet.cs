using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TabBalanceUI
{
    internal enum RowKind { Section, Sub, CardHead, GroupHead, Prop, Pad }

    internal sealed class Row
    {
        public RowKind Kind;
        public int Y;
        public int H;
        public object Ref;
        public Card Card;
        public int Aux;
    }

    internal sealed class CardBox
    {
        public Card Card;
        public int Top;
        public int Bottom;
    }

    internal sealed class Sheet : Control
    {
        public CfgDoc Doc;
        public string Filter = "";
        public bool OnlyChanged;
        public int ScopeSection = -1;
        public int ScopeBlock = -1;
        public int VisibleCount { get; private set; }
        public bool HasLayout { get { return rows.Count > 0; } }
        public event EventHandler ChangedStat;
        public event EventHandler HoverChanged;

        public bool PointOnTrack(Point p)
        {
            return p.X >= TrackX0 - Theme.Px(14) && p.X <= TrackX1 + Theme.Px(14);
        }

        public PropItem HoverProp
        {
            get
            {
                Row r = (hoverRow >= 0 && hoverRow < rows.Count) ? rows[hoverRow] : null;
                return (r != null && r.Kind == RowKind.Prop) ? (PropItem)r.Ref : null;
            }
        }

        readonly List<Row> rows = new List<Row>();
        readonly List<CardBox> boxes = new List<CardBox>();
        int scroll;
        int contentH;
        bool draggingBar;
        int dragStartY;
        int dragStartScroll;
        PropItem dragProp;
        int hoverRow = -1;
        bool hoverReset;
        TextBox editor;
        PropItem editing;

        public Sheet()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Theme.Bg0;
            TabStop = true;
        }

        public int Scroll { get { return scroll; } }

        public Row RowAt(int index) { return index >= 0 && index < rows.Count ? rows[index] : null; }
        public int RowCount { get { return rows.Count; } }
        public bool EditorOpen { get { return editor != null; } }

        public string EditorText
        {
            get { return editor == null ? null : editor.Text; }
            set { if (editor != null) editor.Text = value; }
        }

        // ------------------------------------------------------------ 布局

        int ContentWidth { get { return Width - Theme.Px(10); } }

        public void Rebuild()
        {
            CommitEditor();
            rows.Clear();
            boxes.Clear();
            if (Doc != null)
            {
                int y = Theme.Px(14);
                VisibleCount = 0;
                for (int i = 0; i < Doc.Sections.Count; i++)
                {
                    if (ScopeSection >= 0 && i != ScopeSection) continue;
                    Section s = Doc.Sections[i];
                    List<Card> cards = VisibleCards(s);
                    if (cards.Count == 0) continue;

                    if (ScopeSection < 0)
                    {
                        int matched = 0;
                        for (int ci = 0; ci < cards.Count; ci++)
                            for (int gi = 0; gi < cards[ci].Groups.Count; gi++)
                                matched += VisibleItems(cards[ci], cards[ci].Groups[gi]).Count;
                        Row rh = new Row();
                        rh.Kind = RowKind.Section;
                        rh.Y = y;
                        rh.H = Theme.Px(46);
                        rh.Ref = s;
                        rh.Aux = matched;
                        rows.Add(rh);
                        y += rh.H;
                    }

                    for (int b = 0; b < s.Blocks.Count; b++)
                    {
                        if (ScopeBlock >= 0 && b != ScopeBlock) continue;
                        SubBlock sb = s.Blocks[b];
                        List<Card> vis = VisibleCards(sb);
                        if (vis.Count == 0) continue;
                        if (sb.Title != null && !OnlyChanged)
                        {
                            Row sr = new Row();
                            sr.Kind = RowKind.Sub;
                            sr.Y = y;
                            sr.H = Theme.Px(32);
                            sr.Ref = sb;
                            rows.Add(sr);
                            y += sr.H;
                        }
                        for (int c = 0; c < vis.Count; c++)
                        {
                            Card card = vis[c];
                            int top = y;
                            Row ch = new Row();
                            ch.Kind = RowKind.CardHead;
                            ch.Y = y;
                            ch.H = Theme.Px(48);
                            ch.Ref = card;
                            ch.Card = card;
                            rows.Add(ch);
                            y += ch.H;

                            bool open = card.Expanded || Filter.Length > 0 || OnlyChanged;
                            for (int gi = 0; gi < card.Groups.Count; gi++)
                                VisibleCount += VisibleItems(card, card.Groups[gi]).Count;
                            if (open)
                            {
                                for (int gi = 0; gi < card.Groups.Count; gi++)
                                {
                                    Group grp = card.Groups[gi];
                                    List<PropItem> items = VisibleItems(card, grp);
                                    if (items.Count == 0) continue;
                                    if (grp.Title != null)
                                    {
                                        Row gh = new Row();
                                        gh.Kind = RowKind.GroupHead;
                                        gh.Y = y;
                                        gh.H = Theme.Px(32);
                                        gh.Ref = grp;
                                        gh.Card = card;
                                        rows.Add(gh);
                                        y += gh.H;
                                    }
                                    for (int k = 0; k < items.Count; k++)
                                    {
                                        Row pr = new Row();
                                        pr.Kind = RowKind.Prop;
                                        pr.Y = y;
                                        pr.H = Theme.Px(36);
                                        pr.Ref = items[k];
                                        pr.Card = card;
                                        rows.Add(pr);
                                        y += pr.H;
                                    }
                                }
                                y += Theme.Px(10);
                            }
                            CardBox cb = new CardBox();
                            cb.Card = card;
                            cb.Top = top;
                            cb.Bottom = y - Theme.Px(4);
                            boxes.Add(cb);
                            y += Theme.Px(10);
                        }
                    }
                    y += Theme.Px(6);
                }
                contentH = y;
            }
            else contentH = 0;
            ClampScroll();
            Invalidate();
        }

        List<Card> VisibleCards(Section s)
        {
            List<Card> list = new List<Card>();
            for (int i = 0; i < s.Blocks.Count; i++)
                list.AddRange(VisibleCards(s.Blocks[i]));
            return list;
        }

        List<Card> VisibleCards(SubBlock sb)
        {
            List<Card> list = new List<Card>();
            for (int i = 0; i < sb.Cards.Count; i++)
                if (CardVisible(sb.Cards[i])) list.Add(sb.Cards[i]);
            return list;
        }

        bool CardVisible(Card c)
        {
            bool any = false;
            if (OnlyChanged)
            {
                foreach (PropItem p in c.All) if (p.Changed && MatchText(c, p)) { any = true; break; }
                return any;
            }
            if (Filter.Length == 0) return true;
            if (c.Title.IndexOf(Filter, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (c.Id.IndexOf(Filter, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            foreach (PropItem p in c.All) if (MatchText(c, p)) return true;
            return false;
        }

        bool CardMatchedByName(Card c)
        {
            if (Filter.Length == 0) return true;
            return c.Title.IndexOf(Filter, StringComparison.OrdinalIgnoreCase) >= 0
                || c.Id.IndexOf(Filter, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        bool MatchText(Card c, PropItem p)
        {
            if (Filter.Length == 0) return true;
            if (CardMatchedByName(c)) return true;
            return p.Label.IndexOf(Filter, StringComparison.OrdinalIgnoreCase) >= 0
                || p.Prop.IndexOf(Filter, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        List<PropItem> VisibleItems(Card c, Group g)
        {
            List<PropItem> list = new List<PropItem>();
            for (int i = 0; i < g.Items.Count; i++)
            {
                PropItem p = g.Items[i];
                if (OnlyChanged && !p.Changed) continue;
                if (!MatchText(c, p)) continue;
                list.Add(p);
            }
            return list;
        }

        void ClampScroll()
        {
            int max = Math.Max(0, contentH - Height + Theme.Px(20));
            if (scroll > max) scroll = max;
            if (scroll < 0) scroll = 0;
        }

        // ------------------------------------------------------------ 绘制

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Bg0);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (Doc == null || rows.Count == 0)
            {
                string msg = Doc == null ? L.S("没有加载配置", "No config loaded") : L.S("没有匹配的条目", "Nothing matches the filter");
                Theme.Text(g, msg, Theme.H3, Theme.Dim2, new RectangleF(0, Height / 2 - 20, Width, 40), ContentAlignment.MiddleCenter);
                return;
            }

            int y = -scroll;
            for (int i = 0; i < boxes.Count; i++)
            {
                CardBox cb = boxes[i];
                RectangleF r = new RectangleF(Theme.Px(6), cb.Top - scroll, ContentWidth - Theme.Px(8), cb.Bottom - cb.Top);
                if (r.Bottom < -10 || r.Top > Height + 10) continue;
                Theme.FillRound(g, r, Theme.Px(10), Theme.Bg2);
                Theme.StrokeRound(g, r, Theme.Px(10), Theme.Line, 1f);

            }

            for (int i = 0; i < rows.Count; i++)
            {
                Row row = rows[i];
                int top = row.Y - scroll;
                if (top + row.H < -4 || top > Height + 4) continue;
                switch (row.Kind)
                {
                    case RowKind.Section: PaintSection(g, row, top); break;
                    case RowKind.Sub: PaintSub(g, row, top); break;
                    case RowKind.CardHead: PaintCardHead(g, row, top); break;
                    case RowKind.GroupHead: PaintGroupHead(g, row, top); break;
                    case RowKind.Prop: PaintProp(g, row, top, i == hoverRow); break;
                }
            }

            PaintBar(g);
        }

        void PaintSection(Graphics g, Row row, int top)
        {
            Section s = (Section)row.Ref;
            RectangleF r = new RectangleF(Theme.Px(14), top, ContentWidth - Theme.Px(24), row.H);
            string secTitle = s.DisplayTitle;
            Theme.Text(g, secTitle, Theme.H2, Theme.Fg, r, ContentAlignment.MiddleLeft);
            int tw = TextRenderer.MeasureText(secTitle, Theme.H2).Width;
            string cnt = (row.Aux > 0 && row.Aux != s.Count) ? (row.Aux + " / " + s.Count + L.S(" 项", " rules")) : (s.Count + L.S(" 项", " rules"));
            Theme.Text(g, cnt, Theme.Small, Theme.Dim2,
                new RectangleF(r.X + tw + Theme.Px(10), top, Theme.Px(80), row.H), ContentAlignment.MiddleLeft);
            using (Pen p = new Pen(Theme.Line, 1f))
                g.DrawLine(p, Theme.Px(14), top + row.H - 1, ContentWidth - Theme.Px(10), top + row.H - 1);
        }

        void PaintSub(Graphics g, Row row, int top)
        {
            SubBlock sb = (SubBlock)row.Ref;
            RectangleF r = new RectangleF(Theme.Px(20), top, ContentWidth - Theme.Px(30), row.H);
            Theme.Text(g, sb.DisplayTitle, Theme.SmallB, Theme.Dim, r, ContentAlignment.MiddleLeft);
        }

        void PaintCardHead(Graphics g, Row row, int top)
        {
            Card c = (Card)row.Ref;
            float x = Theme.Px(20);
            float right = ContentWidth - Theme.Px(16);
            RectangleF tr = new RectangleF(x, top, right - x - Theme.Px(90), row.H);
            // 英文界面用游戏内部 ID 当主标题（cfg 里的中文名放右边做对照），中文界面反过来
            string title = (L.En && c.Id != null) ? c.Id : c.Title;
            string sub = (L.En && c.Id != null) ? c.Title : c.Id;
            Theme.Text(g, title, Theme.H3, Theme.Fg, tr, ContentAlignment.MiddleLeft);
            int tw = TextRenderer.MeasureText(title, Theme.H3).Width;
            float idX = x + tw + Theme.Px(8);
            if (idX < right - Theme.Px(120))
                Theme.Text(g, sub, Theme.Tiny, Theme.Dim2, new RectangleF(idX, top, right - idX - Theme.Px(80), row.H), ContentAlignment.MiddleLeft);

            if (c.ChangedCount > 0)
            {
                string tag = L.S("已改 ", "changed ") + c.ChangedCount;
                float w = TextRenderer.MeasureText(tag, Theme.Small).Width + Theme.Px(16);
                RectangleF chip = new RectangleF(right - w - Theme.Px(34), top + row.H / 2 - Theme.Px(10), w, Theme.Px(20));
                Theme.FillRound(g, chip, Theme.Px(10), Theme.Mix(Theme.Gold, Theme.Bg2, 0.82));
                Theme.Text(g, tag, Theme.Small, Theme.Gold, chip, ContentAlignment.MiddleCenter);
            }
            float cx = right - Theme.Px(16), cyc = top + row.H / 2f, rr = Theme.Px(4);
            PointF[] tri;
            if (c.Expanded) tri = new PointF[] { new PointF(cx - rr, cyc - rr / 1.6f), new PointF(cx + rr, cyc - rr / 1.6f), new PointF(cx, cyc + rr) };
            else tri = new PointF[] { new PointF(cx - rr / 1.6f, cyc - rr), new PointF(cx + rr, cyc), new PointF(cx - rr / 1.6f, cyc + rr) };
            using (SolidBrush b = new SolidBrush(Theme.Dim2)) g.FillPolygon(b, tri);
        }

        static string GroupTitle(Group grp)
        {
            if (grp.Title == null) return "";
            if (!L.En) return grp.Title;
            if (grp.Attack) return "Attack";
            return "Sight / harvest";
        }

        void PaintGroupHead(Graphics g, Row row, int top)
        {
            Group grp = (Group)row.Ref;
            float x = Theme.Px(30);
            string t = "└ " + GroupTitle(grp);
            Theme.Text(g, t, Theme.Small, Theme.Dim,
                new RectangleF(x, top, ContentWidth - x - Theme.Px(20), row.H), ContentAlignment.MiddleLeft);
            if (grp.GrpId != null)
            {
                int tw = TextRenderer.MeasureText(t, Theme.Small).Width;
                Theme.Text(g, grp.GrpId, Theme.Tiny, Theme.Dim2,
                    new RectangleF(x + tw + Theme.Px(8), top, ContentWidth - x - tw - Theme.Px(20), row.H), ContentAlignment.MiddleLeft);
            }
        }

        void PaintProp(Graphics g, Row row, int top, bool hover)
        {
            PropItem p = (PropItem)row.Ref;
            float x0 = Theme.Px(22);
            float x1 = ContentWidth - Theme.Px(14);
            RectangleF hit = new RectangleF(x0 - Theme.Px(6), top, x1 - x0 + Theme.Px(12), row.H);
            if (hover) Theme.FillRound(g, hit, Theme.Px(6), Theme.Mix(Theme.Bg3, Theme.Bg2, 0.45));

            Color lab = p.Changed ? Theme.Fg : Theme.Dim;
            Theme.TextEllipsis(g, p.DisplayLabel, Theme.Body, lab, new RectangleF(x0, top, LabelColumn, row.H), ContentAlignment.MiddleLeft);
            if (p.Changed)
            {
                using (SolidBrush b = new SolidBrush(Theme.Gold))
                    g.FillRectangle(b, x0 - Theme.Px(8), top + Theme.Px(11), Theme.Px(2.5f), row.H - Theme.Px(22));
            }

            float sx = x0 + LabelColumn + Theme.Px(8);
            float sw = x1 - Theme.Px(238) - sx;
            if (sw < Theme.Px(40)) sw = Theme.Px(40);

            if (p.IsBool) PaintSwitch(g, p, sx, top, row.H);
            else PaintSlider(g, p, sx, sw, top, row.H, hover);

            Theme.Text(g, p.ValueText, p.Changed ? Theme.NumB : Theme.Num, p.Changed ? Theme.Gold : Theme.Fg,
                new RectangleF(x1 - Theme.Px(212), top, Theme.Px(72), row.H), ContentAlignment.MiddleRight);
            Theme.Text(g, L.S("原版 ", "vanilla ") + p.VanillaText, Theme.Tiny, Theme.Dim2,
                new RectangleF(x1 - Theme.Px(132), top, Theme.Px(94), row.H), ContentAlignment.MiddleLeft);

            bool showReset = p.Changed || hover;
            if (showReset)
            {
                float cx = x1 - Theme.Px(26);
                float cy = top + row.H / 2f;
                Color rc = hoverReset && hover ? Theme.Fg : (p.Changed ? Theme.Dim : Theme.Dim2);
                Theme.Text(g, "↺", Theme.Body, rc, new RectangleF(cx - Theme.Px(11), top, Theme.Px(22), row.H), ContentAlignment.MiddleCenter);
            }
        }

        void PaintSlider(Graphics g, PropItem p, float x, float w, int top, int h, bool hover)
        {
            float cy = top + h / 2f;
            float trackH = Theme.Px(4);
            float pad = Theme.Px(7);
            float tx = x + pad, tw = Math.Max(Theme.Px(10), w - pad * 2);
            RectangleF bg = new RectangleF(tx, cy - trackH / 2, tw, trackH);
            Theme.FillRound(g, bg, trackH / 2, Theme.Bg3);
            double t = p.T;
            float kx = tx + (float)(tw * t);
            if (kx > tx + 2)
            {
                RectangleF fill = new RectangleF(tx, cy - trackH / 2, Math.Max(trackH, kx - tx), trackH);
                Theme.FillRound(g, fill, trackH / 2, p.Changed ? Theme.Gold : Theme.Accent);
            }
            // 刻度尺：固定 12 格，给“有档位”的视觉参考（吸附按 Step 走）
            using (SolidBrush tb = new SolidBrush(Theme.Mix(Theme.Line2, Theme.Bg2, 0.25)))
            {
                for (int i = 0; i <= 12; i++)
                {
                    float tx2 = tx + tw * (i / 12f);
                    bool major = (i % 3 == 0);
                    g.FillRectangle(tb, tx2 - Theme.Px(0.5f), cy + Theme.Px(5),
                        Math.Max(1f, Theme.Px(1)), major ? Theme.Px(5) : Theme.Px(3));
                }
            }

            double vt = (p.Vanilla - p.RMin) / Math.Max(1e-9, p.RMax - p.RMin);
            float vx = tx + (float)(tw * Math.Max(0, Math.Min(1, vt)));
            using (Pen pen = new Pen(Theme.Dim2, 1f))
                g.DrawLine(pen, vx, cy - Theme.Px(6), vx, cy + Theme.Px(6));

            float kr = hover ? Theme.Px(6.5f) : Theme.Px(5.5f);
            Theme.FillRound(g, new RectangleF(kx - kr, cy - kr, kr * 2, kr * 2), kr, p.Changed ? Theme.Gold : Theme.Fg);
            Theme.FillRound(g, new RectangleF(kx - kr + 1, cy - kr + 1, kr * 2 - 2, kr * 2 - 2), kr - 1, Theme.Bg0);
            Theme.FillRound(g, new RectangleF(kx - kr / 2, cy - kr / 2, kr, kr), kr / 2, p.Changed ? Theme.Gold : Theme.Fg);
        }

        void PaintSwitch(Graphics g, PropItem p, float x, int top, int h)
        {
            float cy = top + h / 2f;
            float w = Theme.Px(40), hh = Theme.Px(20);
            bool on = p.Value != 0;
            RectangleF r = new RectangleF(x, cy - hh / 2, w, hh);
            Theme.FillRound(g, r, hh / 2, on ? Theme.Accent : Theme.Bg3);
            float kr = hh / 2 - Theme.Px(3);
            float kx = on ? r.Right - kr - Theme.Px(3) : r.X + kr + Theme.Px(3);
            Theme.FillRound(g, new RectangleF(kx - kr, cy - kr, kr * 2, kr * 2), kr, Theme.Fg);
        }

        void PaintBar(Graphics g)
        {
            int max = Math.Max(0, contentH - Height + Theme.Px(20));
            if (max <= 0) return;
            float bx = Width - Theme.Px(7);
            float trackW = Theme.Px(4);
            float h = Height - Theme.Px(8);
            float thumbH = Math.Max(Theme.Px(30), h * ((float)Height / (Height + max)));
            float ty = Theme.Px(4) + (h - thumbH) * ((float)scroll / max);
            Theme.FillRound(g, new RectangleF(bx, Theme.Px(4), trackW, h), trackW / 2, Theme.Bg2);
            Theme.FillRound(g, new RectangleF(bx, ty, trackW, thumbH), trackW / 2, Theme.Mix(Theme.Line2, Theme.Dim2, 0.4));
        }

        // ------------------------------------------------------------ 交互

        Row HitRow(int y)
        {
            int my = y + scroll;
            for (int i = 0; i < rows.Count; i++)
            {
                Row r = rows[i];
                if (my >= r.Y && my < r.Y + r.H) return r;
            }
            return null;
        }

        float LabelColumn { get { return Theme.Px(L.En ? 116 : 96); } }
        float TrackX0 { get { return Theme.Px(22) + LabelColumn + Theme.Px(15); } }
        float TrackX1 { get { return ContentWidth - Theme.Px(14) - Theme.Px(238) - Theme.Px(7); } }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            CommitEditor();
            int max = Math.Max(0, contentH - Height + Theme.Px(20));
            if (max > 0 && e.X >= Width - Theme.Px(12))
            {
                draggingBar = true;
                dragStartY = e.Y;
                dragStartScroll = scroll;
                return;
            }
            Row r = HitRow(e.Y);
            if (r == null) return;
            if (r.Kind == RowKind.CardHead)
            {
                Card c = (Card)r.Ref;
                c.Expanded = !c.Expanded;
                Rebuild();
                return;
            }
            if (r.Kind != RowKind.Prop) return;
            PropItem p = (PropItem)r.Ref;
            float x1 = ContentWidth - Theme.Px(14);
            if (e.X > x1 - Theme.Px(42) && e.X < x1 - Theme.Px(10))
            {
                p.Value = p.Vanilla;
                AfterEdit();
                return;
            }
            if (p.IsBool)
            {
                p.Value = p.Value != 0 ? 0 : 1;
                AfterEdit();
                return;
            }
            // 点“当前值”那一格 = 直接输入
            if (e.X >= x1 - Theme.Px(216) && e.X <= x1 - Theme.Px(132))
            {
                BeginEdit(p, r, e.X);
                return;
            }
            float sx = TrackX0;
            float sw = TrackX1 - sx;
            if (e.X >= sx - Theme.Px(12) && e.X <= sx + sw + Theme.Px(12))
            {
                dragProp = p;
                SetFromMouse(p, e.X);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (draggingBar)
            {
                int max = Math.Max(1, contentH - Height + Theme.Px(20));
                int h = Height - Theme.Px(8);
                float thumbH = Math.Max(Theme.Px(30), h * ((float)Height / (Height + max)));
                float span = Math.Max(1, h - thumbH);
                scroll = dragStartScroll + (int)((e.Y - dragStartY) * (max / span));
                Invalidate();
                return;
            }
            if (dragProp != null) { SetFromMouse(dragProp, e.X); return; }

            Row r = HitRow(e.Y);
            int idx = r == null ? -1 : rows.IndexOf(r);
            bool overReset = false;
            if (r != null && r.Kind == RowKind.Prop)
            {
                float x1 = ContentWidth - Theme.Px(14);
                overReset = e.X > x1 - Theme.Px(42) && e.X < x1 - Theme.Px(10);
            }
            if (idx != hoverRow || overReset != hoverReset)
            {
                hoverRow = idx;
                hoverReset = overReset;
                Invalidate();
                if (HoverChanged != null) HoverChanged(this, EventArgs.Empty);
            }
            Cursor = (r != null && (r.Kind == RowKind.CardHead || r.Kind == RowKind.Prop)) ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (draggingBar || dragProp != null)
            {
                draggingBar = false;
                dragProp = null;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hoverRow = -1;
            hoverReset = false;
            Invalidate();
        }

        public int TestDbClicks;

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            TestDbClicks++;
            base.OnMouseDoubleClick(e);
            Row r = HitRow(e.Y);
            if (r == null || r.Kind != RowKind.Prop) return;
            PropItem p = (PropItem)r.Ref;
            if (p.IsBool) return;
            BeginEdit(p, r, e.X);
        }

        void SetFromMouse(PropItem p, int mx)
        {
            float sx = TrackX0;
            float sw = TrackX1 - sx;
            if (sw <= 1) return;
            double t = (mx - sx) / sw;
            p.SetFromT(t);
            AfterEdit();
        }

        void AfterEdit()
        {
            Invalidate();
            if (ChangedStat != null) ChangedStat(this, EventArgs.Empty);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (HandleWheelAt(new Point(e.X, e.Y), e.Delta)) return;
            ScrollByWheel(e.Delta);
        }

        /// <summary>
        /// 滚轮调值只在两种情况下生效：鼠标压在滑块轨道上，或按住 Ctrl。
        /// 其余位置一律滚动列表，避免“滚不动”。
        /// </summary>
        public bool HandleWheelAt(Point clientPoint, int delta)
        {
            Row r = HitRow(clientPoint.Y);
            if (r == null || r.Kind != RowKind.Prop) return false;
            bool onTrack = clientPoint.X >= TrackX0 - Theme.Px(14) && clientPoint.X <= TrackX1 + Theme.Px(14);
            bool ctrl = (ModifierKeys & Keys.Control) == Keys.Control;
            if (!onTrack && !ctrl) return false;
            PropItem p = (PropItem)r.Ref;
            int mult = (ModifierKeys & Keys.Shift) == Keys.Shift ? 10 : 1;
            p.Nudge(delta > 0 ? 1 : -1, mult);
            AfterEdit();
            return true;
        }

        public void ScrollByWheel(int delta)
        {
            scroll -= delta / 120 * Theme.Px(96);
            ClampScroll();
            Invalidate();
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Up || keyData == Keys.Down || keyData == Keys.PageUp || keyData == Keys.PageDown) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            // 鼠标停在哪一行，上下键就微调那一行
            PropItem hp = HoverProp;
            if (hp != null && (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down))
            {
                hp.Nudge(e.KeyCode == Keys.Up ? 1 : -1, e.Shift ? 10 : 1);
                AfterEdit();
                e.SuppressKeyPress = true;
                return;
            }
            if (e.KeyCode == Keys.Down) { scroll += Theme.Px(40); ClampScroll(); Invalidate(); }
            else if (e.KeyCode == Keys.Up) { scroll -= Theme.Px(40); ClampScroll(); Invalidate(); }
            else if (e.KeyCode == Keys.PageDown) { scroll += Height - Theme.Px(60); ClampScroll(); Invalidate(); }
            else if (e.KeyCode == Keys.PageUp) { scroll -= Height - Theme.Px(60); ClampScroll(); Invalidate(); }
        }

        // ------------------------------------------------------------ 行内编辑

        void BeginEdit(PropItem p, Row r, int mx)
        {
            CommitEditor();
            editing = p;
            editor = new TextBox();
            editor.BorderStyle = BorderStyle.FixedSingle;
            editor.BackColor = Theme.Bg0;
            editor.ForeColor = Theme.Fg;
            editor.Font = Theme.NumB;
            editor.Text = p.Fmt(p.Value);
            float x1 = ContentWidth - Theme.Px(14);
            editor.Bounds = new Rectangle((int)(x1 - Theme.Px(250)), r.Y - scroll + Theme.Px(6), Theme.Px(78), Theme.Px(24));
            editor.KeyDown += EditorKey;
            editor.LostFocus += delegate { CommitEditor(); };
            Controls.Add(editor);
            editor.BringToFront();
            editor.Focus();
            editor.SelectAll();
        }

        void EditorKey(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) { CommitEditor(); e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.Escape) { CancelEditor(); e.SuppressKeyPress = true; }
        }

        public void CommitEditor()
        {
            if (editor == null || editing == null) { CancelEditor(); return; }
            double v;
            string txt = editor.Text.Trim();
            if (Num.TryParse(txt, out v))
            {
                editing.Value = v;
                if (ChangedStat != null) ChangedStat(this, EventArgs.Empty);
            }
            CancelEditor();
            Invalidate();
        }

        void CancelEditor()
        {
            if (editor != null)
            {
                Control c = editor;
                editor = null;
                editing = null;
                Controls.Remove(c);
                c.Dispose();
            }
        }

        public void Reload(CfgDoc doc)
        {
            Doc = doc;
            scroll = 0;
            Rebuild();
        }
    }
}
