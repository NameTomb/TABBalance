using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace TabBalanceUI
{
    internal static class AppInfo
    {
        public const string Author = "TABBalance contributors";
        public const string Repo = "github.com/NameTomb/TABBalance";

        public static string Version
        {
            get
            {
                try
                {
                    Version v = typeof(AppInfo).Assembly.GetName().Version;
                    return v.Major + "." + v.Minor + "." + v.Build;
                }
                catch { return "1.1.2"; }
            }
        }

        public static string Name
        {
            get { return L.S("TABBalance 数值管理器 v", "TABBalance Editor v") + Version; }
        }
    }

    /// <summary>把滚轮事件按“鼠标位置”路由到属性区，避免焦点不在列表上时滚轮失效。</summary>
    internal sealed class WheelRouter : IMessageFilter
    {
        public Func<Point, int, bool> Route;

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != 0x020A || Route == null) return false;   // WM_MOUSEWHEEL
            long lp = m.LParam.ToInt64();
            int x = (short)(lp & 0xFFFF);
            int y = (short)((lp >> 16) & 0xFFFF);
            long wp = m.WParam.ToInt64();
            int delta = (short)((wp >> 16) & 0xFFFF);
            return Route(new Point(x, y), delta);
        }
    }

    internal sealed class MainForm : Form
    {
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        Settings settings;
        CfgDoc doc;
        string gameDir;
        string sourceLabel = "";
        bool builtinDefault;
        double[] savedValues;          // 磁盘上那份配置的数值快照（按 Props 顺序）
        bool dirty;

        Panel header, footer, sidebar, main;
        Panel toolbar;
        Sheet sheet;
        NavList nav;
        SearchBox search;
        Btn btnSettings, btnMin, btnClose, btnOnlyChanged, btnResetAll, btnExport, btnImport, btnReload, btnApply;
        SaveBanner banner;
        bool bannerShown;
        public static bool ForceNoGameDir;
        readonly List<PresetPack> presets = new List<PresetPack>();
        Btn btnPresets;
        readonly ToolTip tips = new ToolTip();
        WheelRouter wheelRouter;
        string statusMsg = "";
        DateTime statusAt = DateTime.MinValue;

        public MainForm()
        {
            Text = L.S("TABBalance 数值管理器", "TABBalance Editor");
            FormBorderStyle = FormBorderStyle.None;
            BackColor = Theme.Bg0;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(Theme.Px(1000), Theme.Px(660));
            KeyPreview = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application2.ExePath); } catch { }
            AllowDrop = true;
            DragEnter += OnDragEnterFile;
            DragDrop += OnDragDropFile;

            BuildUi();
            LoadAll();
            ApplySettingsSize();
            LayoutUi();

            wheelRouter = new WheelRouter();
            wheelRouter.Route = delegate (Point screen, int delta)
            {
                if (sheet == null || !sheet.IsHandleCreated) return false;
                Point p = sheet.PointToClient(screen);
                if (!sheet.ClientRectangle.Contains(p)) return false;
                if (sheet.HandleWheelAt(p, delta)) return true;
                sheet.ScrollByWheel(delta);
                return true;
            };
            Application.AddMessageFilter(wheelRouter);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
                return cp;
            }
        }

        // ------------------------------------------------------------ 界面构建

        void BuildUi()
        {
            header = MakePanel(Theme.Bg1);
            footer = MakePanel(Theme.Bg1);
            sidebar = MakePanel(Theme.Bg1);
            main = MakePanel(Theme.Bg0);
            toolbar = MakePanel(Theme.Bg0);

            header.Paint += PaintHeader;
            footer.Paint += PaintFooter;
            toolbar.Paint += PaintToolbar;
            header.MouseDown += DragWindow;
            header.Cursor = Cursors.Default;

            Controls.Add(header);
            Controls.Add(footer);
            Controls.Add(sidebar);
            Controls.Add(main);
            main.Controls.Add(toolbar);

            search = new SearchBox();
            search.Placeholder = L.S("搜索单位 / 属性", "Search unit / stat");
            search.Changed += delegate { ApplyFilter(); };
            sidebar.Controls.Add(search);

            nav = new NavList();
            nav.SelectedChanged += delegate { ApplyFilter(); };
            sidebar.Controls.Add(nav);

            sheet = new Sheet();
            sheet.ChangedStat += delegate { UpdateStats(); };
            sheet.HoverChanged += delegate { footer.Invalidate(); };
            main.Controls.Add(sheet);

            btnSettings = MakeBtn(L.S("设置", "Settings"), BtnKind.Ghost);
            btnSettings.Click += delegate { OpenSettings(); };
            btnMin = MakeBtn("—", BtnKind.Icon);
            btnMin.Click += delegate { WindowState = FormWindowState.Minimized; };
            btnClose = MakeBtn("✕", BtnKind.Icon);
            btnClose.Click += delegate { TryClose(); };
            header.Controls.Add(btnSettings);
            header.Controls.Add(btnMin);
            header.Controls.Add(btnClose);

            btnOnlyChanged = MakeBtn(L.S("只看已改", "Changed only"), BtnKind.Ghost);
            btnOnlyChanged.Surface = Theme.Bg0;
            btnOnlyChanged.BackColor = Theme.Bg0;
            btnOnlyChanged.Small = true;
            btnOnlyChanged.Click += delegate
            {
                btnOnlyChanged.Selected = !btnOnlyChanged.Selected;
                btnOnlyChanged.Invalidate();
                ApplyFilter();
            };
            btnResetAll = MakeBtn(L.S("还原全部", "Reset all"), BtnKind.Ghost);
            btnResetAll.Surface = Theme.Bg0;
            btnResetAll.BackColor = Theme.Bg0;
            btnResetAll.Small = true;
            btnResetAll.Click += delegate { ResetAll(); };
            toolbar.Controls.Add(btnOnlyChanged);
            toolbar.Controls.Add(btnResetAll);

            btnPresets = MakeBtn(L.S("预设…", "Presets…"), BtnKind.Ghost);
            btnPresets.Click += delegate { OpenPresets(); };

            btnImport = MakeBtn(L.S("导入配置…", "Import…"), BtnKind.Ghost);
            btnImport.Small = true;
            btnImport.Surface = Theme.Bg0;
            btnImport.BackColor = Theme.Bg0;
            btnImport.Click += delegate { Import(); };
            btnExport = MakeBtn(L.S("导出配置…", "Export…"), BtnKind.Ghost);
            btnExport.Small = true;
            btnExport.Surface = Theme.Bg0;
            btnExport.BackColor = Theme.Bg0;
            btnExport.Click += delegate { Export(); };
            toolbar.Controls.Add(btnImport);
            toolbar.Controls.Add(btnExport);
            btnReload = MakeBtn(L.S("重新载入", "Reload"), BtnKind.Ghost);
            btnReload.Click += delegate { ReloadFile(); };
            btnApply = MakeBtn(L.S("写入游戏", "Save to game"), BtnKind.Primary);
            btnApply.Tint = Theme.Accent;
            btnApply.Click += delegate { Apply(); };

            banner = new SaveBanner();
            banner.Save += delegate { Apply(); };
            Controls.Add(banner);
            Controls.Add(btnReload);
            Controls.Add(btnApply);
            Controls.Add(btnPresets);



        }

        Panel MakePanel(Color c)
        {
            Panel p = new DoublePanel();
            p.BackColor = c;
            return p;
        }

        Btn MakeBtn(string text, BtnKind kind)
        {
            Btn b = new Btn();
            b.Text = text;
            b.Kind = kind;
            b.Font = Theme.Body;
            b.Surface = Theme.Bg1;
            b.BackColor = Theme.Bg1;
            return b;
        }

        sealed class DoublePanel : Panel
        {
            public DoublePanel() { DoubleBuffered = true; ResizeRedraw = true; }
        }

        // ------------------------------------------------------------ 布局

        void ApplySettingsSize()
        {
            int w = Theme.Px(settings.Width > 200 ? settings.Width : 1180);
            int h = Theme.Px(settings.Height > 200 ? settings.Height : 800);
            if (w < MinimumSize.Width) w = MinimumSize.Width;
            if (h < MinimumSize.Height) h = MinimumSize.Height;
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            if (w > wa.Width) w = wa.Width;
            if (h > wa.Height) h = wa.Height;
            Bounds = new Rectangle(wa.X + (wa.Width - w) / 2, wa.Y + (wa.Height - h) / 2, w, h);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutUi();
        }

        void LayoutUi()
        {
            if (header == null) return;
            int w = ClientSize.Width, h = ClientSize.Height;
            int hh = Theme.Px(64), fh = Theme.Px(58), sw = Theme.Px(252);

            int bh = bannerShown ? Theme.Px(46) : 0;
            header.SetBounds(0, 0, w, hh);
            footer.SetBounds(0, h - fh, w, fh);
            sidebar.SetBounds(0, hh, sw, h - hh - fh - bh);
            main.SetBounds(sw + 1, hh, w - sw - 1, h - hh - fh - bh);
            banner.SetBounds(0, h - fh - bh, w, bh);
            toolbar.SetBounds(0, 0, main.Width, Theme.Px(56));
            sheet.SetBounds(0, Theme.Px(56), main.Width, main.Height - Theme.Px(56));

            int ibw = Theme.Px(34), ibh = Theme.Px(30);
            btnClose.SetBounds(w - Theme.Px(18) - ibw, Theme.Px(17), ibw, ibh);
            btnMin.SetBounds(w - Theme.Px(56) - ibw, Theme.Px(17), ibw, ibh);
            btnSettings.SetBounds(w - Theme.Px(74) - ibw - Theme.Px(64), Theme.Px(17), Theme.Px(64), ibh);

            search.SetBounds(Theme.Px(16), Theme.Px(16), sw - Theme.Px(32), Theme.Px(34));
            nav.SetBounds(Theme.Px(6), Theme.Px(58), sw - Theme.Px(12), sidebar.Height - Theme.Px(58) - Theme.Px(14));

            int rw = Theme.Px(108), rh = Theme.Px(34);
            btnApply.SetBounds(w - Theme.Px(20) - rw - Theme.Px(8), h - fh + (fh - rh) / 2, rw, rh);
            btnReload.SetBounds(btnApply.Left - Theme.Px(8) - rw, btnApply.Top, rw, rh);
            btnPresets.Small = true;
            btnPresets.SetBounds(btnReload.Left - Theme.Px(6) - Theme.Px(84), btnApply.Top + Theme.Px(2), Theme.Px(84), Theme.Px(30));

            // 工具栏右侧：导入 / 导出 / 还原全部 / 只看已改
            int th = Theme.Px(30), ty = Theme.Px(13);
            int wOnly = BtnWidth(btnOnlyChanged, 46);
            int wReset = BtnWidth(btnResetAll, 46);
            int wExport = BtnWidth(btnExport, 52);
            int wImport = BtnWidth(btnImport, 52);
            btnOnlyChanged.SetBounds(main.Width - Theme.Px(20) - wOnly, ty, wOnly, th);
            btnResetAll.SetBounds(btnOnlyChanged.Left - Theme.Px(6) - wReset, ty, wReset, th);
            btnExport.SetBounds(btnResetAll.Left - Theme.Px(10) - wExport, ty, wExport, th);
            btnImport.SetBounds(btnExport.Left - Theme.Px(6) - wImport, ty, wImport, th);



            if (sheet != null) sheet.Rebuild();
        }

        /// <summary>按文本实际宽度算按钮宽（中英文长度差很多，不能写死）</summary>
        int BtnWidth(Control c, int padding)
        {
            int w = TextRenderer.MeasureText(c.Text, c.Font).Width + Theme.Px(padding);
            return Math.Max(Theme.Px(64), Math.Min(Theme.Px(220), w));
        }

        // ------------------------------------------------------------ 绘制

        void PaintHeader(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen p = new Pen(Theme.Line, 1f)) g.DrawLine(p, 0, header.Height - 1, header.Width, header.Height - 1);

            RectangleF logo = new RectangleF(Theme.Px(18), Theme.Px(15), Theme.Px(34), Theme.Px(34));
            using (LinearGradientBrush b = new LinearGradientBrush(logo, Theme.Accent, Theme.Accent2, 45f))
                g.FillEllipse(b, logo);
            Theme.Text(g, "TB", Theme.SmallB, Color.White, logo, ContentAlignment.MiddleCenter);

            Theme.Text(g, "TABBalance", Theme.H2, Theme.Fg, new RectangleF(Theme.Px(64), Theme.Px(10), Theme.Px(280), Theme.Px(26)), ContentAlignment.MiddleLeft);
            string sub = doc == null ? L.S("正在载入…", "Loading…")
                : L.S("数值管理器 · " + doc.Props.Count + " 项可调 · v", "Game editor · " + doc.Props.Count + " values · v") + AppInfo.Version;
            Theme.Text(g, sub, Theme.Tiny, Theme.Dim2, new RectangleF(Theme.Px(64), Theme.Px(33), Theme.Px(360), Theme.Px(20)), ContentAlignment.MiddleLeft);

            // 顶部状态药丸
            string txt;
            Color dot;
            if (Portable.IsGameFolder) { txt = L.S("便携模式 · ", "Portable · ") + (Mod.Installed(gameDir) ? L.S("已装 ", "installed ") + (Mod.GameVersion(gameDir) ?? "") : L.S("未装模组", "mod not installed")); dot = Mod.Installed(gameDir) ? Theme.Green : Theme.Gold; }
            else if (!GameFinder.IsGameDir(gameDir)) { txt = L.S("未找到游戏目录", "Game folder not found"); dot = Theme.Red; }
            else if (Mod.Installed(gameDir)) { txt = L.S("已安装 ", "Installed ") + (Mod.GameVersion(gameDir) ?? ""); dot = Theme.Green; }
            else { txt = L.S("未安装到游戏", "Not installed"); dot = Theme.Gold; }
            Font f = Theme.Small;
            int tw = TextRenderer.MeasureText(txt, f).Width;
            float px = btnSettings.Left - Theme.Px(12) - (tw + Theme.Px(34));
            RectangleF pill = new RectangleF(px, Theme.Px(17), tw + Theme.Px(34), Theme.Px(30));
            Theme.FillRound(g, pill, Theme.Px(15), Theme.Bg2);
            Theme.StrokeRound(g, pill, Theme.Px(15), Theme.Line, 1f);
            Theme.Dot(g, pill.X + Theme.Px(15), pill.Y + pill.Height / 2, Theme.Px(3.5f), dot);
            Theme.Text(g, txt, f, Theme.Dim, new RectangleF(pill.X + Theme.Px(25), pill.Y, tw + Theme.Px(6), pill.Height), ContentAlignment.MiddleLeft);
        }

        void PaintFooter(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (Pen p = new Pen(Theme.Line, 1f)) g.DrawLine(p, 0, 0, footer.Width, 0);

            int changed = doc == null ? 0 : doc.ChangedCount;
            int total = doc == null ? 0 : doc.Props.Count;
            int leftW = Math.Max(Theme.Px(240), btnPresets.Left - Theme.Px(40));

            // 第一行只放统计（是否未写入由上面的金色横条说明，避免两处数字打架）
            if (statusMsg.Length > 0 && (DateTime.Now - statusAt).TotalSeconds < 6)
            {
                Theme.Text(g, statusMsg, Theme.Body, Theme.Green, new RectangleF(Theme.Px(20), Theme.Px(8), leftW, Theme.Px(22)), ContentAlignment.MiddleLeft);
            }
            else
            {
                string line1 = L.S("与原版不同 ", "Different from vanilla: ") + changed + L.S(" 项 / 共 ", " / ") + total + L.S(" 项", " rules") + (dirty ? "" : L.S("（与文件一致）", " (matches file)"));
                Color c = changed > 0 ? Theme.Gold : Theme.Dim;
                Theme.Text(g, line1, Theme.Body, c, new RectangleF(Theme.Px(20), Theme.Px(8), leftW, Theme.Px(22)), ContentAlignment.MiddleLeft);
            }

            // 第一行右侧：鼠标停在某个数值行时，说明怎么改
            PropItem hp = sheet == null ? null : sheet.HoverProp;
            if (hp != null)
            {
                string hint = hp.Label + "  ·  " + hp.StepText + L.S("  ·  拖滑块 / 滑轨上滚轮 / Ctrl+滚轮（Shift ×10）· 单击数字输入",
                    "  ·  drag / wheel on the track / Ctrl+wheel (Shift ×10) · click the number to type");
                Theme.TextEllipsis(g, hint, Theme.Tiny, Theme.Dim2,
                    new RectangleF(Theme.Px(26) + Theme.Px(300), Theme.Px(8), leftW - Theme.Px(320), Theme.Px(22)), ContentAlignment.MiddleRight);
            }

            // 第二行：配置来源（读的是内置默认时用金色警告，并给出下一步）
            Color srcColor = builtinDefault ? Theme.Gold : Theme.Dim2;
            Theme.TextEllipsis(g, sourceLabel, Theme.Tiny, srcColor,
                new RectangleF(Theme.Px(20), Theme.Px(30), leftW, Theme.Px(18)), ContentAlignment.MiddleLeft);
        }

        void PaintToolbar(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            string title = CurrentScopeTitle();
            Theme.Text(g, title, Theme.H3, Theme.Fg, new RectangleF(Theme.Px(20), 0, Theme.Px(320), toolbar.Height), ContentAlignment.MiddleLeft);
            int tw = TextRenderer.MeasureText(title, Theme.H3).Width;
            int shown = 0;
            if (sheet != null && sheet.HasLayout) shown = sheet.VisibleCount;
            Theme.Text(g, shown + L.S(" 项", " rules"), Theme.Small, Theme.Dim2,
                new RectangleF(Theme.Px(20) + tw + Theme.Px(10), 0, Theme.Px(120), toolbar.Height), ContentAlignment.MiddleLeft);
            using (Pen p = new Pen(Theme.Line, 1f)) g.DrawLine(p, 0, toolbar.Height - 1, toolbar.Width, toolbar.Height - 1);
        }

        string CurrentScopeTitle()
        {
            if (doc == null) return "";
            if (nav == null || nav.Selected == "all") return L.S("全部", "All");
            string k = nav.Selected;
            string[] parts = k.Split(':');
            if (parts[0] == "sec")
            {
                int i = int.Parse(parts[1]);
                if (i < doc.Sections.Count) return doc.Sections[i].DisplayTitle;
            }
            if (parts[0] == "sub")
            {
                int i = int.Parse(parts[1]), b = int.Parse(parts[2]);
                if (i < doc.Sections.Count && b < doc.Sections[i].Blocks.Count)
                {
                    SubBlock sb = doc.Sections[i].Blocks[b];
                    return sb.DisplayTitle ?? doc.Sections[i].DisplayTitle;
                }
            }
            return L.S("全部", "All");
        }

        // ------------------------------------------------------------ 数据

        void LoadAll()
        {
            settings = Settings.Load();
            // 便携模式：exe 就在游戏根目录旁边
            if (ForceNoGameDir) gameDir = null;
            else if (Portable.IsGameFolder) gameDir = AppPaths.ExeDir;
            else gameDir = GameFinder.Find(settings.GameDir);
            if (gameDir != null && gameDir != settings.GameDir)
            {
                settings.GameDir = gameDir;
                settings.Save();
            }

            // 配置来源：游戏目录的 cfg 优先（模组就装在那里）；
            // exe 恰好也在游戏目录时两者是同一份；都没有才退回本地工作副本 / 内置默认
            Portable.GameRoot = gameDir;
            if (presets.Count == 0)
            {
                List<PresetPack> loaded = Presets.Load();
                presets.AddRange(loaded);
            }

            string cfgPath = null;
            if (gameDir != null)
            {
                string p = Path.Combine(gameDir, Mod.CfgName);
                if (File.Exists(p)) cfgPath = p;
            }
            if (cfgPath == null)
            {
                string p = Path.Combine(AppPaths.ExeDir, Mod.CfgName);
                if (File.Exists(p) && !string.Equals(AppPaths.ExeDir, gameDir, StringComparison.OrdinalIgnoreCase)) cfgPath = p;
            }
            builtinDefault = false;
            if (cfgPath != null && File.Exists(cfgPath))
            {
                doc = CfgDoc.Load(cfgPath);
                sourceLabel = L.S("配置来源：", "Config: ") + cfgPath;
            }
            else if (File.Exists(AppPaths.WorkCfg))
            {
                doc = CfgDoc.Load(AppPaths.WorkCfg);
                sourceLabel = L.S("配置来源：", "Config: ") + AppPaths.WorkCfg + L.S("（本地工作副本，未找到游戏目录的 cfg）", " (local copy — game cfg not found)");
            }
            else
            {
                string txt = Mod.EmbeddedCfg();
                doc = CfgDoc.Parse(txt, null);
                builtinDefault = true;
                sourceLabel = L.S("配置来源：内置默认 —— 没找到游戏目录里的 TABBalance.cfg，请点右上【设置】指定游戏目录后再保存",
                    "Config: built-in default — no TABBalance.cfg found; open Settings (top right) and pick the game folder before saving");
            }
            SnapshotSaved();
            BuildNav();
            sheet.Reload(doc);
            UpdateStats();
        }

        void BuildNav()
        {
            nav.Items.Clear();
            NavItem all = new NavItem();
            all.Key = "all";
            all.Title = L.S("全部", "All");
            all.Count = doc.Props.Count;
            all.Changed = doc.ChangedCount;
            nav.Items.Add(all);

            for (int i = 0; i < doc.Sections.Count; i++)
            {
                Section s = doc.Sections[i];
                NavItem si = new NavItem();
                si.Key = "sec:" + i;
                si.Title = s.DisplayTitle;
                si.Count = s.Count;
                si.Changed = s.ChangedCount;
                si.IsSection = true;
                nav.Items.Add(si);
                for (int b = 0; b < s.Blocks.Count; b++)
                {
                    SubBlock sb = s.Blocks[b];
                    if (sb.Title == null) continue;
                    int cnt = 0, ch = 0;
                    for (int c = 0; c < sb.Cards.Count; c++)
                    {
                        cnt += sb.Cards[c].Count;
                        ch += sb.Cards[c].ChangedCount;
                    }
                    NavItem bi = new NavItem();
                    bi.Key = "sub:" + i + ":" + b;
                    bi.Title = sb.DisplayTitle;
                    bi.Count = cnt;
                    bi.Changed = ch;
                    bi.Level = 1;
                    nav.Items.Add(bi);
                }
            }
            nav.Selected = "all";
        }

        void ApplyFilter()
        {
            if (doc == null) return;
            sheet.Filter = search.Query.Trim();
            sheet.OnlyChanged = btnOnlyChanged.Selected;
            string k = nav.Selected ?? "all";
            sheet.ScopeSection = -1;
            sheet.ScopeBlock = -1;
            if (k.StartsWith("sec:")) sheet.ScopeSection = int.Parse(k.Substring(4));
            else if (k.StartsWith("sub:"))
            {
                string[] p = k.Split(':');
                sheet.ScopeSection = int.Parse(p[1]);
                sheet.ScopeBlock = int.Parse(p[2]);
            }
            sheet.Rebuild();
            UpdateStats();
        }

        /// <summary>把当前数值记成“磁盘上的样子”</summary>
        void SnapshotSaved()
        {
            if (doc == null) { savedValues = null; return; }
            savedValues = new double[doc.Props.Count];
            for (int i = 0; i < doc.Props.Count; i++) savedValues[i] = doc.Props[i].Value;
        }

        /// <summary>当前配置与磁盘配置有多少处不同</summary>
        int DiffCount()
        {
            if (doc == null || savedValues == null || savedValues.Length != doc.Props.Count) return doc == null ? 0 : 0;
            int n = 0;
            for (int i = 0; i < doc.Props.Count; i++)
                if (Math.Abs(doc.Props[i].Value - savedValues[i]) > 1e-9) n++;
            return n;
        }

        void UpdateStats()
        {
            if (doc == null) return;
            nav.Items[0].Count = doc.Props.Count;
            nav.Items[0].Changed = doc.ChangedCount;
            for (int i = 1; i < nav.Items.Count; i++)
            {
                string k = nav.Items[i].Key;
                string[] p = k.Split(':');
                if (p[0] == "sec")
                {
                    Section s = doc.Sections[int.Parse(p[1])];
                    nav.Items[i].Count = s.Count;
                    nav.Items[i].Changed = s.ChangedCount;
                }
                else if (p[0] == "sub")
                {
                    Section s = doc.Sections[int.Parse(p[1])];
                    SubBlock sb = s.Blocks[int.Parse(p[2])];
                    int cnt = 0, ch = 0;
                    for (int c = 0; c < sb.Cards.Count; c++)
                    {
                        cnt += sb.Cards[c].Count;
                        ch += sb.Cards[c].ChangedCount;
                    }
                    nav.Items[i].Count = cnt;
                    nav.Items[i].Changed = ch;
                }
            }
            nav.Invalidate();
            toolbar.Invalidate();
            footer.Invalidate();
            header.Invalidate();
            int diff = DiffCount();
            dirty = diff > 0;
            SyncBanner();
            string want = dirty ? L.S("写入游戏 ●", "Save to game ●") : L.S("写入游戏", "Save to game");
            if (btnApply.Text != want)
            {
                btnApply.Text = want;
                btnApply.Tint = dirty ? Theme.Gold : Theme.Accent;
                btnApply.Invalidate();
            }
        }

        // ------------------------------------------------------------ 动作

        void OpenPresets()
        {
            if (presets.Count == 0)
            {
                Dlg.Info(this, L.S("没有预设", "No presets"), L.S("这个版本里没有内置预设文件。\n（预设取自修改器官方包里的预设文件夹，构建时嵌入）",
                    "This build has no embedded preset files.\n(Presets come from the official preset folder and are embedded at build time.)"));
                return;
            }
            using (PresetForm f = new PresetForm(presets))
            {
                f.OnSaveCurrentAs = delegate (string name)
                {
                    sheet.CommitEditor();
                    try { return Presets.SaveAs(name, BuildExportText()); }
                    catch { return null; }
                };
                f.OnDelete = delegate (PresetPack p)
                {
                    try { if (p.FilePath != null && File.Exists(p.FilePath)) { File.Delete(p.FilePath); return true; } }
                    catch { }
                    return false;
                };
                f.OnReload = delegate (List<PresetPack> fresh)
                {
                    presets.Clear();
                    presets.AddRange(fresh);
                };
                if (f.ShowDialog(this) != DialogResult.OK || f.Selected == null) return;
                ApplyPack(f.Selected);
            }
        }

        void ApplyPack(PresetPack pack)
        {
            sheet.CommitEditor();
            pack.ApplyTo(doc);
            sheet.Rebuild();
            UpdateStats();
            ShowStatus(L.S("已套用官方预设「", "Applied preset \"") + pack.Name + L.S("」（记得写入游戏）", "\" (remember to save)"));
        }

        public void TestApplyPreset(int index)
        {
            if (index >= 0 && index < presets.Count) ApplyPack(presets[index]);
        }

        /// <summary>测试用：把所有数值设成原版（不弹确认）</summary>
        public void TestResetToVanilla()
        {
            doc.ResetAll();
            sheet.Rebuild();
            UpdateStats();
        }

        public bool TestDirty { get { return dirty; } }

        public PresetForm MakePresetForm()
        {
            return new PresetForm(presets);
        }

        void ResetAll()
        {
            if (!Dlg.Show(this, L.S("还原全部", "Reset all"),
                L.S("把所有数值恢复成原版值？\n（文件里未涉及的行不受影响）",
                    "Set every value back to vanilla?\n(Lines not in the file are untouched)"),
                L.S("还原", "Reset"))) return;
            doc.ResetAll();
            dirty = true;
            sheet.Invalidate();
            UpdateStats();
            ShowStatus(L.S("已恢复原版数值", "All values set to vanilla"));
        }

        public static string ExportHeader(DateTime when)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# " + new string('═', 62));
            sb.AppendLine(L.S("#  TABBalance 配置导出", "#  TABBalance config export"));
            sb.AppendLine(L.S("#  导出于：", "#  exported: ") + when.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine(L.S("#  程序：", "#  by: ") + AppInfo.Name);
            sb.AppendLine(L.S("#  规则：", "#  rules: ") + "{{RULES}}");
            sb.AppendLine("# " + new string('═', 62));
            return sb.ToString();
        }

        string BuildExportText()
        {
            string head = ExportHeader(DateTime.Now).Replace("{{RULES}}", doc.Props.Count + L.S(" 条", " rules"));
            return head + doc.Render();
        }

        /// <summary>写出一份导出文件（供自检使用）。</summary>
        public string TestExport(string path)
        {
            File.WriteAllText(path, BuildExportText(), new UTF8Encoding(true));
            return path;
        }

        void Export()
        {
            sheet.CommitEditor();
            SaveFileDialog d = new SaveFileDialog();
            d.Title = L.S("导出配置", "Export config");
            d.Filter = L.S("TABBalance 配置 (*.cfg)|*.cfg|所有文件 (*.*)|*.*", "TABBalance config (*.cfg)|*.cfg|All files (*.*)|*.*");
            d.FileName = "TABBalance-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".cfg";
            try
            {
                string desk = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                if (Directory.Exists(desk)) d.InitialDirectory = desk;
            }
            catch { }
            if (d.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                string text = BuildExportText();
                File.WriteAllText(d.FileName, text, new UTF8Encoding(true));
                ShowStatus(L.S("已导出 ", "Exported ") + Path.GetFileName(d.FileName));
                Dlg.Info(this, L.S("导出完成", "Export done"),
                    L.S("文件：", "File: ") + d.FileName + "\n"
                    + L.S("规则：", "Rules: ") + doc.Props.Count + L.S(" 条（其中已改 ", " (") + doc.ChangedCount + L.S(" 条）", " changed)") + "\n"
                    + L.S("大小：", "Size: ") + new FileInfo(d.FileName).Length + L.S(" 字节", " bytes") + "\n\n"
                    + L.S("这个文件可以直接当 TABBalance.cfg 用，也可以用【导入…】读回来。", "This file works as TABBalance.cfg directly, and can be read back with Import…"));
            }
            catch (Exception ex)
            {
                Dlg.Info(this, L.S("导出失败", "Export failed"), ex.Message);
            }
        }

        /// <summary>读一个 cfg 文件并给出差异摘要（自检与截图用）。</summary>
        public string DescribeImport(string path)
        {
            PresetPack pack = PresetPack.FromFile(path);
            pack.Compare(doc);
            StringBuilder sb = new StringBuilder();
            sb.Append(L.S("规则 ", "Rules ") + pack.RuleCount + L.S(" 条", " rules"));
            if (pack.DeclaredRules >= 0) sb.Append(L.S("（文件声明 ", " (header claims ") + pack.DeclaredRules + L.S(" 条）", ")"));
            sb.Append(L.S(" | 匹配 ", " | matched ") + pack.Matched + "/" + doc.Props.Count);
            sb.Append(L.S(" | 文件多出 ", " | extra in file ") + pack.ExtraKeys.Count);
            sb.Append(L.S(" | 当前缺少 ", " | missing here ") + pack.MissingKeys.Count);
            return sb.ToString();
        }

        void Import()
        {
            sheet.CommitEditor();
            OpenFileDialog d = new OpenFileDialog();
            d.Title = L.S("导入配置", "Import config");
            d.Filter = L.S("TABBalance 配置 (*.cfg)|*.cfg|所有文件 (*.*)|*.*", "TABBalance config (*.cfg)|*.cfg|All files (*.*)|*.*");
            try
            {
                string desk = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                if (Directory.Exists(desk)) d.InitialDirectory = desk;
            }
            catch { }
            if (d.ShowDialog(this) != DialogResult.OK) return;
            ImportFile(d.FileName);
        }

        /// <summary>直接导入某个文件（拖放 / 命令行 / 菜单共用）。</summary>
        public void ImportFile(string fileName)
        {
            sheet.CommitEditor();
            PresetPack pack;
            try { pack = PresetPack.FromFile(fileName); }
            catch (Exception ex) { Dlg.Info(this, L.S("读取失败", "Read failed"), ex.Message); return; }

            if (pack.RuleCount == 0)
            {
                Dlg.Info(this, L.S("无法导入", "Cannot import"), L.S("这个文件里没有找到任何 Id.属性 = 值 形式的规则。", "No \"Id.Property = value\" lines found in this file."));
                return;
            }
            pack.Compare(doc);
            string summary = BuildImportSummary(pack, fileName);

            if (!Dlg.Show(this, L.S("导入配置", "Import config"), summary, L.S("套用", "Apply"))) return;

            pack.ApplyTo(doc);
            sheet.Rebuild();
            UpdateStats();
            ShowStatus(L.S("已导入 ", "Imported ") + Path.GetFileName(fileName) + L.S("（", " (") + pack.Matched + L.S(" 条匹配，记得写入游戏）", " matched, remember to save)"));
        }

        public string BuildImportSummary(PresetPack pack, string fileName)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(L.S("文件：", "File: ") + Path.GetFileName(fileName) + "\n");
            if (pack.ExportedAt.Length > 0) sb.Append(L.S("导出于：", "Exported: ") + pack.ExportedAt + "\n");
            else sb.Append(L.S("导出于：未标注（游戏里的 cfg 或官方预设）\n", "Exported: not stamped (a game cfg or an official preset)\n"));
            if (pack.ExportedBy.Length > 0) sb.Append(L.S("程序：", "By: ") + pack.ExportedBy + "\n");
            sb.Append(L.S("文件规则：", "Rules in file: ") + pack.RuleCount);
            if (pack.DeclaredRules >= 0 && pack.DeclaredRules != pack.RuleCount)
                sb.Append(L.S("（文件头声明 ", " (header claims ") + pack.DeclaredRules + L.S(" 条，实际 ", ", actual ") + pack.RuleCount + ")");
            sb.Append("\n\n");
            sb.Append(L.S("匹配当前配置：", "Matched in current config: ") + pack.Matched + " / " + doc.Props.Count + "\n");
            sb.Append(L.S("文件里多出：", "Extra in file: ") + pack.ExtraKeys.Count + (pack.ExtraKeys.Count > 0 ? L.S("（当前版本没有，忽略）", " (unknown here, ignored)") : "") + "\n");
            sb.Append(L.S("当前缺少：", "Missing here: ") + pack.MissingKeys.Count + (pack.MissingKeys.Count > 0 ? L.S("（文件里没有，会恢复原版值）", " (absent in file, resets to vanilla)") : "") + "\n");
            if (pack.ExtraKeys.Count > 0)
                sb.Append(L.S("  多出示例：", "  e.g. extra: ") + JoinKeys(pack.ExtraKeys, 3) + "\n");
            if (pack.MissingKeys.Count > 0)
                sb.Append(L.S("  缺少示例：", "  e.g. missing: ") + JoinKeys(pack.MissingKeys, 3) + "\n");
            sb.Append(L.S("\n套用后，当前所有改动会被这份文件覆盖。", "\nApplying replaces every current edit with this file."));
            return sb.ToString();
        }

        /// <summary>只生成导入确认框、不套用（截图与自检用）。</summary>
        public Dlg MakeImportPreview(string path)
        {
            PresetPack pack = PresetPack.FromFile(path);
            pack.Compare(doc);
            return Dlg.Make(L.S("导入配置", "Import config"), BuildImportSummary(pack, path), L.S("套用", "Apply"), true);
        }

        static string JoinKeys(List<string> keys, int max)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < keys.Count && i < max; i++)
            {
                if (i > 0) sb.Append("、");
                sb.Append(keys[i]);
            }
            if (keys.Count > max) sb.Append(" …");
            return sb.ToString();
        }

        void ReloadFile()
        {
            if (dirty && !Dlg.Show(this, L.S("重新载入", "Reload"), L.S("放弃当前未保存的改动，重新读取配置文件？", "Discard unsaved edits and reload from disk?"), L.S("重新载入", "Reload"))) return;
            LoadAll();
            ShowStatus(L.S("已重新载入配置", "Config reloaded"));
        }

        void Apply()
        {
            sheet.CommitEditor();
            if (!GameFinder.IsGameDir(gameDir))
            {
                // 找不到游戏目录时直接把设置页打开，别只丢一句话
                if (Dlg.Show(this, L.S("还没有游戏目录", "No game folder yet"),
                    L.S("现在改的是程序内置的默认配置，写不到游戏里去。\n\n点【打开设置】指定 They Are Billions 的安装目录（含 TheyAreBillions.exe 的那个文件夹），再回来保存。",
                    "You are editing the built-in default config, which cannot be written into the game.\n\nOpen Settings and pick the They Are Billions folder (the one containing TheyAreBillions.exe), then save again."),
                    L.S("打开设置", "Open settings")))
                    OpenSettings();
                return;
            }
            if (Mod.GameRunning())
            {
                Dlg.Info(this, L.S("游戏正在运行", "Game is running"), L.S("请先完全退出游戏，再写入配置。\n（模组在启动时读取配置）",
                    "Please quit the game completely before writing.\n(the mod reads the config at startup)"));
                return;
            }
            // 已经装好模组时只更新配置，不重写 dll 与启动项（避免每次动 exe.config）
            if (Mod.Installed(gameDir))
            {
                string cfgPath = Path.Combine(gameDir, Mod.CfgName);
                try
                {
                    Mod.Backup(cfgPath);
                    File.WriteAllText(cfgPath, doc.Render(), new UTF8Encoding(true));
                }
                catch (Exception ex)
                {
                    if (Perm.IsDenied(ex)) Dlg.Info(this, L.S("需要管理员权限", "Administrator rights required"), Perm.Hint);
                    else Dlg.Info(this, L.S("写入失败", "Write failed"), ex.Message);
                    return;
                }
                SnapshotSaved();
                UpdateStats();
                ShowStatus(L.S("已写入配置，重启游戏后生效", "Config written — restart the game"));
                Dlg.Info(this, L.S("写入成功", "Saved"),
                    L.S("配置已更新：", "Config updated: ") + cfgPath + "\n"
                    + L.S("规则：", "Rules: ") + doc.Props.Count + L.S(" 条（已改 ", " (") + doc.ChangedCount + L.S(" 条）", " changed)") + "\n\n"
                    + L.S("启动项与模组文件没有改动。下次启动游戏时生效。", "Launch entry and mod files untouched. Takes effect next launch."));
                return;
            }

            string detail;
            string ok;
            try { ok = Mod.Install(gameDir, doc.Render(), out detail); }
            catch (Exception ex)
            {
                if (Perm.IsDenied(ex)) Dlg.Info(this, L.S("需要管理员权限", "Administrator rights required"), Perm.Hint);
                else Dlg.Info(this, L.S("写入失败", "Write failed"), ex.Message);
                return;
            }
            if (ok == null)
            {
                Dlg.Info(this, L.S("写入失败", "Write failed"), detail);
                return;
            }
            SnapshotSaved();
            UpdateStats();
            ShowStatus(L.S("已写入游戏，重启游戏后生效", "Saved to game — restart the game"));
            Dlg.Info(this, L.S("写入成功", "Saved"), detail + L.S("\n\n配置位置：", "\n\nConfig location: ") + ok + L.S("\n下次启动游戏时生效。", "\nTakes effect next launch."));
        }

        void OpenSettings()
        {
            using (SettingsForm f = new SettingsForm(gameDir, doc))
            {
                f.ShowDialog(this);
                if (f.LangChanged)
                {
                    settings.Lang = f.Lang;
                    settings.Save();
                    L.Init(f.Lang == "auto" ? null : f.Lang);
                    Application.Restart();
                    return;
                }
                if (f.GameDirChanged)
                {
                    gameDir = f.GameDir;
                    settings.GameDir = gameDir;
                    settings.Save();
                    if (f.ReloadRequested) LoadAll();
                    UpdateStats();
                    header.Invalidate();
                }
            }
        }

        void SyncBanner()
        {
            bool want = dirty;
            bool stateChanged = (want != bannerShown);
            bannerShown = want;
            if (banner != null)
            {
                if (stateChanged) banner.Visible = want;
                // 数字每次都要更新，否则会停在“第一次出现改动时的条数”
                banner.Message = L.S(DiffCount() + " 处和游戏里的配置不一样 —— 点这里保存（或按 Ctrl+S）",
                                     DiffCount() + " changes not saved to the game yet — click here to save (or Ctrl+S)");
                banner.Invalidate();
            }
            if (stateChanged)
            {
                Text = want ? L.S("TABBalance 数值管理器 ● 未保存", "TABBalance Editor ● unsaved") : L.S("TABBalance 数值管理器", "TABBalance Editor");
                LayoutUi();
            }
        }

        void ShowStatus(string s)
        {
            statusMsg = s;
            statusAt = DateTime.Now;
            footer.Invalidate();
            Timer t = new Timer();
            t.Interval = 6200;
            t.Tick += delegate { t.Stop(); t.Dispose(); footer.Invalidate(); };
            t.Start();
        }

        void TryClose()
        {
            if (dirty && !Dlg.Show(this, L.S("退出", "Quit"), L.S("还有改动没有写入游戏，确定要退出吗？", "Unsaved changes will be lost. Quit anyway?"), L.S("退出", "Quit"))) return;
            Close();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (wheelRouter != null) Application.RemoveMessageFilter(wheelRouter);
            base.OnFormClosed(e);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (WindowState == FormWindowState.Normal && Theme.S > 0)
            {
                settings.Width = (int)Math.Round(Width / Theme.S);
                settings.Height = (int)Math.Round(Height / Theme.S);
            }
            settings.Save();
            base.OnFormClosing(e);
        }

        void DragWindow(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && e.X < header.Width - Theme.Px(360))
            {
                ReleaseCapture();
                SendMessage(Handle, 0xA1, 0x2, 0);
            }
        }

        // ------------------------------------------------------------ 窗口八向缩放

        const int WM_NCHITTEST = 0x84;
        const int HTLEFT = 10, HTRIGHT = 11, HTTOP = 12, HTTOPLEFT = 13, HTTOPRIGHT = 14,
                  HTBOTTOM = 15, HTBOTTOMLEFT = 16, HTBOTTOMRIGHT = 17;

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg != WM_NCHITTEST || m.Result != (IntPtr)1) return;
            Point p = PointToClient(new Point(m.LParam.ToInt32() & 0xFFFF, (m.LParam.ToInt32() >> 16) & 0xFFFF));
            int b = Theme.Px(6);
            bool left = p.X < b, right = p.X > ClientSize.Width - b, top = p.Y < b, bottom = p.Y > ClientSize.Height - b;
            if (left && top) m.Result = (IntPtr)HTTOPLEFT;
            else if (right && top) m.Result = (IntPtr)HTTOPRIGHT;
            else if (left && bottom) m.Result = (IntPtr)HTBOTTOMLEFT;
            else if (right && bottom) m.Result = (IntPtr)HTBOTTOMRIGHT;
            else if (left) m.Result = (IntPtr)HTLEFT;
            else if (right) m.Result = (IntPtr)HTRIGHT;
            else if (top) m.Result = (IntPtr)HTTOP;
            else if (bottom) m.Result = (IntPtr)HTBOTTOM;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!e.Control) return;
            if (e.KeyCode == Keys.S) { Apply(); e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.O) { Import(); e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.E) { Export(); e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.P) { OpenPresets(); e.SuppressKeyPress = true; }
        }

        void OnDragEnterFile(object sender, DragEventArgs e)
        {
            e.Effect = DragDropEffects.None;
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files != null && files.Length > 0 && files[0].EndsWith(".cfg", StringComparison.OrdinalIgnoreCase))
                e.Effect = DragDropEffects.Copy;
        }

        void OnDragDropFile(object sender, DragEventArgs e)
        {
            string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files == null || files.Length == 0) return;
            ImportFile(files[0]);
        }

        public void ShowForCapture(int w, int h)
        {
            StartPosition = FormStartPosition.Manual;
            Location = new Point(-32000, -32000);
            int dw = Theme.Px(w), dh = Theme.Px(h);
            Size = new Size(dw, dh);
            Show();
            LayoutUi();
            for (int i = 0; i < 12; i++) Application.DoEvents();
            System.Threading.Thread.Sleep(200);
            for (int i = 0; i < 12; i++) Application.DoEvents();
        }

        public void Shot(string path, int w, int h)
        {
            ShowForCapture(w, h);
            Snapper.Grab(this, path);
            Close();
        }

        // ---------------------------------------------------------- 自动化测试钩子
        public void TestNav(string key) { nav.Selected = key; ApplyFilter(); }
        public void TestSearch(string q) { search.SetQuery(q); ApplyFilter(); }
        public void TestOnlyChanged(bool on) { btnOnlyChanged.Selected = on; ApplyFilter(); }
        public void TestApplyPresetNamed(string keyword)
        {
            for (int i = 0; i < presets.Count; i++)
            {
                if (presets[i].Name.IndexOf(keyword, StringComparison.Ordinal) < 0) continue;
                ApplyPack(presets[i]);
                return;
            }
        }
        public CfgDoc TestDoc { get { return doc; } }
        public Sheet TestSheet { get { return sheet; } }
        public SettingsForm MakeSettings() { return new SettingsForm(gameDir, doc); }

        public string TestGameDir { get { return gameDir; } }
    }
}
