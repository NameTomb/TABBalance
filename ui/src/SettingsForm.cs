using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace TabBalanceUI
{
    internal sealed class SettingsForm : Form
    {
        TextBox txtDir;
        Btn btnBrowse, btnAuto, btnInstall, btnUninstall, btnRestore, btnOpenBak, btnOpenGame, btnClose;
        CfgDoc doc;
        string dir;
        string hint = "";

        public bool GameDirChanged;
        public bool ReloadRequested;
        public bool LangChanged;
        public string Lang = "auto";
        public string GameDir { get { return dir; } }

        Btn langAuto, langZh, langEn;

        void SetLang(string lang)
        {
            Lang = lang;
            LangChanged = true;
            langAuto.Selected = lang == "auto";
            langZh.Selected = lang == "zh";
            langEn.Selected = lang == "en";
            langAuto.Invalidate(); langZh.Invalidate(); langEn.Invalidate();
        }

        public SettingsForm(string gameDir, CfgDoc document)
        {
            doc = document;
            dir = gameDir;
            Text = L.S("设置", "Settings");
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Bg1;
            ShowInTaskbar = false;
            ClientSize = new Size(Theme.Px(566), Theme.Px(452));
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw, true);

            txtDir = new TextBox();
            txtDir.BackColor = Theme.Bg2;
            txtDir.ForeColor = Theme.Fg;
            txtDir.BorderStyle = BorderStyle.FixedSingle;
            txtDir.Font = Theme.Body;
            txtDir.Text = dir ?? "";
            txtDir.Bounds = new Rectangle(Theme.Px(24), Theme.Px(96), Theme.Px(518), Theme.Px(26));
            Controls.Add(txtDir);

            btnBrowse = Mk(L.S("浏览…", "Browse…"), Theme.Px(24), Theme.Px(132), Theme.Px(96));
            btnBrowse.Click += delegate { Browse(); };
            btnAuto = Mk(L.S("自动检测", "Detect"), Theme.Px(128), Theme.Px(132), Theme.Px(96));
            btnAuto.Click += delegate { AutoDetect(); };

            btnInstall = Mk(L.S("安装 / 更新模组", "Install / update mod"), Theme.Px(24), Theme.Px(216), Theme.Px(150));
            btnInstall.Kind = BtnKind.Primary;
            btnInstall.Tint = Theme.Accent;
            btnInstall.Click += delegate { Install(); };

            btnUninstall = Mk(L.S("卸载模组", "Uninstall mod"), Theme.Px(182), Theme.Px(216), Theme.Px(110));
            btnUninstall.Click += delegate { Uninstall(); };

            btnRestore = Mk(L.S("恢复原始配置", "Restore original"), Theme.Px(300), Theme.Px(216), Theme.Px(124));
            btnRestore.Click += delegate { RestoreOriginal(); };

            btnOpenBak = Mk(L.S("打开备份文件夹", "Open backups"), Theme.Px(182), Theme.Px(262), Theme.Px(150));
            btnOpenBak.Click += delegate { OpenFolder(AppPaths.BackupDir); };

            btnOpenGame = Mk(L.S("打开游戏目录", "Open game folder"), Theme.Px(24), Theme.Px(262), Theme.Px(150));
            btnOpenGame.Click += delegate { if (GameFinder.IsGameDir(dir)) OpenFolder(dir); };

            // 语言切换（右上角三个小按钮）
            int lx = Theme.Px(566 - 24 - 3 * 46 - 2 * 6), ly = Theme.Px(16);
            langAuto = Mk("Auto", lx, ly, Theme.Px(46)); langAuto.Height = Theme.Px(26);
            langAuto.Click += delegate { SetLang("auto"); };
            langZh = Mk("中文", lx + Theme.Px(52), ly, Theme.Px(46)); langZh.Height = Theme.Px(26);
            langZh.Click += delegate { SetLang("zh"); };
            langEn = Mk("EN", lx + Theme.Px(104), ly, Theme.Px(46)); langEn.Height = Theme.Px(26);
            langEn.Click += delegate { SetLang("en"); };
            try { Lang = Settings.Load().Lang ?? "auto"; } catch { }
            langAuto.Selected = Lang == "auto";
            langZh.Selected = Lang == "zh";
            langEn.Selected = Lang == "en";

            btnClose = Mk(L.S("关闭", "Close"), Theme.Px(566 - 24 - 96), Theme.Px(452 - 56), Theme.Px(96));
            btnClose.Height = Theme.Px(34);
            btnClose.Click += delegate { Close(); };
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            txtDir.DeselectAll();
        }

        Btn Mk(string text, int x, int y, int w)
        {
            Btn b = new Btn();
            b.Text = text;
            b.Kind = BtnKind.Ghost;
            b.Surface = Theme.Bg1;
            b.BackColor = Theme.Bg1;
            b.Bounds = new Rectangle(x, y, w, Theme.Px(34));
            b.Font = Theme.Body;
            Controls.Add(b);
            return b;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Theme.StrokeRound(g, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Theme.Px(10), Theme.Line2, 1f);

            Theme.Text(g, L.S("设置", "Settings"), Theme.H2, Theme.Fg, new RectangleF(Theme.Px(24), Theme.Px(18), Theme.Px(200), Theme.Px(30)), ContentAlignment.MiddleLeft);
            Theme.Text(g, L.S("游戏目录", "Game folder"), Theme.Small, Theme.Dim, new RectangleF(Theme.Px(24), Theme.Px(70), Theme.Px(200), Theme.Px(20)), ContentAlignment.MiddleLeft);

            bool valid = GameFinder.IsGameDir(dir);
            string state;
            Color sc;
            if (!valid) { state = L.S("目录无效：这里没有 ", "Invalid folder: no ") + GameFinder.ExeName + L.S("", " here"); sc = Theme.Red; }
            else if (Mod.Installed(dir)) { state = L.S("已安装 v", "Installed v") + (Mod.GameVersion(dir) ?? "?") + L.S(" · 配置已注入启动项", " · launch entry injected"); sc = Theme.Green; }
            else if (File.Exists(Path.Combine(dir, Mod.DllName))) { state = L.S("文件已在，但启动项未注入（重新安装即可修复）", "Files present but launch entry missing (reinstall fixes it)"); sc = Theme.Gold; }
            else { state = L.S("未安装", "Not installed"); sc = Theme.Gold; }
            Theme.Dot(g, Theme.Px(28), Theme.Px(190), Theme.Px(3.5f), sc);
            Theme.Text(g, state, Theme.Small, sc, new RectangleF(Theme.Px(38), Theme.Px(178), Theme.Px(500), Theme.Px(24)), ContentAlignment.MiddleLeft);

            string h = hint.Length > 0 ? hint : L.S(
                "提示：安装后也可以在游戏目录里直接改 TABBalance.cfg（改完重启游戏即可），\n或者随时回到这个界面重新写入。卸载会移除 dll 与启动项，保留 cfg 以便下次沿用。",
                "Tip: after installing you can also edit TABBalance.cfg directly in the game folder (then restart the game),\nor come back here and write it again. Uninstall removes the dll and launch entry but keeps your cfg.");
            Theme.Text(g, h, Theme.Tiny, hint.Length > 0 ? Theme.Dim : Theme.Dim2, new RectangleF(Theme.Px(24), Theme.Px(306), Theme.Px(518), Theme.Px(86)), ContentAlignment.TopLeft);

            Theme.Text(g, L.S("备份位置：", "Backups: ") + AppPaths.BackupDir, Theme.Tiny, Theme.Dim2,
                new RectangleF(Theme.Px(24), Theme.Px(452 - 124), Theme.Px(518), Theme.Px(20)), ContentAlignment.MiddleLeft);
            Theme.Text(g, L.S("写入前会自动备份被覆盖的 cfg / dll / exe.config", "Every overwritten cfg / dll / exe.config is backed up first"), Theme.Tiny, Theme.Dim2,
                new RectangleF(Theme.Px(24), Theme.Px(452 - 106), Theme.Px(518), Theme.Px(20)), ContentAlignment.MiddleLeft);
            Theme.Text(g, "v" + AppInfo.Version + " · " + AppInfo.Author + " · MIT License", Theme.Tiny, Theme.Dim2,
                new RectangleF(Theme.Px(24), Theme.Px(452 - 88), Theme.Px(500), Theme.Px(20)), ContentAlignment.MiddleLeft);
            Theme.Text(g, L.S("代码与回题：", "Code & issues: ") + AppInfo.Repo, Theme.Tiny, Theme.Dim2,
                new RectangleF(Theme.Px(24), Theme.Px(452 - 72), Theme.Px(500), Theme.Px(20)), ContentAlignment.MiddleLeft);
        }

        void Browse()
        {
            FolderBrowserDialog d = new FolderBrowserDialog();
            d.Description = L.S("选择 They Are Billions 安装目录（包含 TheyAreBillions.exe）", "Select the They Are Billions folder (the one with TheyAreBillions.exe)");
            if (d.ShowDialog(this) == DialogResult.OK)
            {
                txtDir.Text = d.SelectedPath;
                SetDir(d.SelectedPath);
            }
        }

        void AutoDetect()
        {
            string found = GameFinder.Find(null);
            if (found == null)
            {
                hint = L.S("没能自动找到游戏目录。请用「浏览…」手动指定。", "Could not find the game folder. Use Browse… and pick it manually.");
                Invalidate();
                return;
            }
            txtDir.Text = found;
            SetDir(found);
            hint = L.S("已找到：", "Found: ") + found;
        }

        void SetDir(string d)
        {
            dir = d;
            GameDirChanged = true;
            ReloadRequested = true;
            Invalidate();
        }

        void Install()
        {
            string d = txtDir.Text.Trim();
            if (!GameFinder.IsGameDir(d)) { hint = L.S("目录里没有 ", "No ") + GameFinder.ExeName + L.S("，请确认路径。", " in that folder."); Invalidate(); return; }
            if (Mod.GameRunning()) { hint = L.S("游戏正在运行，请先完全退出。", "The game is running — please quit it first."); Invalidate(); return; }
            string detail;
            string ok;
            try { ok = Mod.Install(d, doc.Render(), out detail); }
            catch (Exception ex)
            {
                if (Perm.IsDenied(ex)) { Dlg.Info(this, L.S("需要管理员权限", "Administrator rights required"), Perm.Hint); hint = L.S("需要管理员权限，见弹出的提示。", "Administrator rights required — see the dialog."); }
                else { hint = L.S("写入失败：", "Write failed: ") + ex.Message; }
                Invalidate();
                return;
            }
            if (ok == null) { hint = detail; Invalidate(); return; }
            SetDir(d);
            hint = L.S("安装完成。\n", "Installed.\n") + detail + L.S("\n重启游戏后生效。", "\nTakes effect next time you start the game.");
            ReloadRequested = true;
            Invalidate();
        }

        void Uninstall()
        {
            if (!GameFinder.IsGameDir(dir)) { hint = L.S("先指定有效的游戏目录。", "Pick a valid game folder first."); Invalidate(); return; }
            if (!Dlg.Show(this, L.S("卸载模组", "Uninstall mod"), L.S(
                "从游戏目录移除模组？\n\n会删除 TABBalanceMod.dll 并从启动项里移除注入配置。\n游戏目录里的 TABBalance.cfg 会保留（下次安装直接沿用）。",
                "Remove the mod from the game folder?\n\nThis deletes TABBalanceMod.dll and removes the launch entry.\nTABBalance.cfg in the game folder is kept for next time."),
                L.S("卸载", "Uninstall"))) return;
            Mod.Uninstall(dir, false);
            hint = L.S("已卸载。可以正常启动游戏（原版数值）。", "Uninstalled. The game now runs with vanilla values.");
            Invalidate();
        }

        void RestoreOriginal()
        {
            if (!GameFinder.IsGameDir(dir)) return;
            string p = Mod.RestoreOriginalConfig(dir);
            hint = p == null
                ? L.S("没有找到原始备份（可能从未安装过，或备份被删）。", "No original backup found (never installed, or it was deleted).")
                : L.S("已恢复原始启动配置。\n备份：\n", "Original launch config restored.\nBackup:\n") + p;
            Invalidate();
        }

        void OpenFolder(string p)
        {
            try { Process.Start("explorer.exe", "\"" + p + "\""); }
            catch (Exception ex) { hint = ex.Message; Invalidate(); }
        }
    }
}
