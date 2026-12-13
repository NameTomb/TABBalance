using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TabBalanceUI
{
    /// <summary>预设选择器：内置官方预设 + exe 同目录“预设文件夹”里的自建预设。</summary>
    internal sealed class PresetForm : Form
    {
        List<PresetPack> packs;
        int selected = -1;
        int hover = -1;
        Btn btnApply, btnSaveAs, btnDelete, btnClose;
        int listTop = 84;

        /// <summary>把当前配置存成新预设；返回写出的路径，失败返回 null。</summary>
        public Func<string, string> OnSaveCurrentAs;
        /// <summary>删除一个自建预设。</summary>
        public Func<PresetPack, bool> OnDelete;
        /// <summary>列表变化后回吐新的预设列表。</summary>
        public Action<List<PresetPack>> OnReload;

        public PresetPack Selected
        {
            get { return (selected >= 0 && selected < packs.Count) ? packs[selected] : null; }
        }

        public PresetForm(List<PresetPack> list)
        {
            packs = list ?? new List<PresetPack>();
            Text = L.S("预设", "Presets");
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Bg1;
            ShowInTaskbar = false;
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw, true);
            KeyPreview = true;
            Relayout();
        }

        void Relayout()
        {
            int rows = Math.Max(1, packs.Count);
            ClientSize = new Size(Theme.Px(640), Theme.Px(listTop + rows * 76 + 86));
            if (btnApply != null) { Controls.Clear(); btnApply = null; }

            int y = ClientSize.Height - Theme.Px(60);
            btnApply = Mk(L.S("套用", "Apply"), ClientSize.Width - Theme.Px(24) - Theme.Px(96), y, Theme.Px(96));
            btnApply.Kind = BtnKind.Primary;
            btnApply.Tint = Theme.Accent;
            btnApply.Enabled = selected >= 0;
            btnApply.Click += delegate { Finish(); };

            btnClose = Mk(L.S("关闭", "Close"), btnApply.Left - Theme.Px(8) - Theme.Px(88), y, Theme.Px(88));
            btnClose.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            btnDelete = Mk(L.S("删除", "Delete"), btnApply.Left - Theme.Px(8) - Theme.Px(88) - Theme.Px(8) - Theme.Px(80), y, Theme.Px(80));
            btnDelete.Click += delegate { DeleteSelected(); };

            btnSaveAs = Mk(L.S("存为新预设…", "Save as preset…"), Theme.Px(24), y, Theme.Px(120));
            btnSaveAs.Click += delegate { SaveCurrentAs();

            };

            if (selected < 0 && packs.Count > 0) selected = 0;
            UpdateButtons();
        }

        void UpdateButtons()
        {
            bool has = selected >= 0 && selected < packs.Count;
            if (btnApply != null) btnApply.Enabled = has;
            if (btnDelete != null) btnDelete.Enabled = has && !packs[selected].BuiltIn;
        }

        Btn Mk(string text, int x, int y, int w)
        {
            Btn b = new Btn();
            b.Text = text;
            b.Kind = BtnKind.Ghost;
            b.Surface = Theme.Bg1;
            b.BackColor = Theme.Bg1;
            b.Bounds = new Rectangle(x, y, w, Theme.Px(34));
            Controls.Add(b);
            return b;
        }

        int RowH { get { return Theme.Px(76); } }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Theme.StrokeRound(g, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Theme.Px(10), Theme.Line2, 1f);

            Theme.Text(g, L.S("预设", "Presets"), Theme.H2, Theme.Fg, new RectangleF(Theme.Px(24), Theme.Px(16), Theme.Px(200), Theme.Px(28)), ContentAlignment.MiddleLeft);
            Theme.Text(g, L.S("官方预设随程序内置；自建预设放在 预设文件夹 里（游戏目录或 exe 同目录），改完可以存回来",
                    "Official presets are built in; your own presets live in the 预设文件夹 next to the game or the exe"),
                Theme.Tiny, Theme.Dim2, new RectangleF(Theme.Px(24), Theme.Px(46), ClientSize.Width - Theme.Px(48), Theme.Px(20)), ContentAlignment.MiddleLeft);

            if (packs.Count == 0)
            {
                Theme.Text(g, L.S("还没有任何预设", "No presets yet"), Theme.Body, Theme.Dim2,
                    new RectangleF(0, listTop, ClientSize.Width, RowH), ContentAlignment.MiddleCenter);
                return;
            }

            for (int i = 0; i < packs.Count; i++)
            {
                PresetPack p = packs[i];
                RectangleF r = new RectangleF(Theme.Px(20), Theme.Px(listTop) + i * RowH, ClientSize.Width - Theme.Px(40), RowH - Theme.Px(6));
                bool sel = i == selected;
                Theme.FillRound(g, r, Theme.Px(8), sel ? Theme.Mix(Theme.Accent, Theme.Bg1, 0.86) : (i == hover ? Theme.Bg2 : Theme.Mix(Theme.Bg2, Theme.Bg1, 0.55)));
                Theme.StrokeRound(g, r, Theme.Px(8), sel ? Theme.Accent2 : Theme.Line, 1f);
                if (sel)
                {
                    using (SolidBrush b = new SolidBrush(Theme.Accent))
                        g.FillRectangle(b, r.X + 1, r.Y + Theme.Px(14), Theme.Px(3), r.Height - Theme.Px(28));
                }

                // 来源徽标
                string badge = p.BuiltIn ? L.S("官方", "built-in") : L.S("自建", "custom");
                Color bc = p.BuiltIn ? Theme.Dim : Theme.Gold;
                float bw = TextRenderer.MeasureText(badge, Theme.Tiny).Width + Theme.Px(12);
                RectangleF br = new RectangleF(r.X + Theme.Px(14), r.Y + Theme.Px(10), bw, Theme.Px(17));
                Theme.FillRound(g, br, Theme.Px(8), p.BuiltIn ? Theme.Bg3 : Theme.Mix(Theme.Gold, Theme.Bg2, 0.84));
                Theme.Text(g, badge, Theme.Tiny, bc, br, ContentAlignment.MiddleCenter);

                Theme.Text(g, p.DisplayName, Theme.BodyB, Theme.Fg,
                    new RectangleF(br.Right + Theme.Px(8), r.Y + Theme.Px(8), r.Width - bw - Theme.Px(120), Theme.Px(22)), ContentAlignment.MiddleLeft);

                string desc = (p.DisplayDesc ?? "").Replace("\n", "  ·  ").Trim();
                if (desc.Length == 0) desc = L.S("（无说明）", "(no description)");
                Theme.TextEllipsis(g, desc, Theme.Small, Theme.Dim,
                    new RectangleF(r.X + Theme.Px(14), r.Y + Theme.Px(34), r.Width - Theme.Px(28), Theme.Px(20)), ContentAlignment.MiddleLeft);

                Theme.Text(g, p.RuleCount + L.S(" 条", " rules"), Theme.Tiny, Theme.Dim2,
                    new RectangleF(r.Right - Theme.Px(90), r.Y + Theme.Px(8), Theme.Px(76), Theme.Px(22)), ContentAlignment.MiddleRight);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int idx = Hit(e.Y);
            if (idx < 0) return;
            if (idx == selected) { Finish(); return; }
            selected = idx;
            UpdateButtons();
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = Hit(e.Y);
            if (idx != hover) { hover = idx; Invalidate(); }
            Cursor = idx >= 0 ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            int idx = Hit(e.Y);
            if (idx >= 0) { selected = idx; UpdateButtons(); Finish(); }
        }

        int Hit(int y)
        {
            if (y < Theme.Px(listTop)) return -1;
            int idx = (y - Theme.Px(listTop)) / RowH;
            return (idx >= 0 && idx < packs.Count) ? idx : -1;
        }

        void Finish()
        {
            if (selected < 0) return;
            DialogResult = DialogResult.OK;
            Close();
        }

        void SaveCurrentAs()
        {
            if (OnSaveCurrentAs == null) return;
            string name = InputDlg.Show(this, L.S("存为新预设", "Save as preset"), L.S("给这个预设起个名字（会存进 预设文件夹）：", "Name this preset (saved into the 预设文件夹):"), L.S("我的配置", "My config"));
            if (name == null) return;
            name = name.Trim();
            if (name.Length == 0) return;
            string path = OnSaveCurrentAs(name);
            if (path == null) { Dlg.Info(this, L.S("保存失败", "Save failed"), L.S("写不进 预设文件夹，可能没有写权限。", "Cannot write into the 预设文件夹 (permission denied?).")); return; }
            ReloadList();
            for (int i = 0; i < packs.Count; i++)
                if (packs[i].FilePath == path) { selected = i; break; }
            UpdateButtons();
            Invalidate();
            Dlg.Info(this, L.S("已保存", "Saved"), L.S("预设已写入：\n", "Preset written to:\n") + path + L.S("\n\n可以直接套用，也可以手动改这个文件。", "\n\nYou can apply it right away or edit the file by hand."));
        }

        void DeleteSelected()
        {
            PresetPack p = Selected;
            if (p == null || p.BuiltIn || OnDelete == null) return;
            if (!Dlg.Show(this, L.S("删除预设", "Delete preset"), L.S("删除自建预设「", "Delete custom preset \"") + p.DisplayName + L.S("」？\n文件：", "\"?\nFile: ") + p.FilePath, L.S("删除", "Delete"))) return;
            OnDelete(p);
            selected = Math.Max(0, Math.Min(selected, packs.Count - 2));
            ReloadList();
            UpdateButtons();
            Invalidate();
        }

        void ReloadList()
        {
            if (OnReload == null) return;
            List<PresetPack> fresh = Presets.Load();
            OnReload(fresh);
            packs = fresh;
            if (selected >= packs.Count) selected = packs.Count - 1;
            Relayout();
            Invalidate();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); }
            else if (e.KeyCode == Keys.Enter && selected >= 0) Finish();
            else if (e.KeyCode == Keys.Down) { selected = Math.Min(packs.Count - 1, selected + 1); UpdateButtons(); Invalidate(); }
            else if (e.KeyCode == Keys.Up) { selected = Math.Max(0, selected - 1); UpdateButtons(); Invalidate(); }
        }

        public void SelectIndex(int i)
        {
            if (i >= 0 && i < packs.Count) { selected = i; UpdateButtons(); Invalidate(); }
        }
    }

    /// <summary>一行文本输入的小对话框。</summary>
    internal sealed class InputDlg : Form
    {
        TextBox box;
        string result;
        string labelText;

        InputDlg(string title, string label, string def)
        {
            Text = title;
            labelText = label ?? "";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Bg1;
            ShowInTaskbar = false;
            ClientSize = new Size(Theme.Px(520), Theme.Px(196));
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw, true);
            KeyPreview = true;

            box = new TextBox();
            box.BorderStyle = BorderStyle.FixedSingle;
            box.BackColor = Theme.Bg2;
            box.ForeColor = Theme.Fg;
            box.Font = Theme.Body;
            box.Text = def ?? "";
            box.Bounds = new Rectangle(Theme.Px(24), Theme.Px(92), ClientSize.Width - Theme.Px(48), Theme.Px(26));
            box.KeyDown += delegate (object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) { result = box.Text; DialogResult = DialogResult.OK; Close(); }
                else if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); }
            };
            Controls.Add(box);

            Btn ok = new Btn();
            ok.Text = L.S("确定", "OK");
            ok.Kind = BtnKind.Primary;
            ok.Tint = Theme.Accent;
            ok.Surface = Theme.Bg1;
            ok.BackColor = Theme.Bg1;
            ok.Bounds = new Rectangle(ClientSize.Width - Theme.Px(24) - Theme.Px(96), ClientSize.Height - Theme.Px(56), Theme.Px(96), Theme.Px(34));
            ok.Click += delegate { result = box.Text; DialogResult = DialogResult.OK; Close(); };
            Controls.Add(ok);

            Btn cancel = new Btn();
            cancel.Text = L.S("取消", "Cancel");
            cancel.Kind = BtnKind.Ghost;
            cancel.Surface = Theme.Bg1;
            cancel.BackColor = Theme.Bg1;
            cancel.Bounds = new Rectangle(ok.Left - Theme.Px(8) - Theme.Px(88), ok.Top, Theme.Px(88), Theme.Px(34));
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(cancel);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            box.Focus();
            box.SelectAll();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Theme.StrokeRound(g, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Theme.Px(10), Theme.Line2, 1f);
            Theme.Text(g, Text, Theme.H3, Theme.Fg, new RectangleF(Theme.Px(24), Theme.Px(18), ClientSize.Width - Theme.Px(48), Theme.Px(26)), ContentAlignment.MiddleLeft);
            Theme.TextBlock(g, labelText, Theme.Small, Theme.Dim, new RectangleF(Theme.Px(24), Theme.Px(50), ClientSize.Width - Theme.Px(48), Theme.Px(36)));
        }

        public static string Show(IWin32Window owner, string title, string label, string def)
        {
            using (InputDlg d = new InputDlg(title, label, def))
                return d.ShowDialog(owner) == DialogResult.OK ? d.result : null;
        }
    }
}
