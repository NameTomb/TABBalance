using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace TabBalanceUI
{
    internal static class Program
    {
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);
        const int WM_LBUTTONDOWN = 0x201, WM_LBUTTONUP = 0x202;

        [STAThread]
        static int Main(string[] args)
        {
            try
            {
                try { Console.OutputEncoding = Encoding.UTF8; } catch { }

                string forcedLang = null;
                for (int i = 0; i < args.Length - 1; i++)
                    if (args[i] == "--lang") forcedLang = args[i + 1];
                if (forcedLang == null)
                {
                    try { forcedLang = Settings.Load().Lang; } catch { }
                    if (forcedLang == "auto") forcedLang = null;
                }
                L.Init(forcedLang);
                if (args.Length > 0 && args[0] == "--selftest") return Selftest.Run(args);
                if (args.Length > 2 && args[0] == "--render")
                {
                    CfgDoc d = CfgDoc.Load(args[1]);
                    File.WriteAllText(args[2], d.Render(), new UTF8Encoding(true));
                    Console.WriteLine("rendered " + d.Props.Count + " rules -> " + args[2]);
                    return 0;
                }
                if (args.Length > 1 && args[0] == "--installtest") return Selftest.InstallTest(args[1]);
                if (args.Length > 1 && args[0] == "--ietest") return IeTest.Run(args[1]);
                if (args.Length > 0 && args[0] == "--checkload")
                {
                    using (MainForm f = new MainForm())
                    {
                        Console.WriteLine("portable=" + Portable.IsGameFolder);
                        Console.WriteLine("gameDir =" + (f.TestGameDir ?? "(null)"));
                        Console.WriteLine("source  =" + (f.TestDoc.SourcePath ?? "(内置默认)"));
                        Console.WriteLine("presets =" + Presets.Load().Count);
                        Console.WriteLine("presetDir=" + Portable.PresetDir);
                    }
                    return 0;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                try { SetProcessDPIAware(); } catch { }
                Theme.Init(DpiScale());

                if (args.Length > 1 && args[0] == "--shot")
                {
                    using (MainForm f = new MainForm())
                    {
                        int w = 1180, h = 800;
                        if (args.Length > 2) w = int.Parse(args[2]);
                        if (args.Length > 3) h = int.Parse(args[3]);
                        f.Shot(args[1], w, h);
                    }
                    return 0;
                }

                if (args.Length > 1 && args[0] == "--scenes")
                {
                    RunScenes(args[1]);
                    return 0;
                }

                if (args.Length > 0)
                {
                    Console.WriteLine("unknown arguments: " + string.Join(" ", args));
                    Console.WriteLine("usage: TabBalanceUI.exe [--selftest file.cfg] [--render in.cfg out.cfg] [--shot out.png w h] [--scenes dir] [--installtest dir]");
                    return 1;
                }

                Application.Run(new MainForm());
                return 0;
            }
            catch (Exception e)
            {
                try { File.WriteAllText(Path.Combine(AppPaths.LocalDir, "ui-error.txt"), e.ToString()); }
                catch { }
                // 命令行模式下不要弹窗（无桌面会直接挂死），只把异常打到 stderr
                if (args.Length > 0)
                {
                    try { Console.Error.WriteLine("FATAL: " + e); } catch { }
                    return 2;
                }
                MessageBox.Show(e.ToString(), "TABBalance 启动失败");
                return 2;
            }
        }

        static void RunScenes(string dir)
        {
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            using (MainForm f = new MainForm())
            {
                f.ShowForCapture(1180, 800);

                Snapper.Grab(f, Path.Combine(dir, "01-all.png"));


                // 点卡片标题，验证折叠
                Sheet sh = f.TestSheet;
                int target = -1;
                for (int i = 0; i < sh.RowCount; i++)
                {
                    Row r = sh.RowAt(i);
                    if (r != null && r.Kind == RowKind.CardHead && r.Y - sh.Scroll > 60)
                    {
                        int y = r.Y - sh.Scroll + r.H / 2;
                        IntPtr hwnd = sh.Handle;
                        SendMessage(hwnd, WM_LBUTTONDOWN, 1, (y << 16) | 200);
                        SendMessage(hwnd, WM_LBUTTONUP, 0, (y << 16) | 200);
                        target = y;
                        break;
                    }
                }
                Application.DoEvents();
                Snapper.Grab(f, Path.Combine(dir, "02-collapsed.png"));

                f.TestNav("sec:2");
                Snapper.Grab(f, Path.Combine(dir, "03-zombie.png"));

                f.TestApplyPresetNamed("僵尸");
                Console.WriteLine("presets applied for scene: zombie");
                Snapper.Grab(f, Path.Combine(dir, "04-preset-zombie.png"));

                f.TestOnlyChanged(true);
                Snapper.Grab(f, Path.Combine(dir, "05-only-changed.png"));

                f.TestOnlyChanged(false);
                f.TestNav("sec:0");
                f.TestSearch("射程");
                Snapper.Grab(f, Path.Combine(dir, "06-search.png"));

                f.TestSearch("");
                f.TestNav("all");
                Snapper.Grab(f, Path.Combine(dir, "07-back.png"));

                // 行内编辑：双击数值 → 输入 → 提交
                Sheet sh2 = f.TestSheet;
                for (int i = 0; i < sh2.RowCount; i++)
                {
                    Row r = sh2.RowAt(i);
                    if (r == null || r.Kind != RowKind.Prop) continue;
                    PropItem p = (PropItem)r.Ref;
                    if (p.IsBool || p.Changed) continue;
                    int y = r.Y - sh2.Scroll + r.H / 2;
                    int x = sh2.Width - Theme.Px(170);
                    if (y < 60 || y > sh2.Height - 40) continue;
                    SendMessage(sh2.Handle, 0x201, 1, (y << 16) | x);   // LBUTTONDOWN
                    SendMessage(sh2.Handle, 0x202, 0, (y << 16) | x);   // LBUTTONUP
                    SendMessage(sh2.Handle, 0x203, 1, (y << 16) | x);   // LBUTTONDBLCLK
                    SendMessage(sh2.Handle, 0x202, 0, (y << 16) | x);   // LBUTTONUP
                    Application.DoEvents();
                    if (!sh2.EditorOpen) { Console.WriteLine("FAIL double click did not open editor"); return; }
                    Console.WriteLine("editor opened on " + p.Key + " text=" + sh2.EditorText);
                    sh2.EditorText = "999";
                    sh2.CommitEditor();
                    Application.DoEvents();
                    Console.WriteLine("after edit: " + p.Key + " = " + p.ValueText + " (changed=" + p.Changed + ")");
                    Snapper.Grab(f, Path.Combine(dir, "09-edited.png"));
                    break;
                }
                // 滚轮微调 + 单击输入
                f.TestDoc.ResetAll();
                f.TestSheet.Rebuild();
                f.TestNav("sec:0");
                Application.DoEvents();
                Sheet sh3 = f.TestSheet;
                for (int i = 0; i < sh3.RowCount; i++)
                {
                    Row r = sh3.RowAt(i);
                    if (r == null || r.Kind != RowKind.Prop) continue;
                    int cy = r.Y - sh3.Scroll + r.H / 2;
                    if (cy < 70 || cy > sh3.Height - 60) continue;
                    PropItem p2 = (PropItem)r.Ref;
                    if (p2.IsBool) continue;
                    double v0 = p2.Value;
                    Point track = new Point((sh3.Width + Theme.Px(22)) / 2, cy);
                    sh3.HandleWheelAt(track, 120);
                    double v1 = p2.Value;
                    sh3.HandleWheelAt(track, 120);
                    double v2 = p2.Value;
                    sh3.HandleWheelAt(track, -120);
                    double v3 = p2.Value;
                    // 在列表空白处滚轮应当只滚动、不改值
                    double before = p2.Value;
                    bool consumed = sh3.HandleWheelAt(new Point(Theme.Px(30), cy), 120);
                    if (consumed || Math.Abs(p2.Value - before) > 1e-9)
                        Console.WriteLine("FAIL 在非滑轨区域滚轮不应改值");
                    Console.WriteLine("非滑轨区域滚轮: consumed=" + consumed + " 值未变=" + (Math.Abs(p2.Value - before) < 1e-9));
                    Console.WriteLine("滚轮微调 " + p2.Key + ": " + v0 + " -> " + v1 + " -> " + v2 + " -> " + v3 + " (step " + p2.Step + ")");
                    if (!(v1 > v0 && v2 > v1 && v3 == v1)) Console.WriteLine("FAIL 滚轮微调不符合步进");

                    // 单击“当前值”进入编辑
                    int vx = sh3.Width - Theme.Px(174);
                    SendMessage(sh3.Handle, 0x201, 1, (cy << 16) | vx);
                    SendMessage(sh3.Handle, 0x202, 0, (cy << 16) | vx);
                    Application.DoEvents();
                    Console.WriteLine("单击数值进入编辑: " + sh3.EditorOpen);
                    if (!sh3.EditorOpen) Console.WriteLine("FAIL 单击数值没有进入编辑");
                    sh3.CommitEditor();
                    Snapper.Grab(f, Path.Combine(dir, "15-wheel-edit.png"));
                    break;
                }
                f.TestDoc.ResetAll();
                f.TestSheet.Rebuild();
                Application.DoEvents();

                using (SettingsForm s = f.MakeSettings())
                    Snapper.GrabDialog(s, Path.Combine(dir, "08-settings.png"));

                string sampleCfg = "F:/dpsk/projects/TABBalance_unpacked/dist/TABBalance.cfg";
                if (File.Exists(sampleCfg))
                {
                    using (Dlg d = f.MakeImportPreview(sampleCfg))
                        Snapper.GrabDialog(d, Path.Combine(dir, "14-import.png"));
                }

                // 重置为原版：应当显示“与文件不一样”，而不是“0 项”
                f.TestResetToVanilla();
                Application.DoEvents();
                Console.WriteLine("重置后 dirty=" + f.TestDirty + " 与原版不同=" + f.TestDoc.ChangedCount);
                Snapper.Grab(f, Path.Combine(dir, "17-reset.png"));
                f.TestDoc.ResetAll();
                f.TestSheet.Rebuild();
                Application.DoEvents();

                // 模拟“找不到游戏目录”的场景（用户遇到的那种）
                MainForm.ForceNoGameDir = true;
                using (MainForm nf = new MainForm())
                {
                    nf.ShowForCapture(1180, 800);
                    nf.TestApplyPresetNamed("小幅度");
                    Application.DoEvents();
                    Snapper.Grab(nf, Path.Combine(dir, "16-no-gamedir.png"));
                    nf.Close();
                }
                MainForm.ForceNoGameDir = false;

                using (PresetForm pf = f.MakePresetForm())
                {
                    pf.SelectIndex(1);
                    Snapper.GrabDialog(pf, Path.Combine(dir, "10-presets.png"));
                }
                using (Dlg d = Dlg.Make("还原全部", "把所有数值恢复成原版值？\n（文件里未涉及的行不受影响）", "还原", true))
                    Snapper.GrabDialog(d, Path.Combine(dir, "13-dialog.png"));

                f.Close();
            }
            using (MainForm g = new MainForm())
            {
                g.ShowForCapture(1000, 660);
                Snapper.Grab(g, Path.Combine(dir, "11-narrow.png"));
                g.Close();
            }
            using (MainForm h = new MainForm())
            {
                h.ShowForCapture(1500, 940);
                Snapper.Grab(h, Path.Combine(dir, "12-wide.png"));
                h.Close();
            }
            Console.WriteLine("scenes ok -> " + dir);
        }

        static float DpiScale()
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                return Math.Max(1f, g.DpiX / 96f);
        }

        [DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();
    }
}