using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace TabBalanceUI
{
    internal static class Selftest
    {
        public static int Run(string[] args)
        {
            string cfg = args.Length > 1 ? args[1] : null;
            if (cfg == null) cfg = @"F:\dpsk\projects\tab-balance-mod\build\TABBalance.cfg";
            int fail = 0;
            CfgDoc doc = CfgDoc.Load(cfg);
            Console.WriteLine("source        : " + cfg);
            Console.WriteLine("lines         : " + doc.Lines.Count);
            Console.WriteLine("props         : " + doc.Props.Count);
            Console.WriteLine("cards         : " + doc.Cards.Count);
            Console.WriteLine("sections      : " + doc.Sections.Count);
            for (int i = 0; i < doc.Sections.Count; i++)
            {
                Section s = doc.Sections[i];
                Console.WriteLine(string.Format("  [{0}] {1} | subs={2} cards={3} props={4} changed={5}",
                    i, s.ShortTitle, s.Blocks.Count, CountCards(s), s.Count, s.ChangedCount));
            }
            Console.WriteLine("changed       : " + doc.ChangedCount);

            int expectRules = 0, expectStars = 0;
            foreach (string raw in File.ReadAllLines(cfg, Encoding.UTF8))
            {
                string t = raw.Trim();
                if (t.Length == 0 || t[0] == '#' || t[0] == ';') continue;
                if (t.IndexOf('=') <= 0) continue;
                expectRules++;
                int cut = t.IndexOf('#');
                if (cut > 0 && t.Substring(cut).IndexOf('★') >= 0) expectStars++;
            }
            Console.WriteLine("file rules    : " + expectRules + " (parsed " + doc.Props.Count + ")");
            Console.WriteLine("file starred  : " + expectStars + " (parsed " + doc.ChangedCount + ")");
            if (doc.Props.Count != expectRules) { Console.WriteLine("FAIL rule count mismatch"); fail++; }
            if (doc.ChangedCount != expectStars) { Console.WriteLine("FAIL star count mismatch"); fail++; }

            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int dup = 0;
            for (int i = 0; i < doc.Props.Count; i++) if (!seen.Add(doc.Props[i].Key)) dup++;
            if (dup != 0) { Console.WriteLine("FAIL duplicate keys " + dup); fail++; }

            string rendered = doc.Render();
            CfgDoc again = CfgDoc.Parse(rendered, null);
            if (again.Props.Count != doc.Props.Count) { Console.WriteLine("FAIL round-trip count"); fail++; }
            int mismatch = 0;
            for (int i = 0; i < doc.Props.Count && i < again.Props.Count; i++)
            {
                if (Math.Abs(doc.Props[i].Value - again.Props[i].Value) > 1e-9) mismatch++;
                if (Math.Abs(doc.Props[i].Vanilla - again.Props[i].Vanilla) > 1e-9) mismatch++;
                if (doc.Props[i].Label != again.Props[i].Label) mismatch++;
                if (doc.Props[i].Kind != again.Props[i].Kind) mismatch++;
            }
            Console.WriteLine("round-trip diffs: " + mismatch);
            if (mismatch != 0) { fail++; Console.WriteLine("FAIL round-trip"); }

            // ---- 官方预设（嵌入的 cfg 文件，界面不重算） ---------------------
            List<PresetPack> packs = Presets.Load();
            Console.WriteLine("presets       : " + packs.Count);
            if (packs.Count < 4) { Console.WriteLine("FAIL expected the official preset files"); fail++; }
            for (int i = 0; i < packs.Count; i++)
            {
                PresetPack p = packs[i];
                Console.WriteLine(string.Format("  [{0}] {1} | rules={2} | {3}", i, p.Name, p.RuleCount,
                    (p.Description ?? "").Replace("\n", " / ")));
                if (p.RuleCount < 100) { Console.WriteLine("FAIL preset " + p.Name + " looks empty"); fail++; }
                if (p.Name.Length == 0 || p.Name == p.Source) { Console.WriteLine("FAIL preset " + p.Source + " has no title"); fail++; }
            }

            int vanillaIdx = -1, zombieIdx = -1, playerIdx = -1;
            for (int i = 0; i < packs.Count; i++)
            {
                string n = packs[i].Name;
                if (n.IndexOf("原版", StringComparison.Ordinal) >= 0) vanillaIdx = i;
                else if (n.IndexOf("僵尸", StringComparison.Ordinal) >= 0) zombieIdx = i;
                else if (n.IndexOf("玩家", StringComparison.Ordinal) >= 0) playerIdx = i;
            }
            Console.WriteLine("preset index  : vanilla=" + vanillaIdx + " player=" + playerIdx + " zombie=" + zombieIdx);
            if (vanillaIdx < 0 || zombieIdx < 0) { Console.WriteLine("FAIL preset names not recognised"); fail++; }

            if (vanillaIdx >= 0)
            {
                doc.ApplyPreset(packs[vanillaIdx]);
                Console.WriteLine("vanilla preset -> changed " + doc.ChangedCount + " (expect 0)");
                if (doc.ChangedCount != 0) { Console.WriteLine("FAIL vanilla preset is not vanilla"); fail++; }
            }

            if (zombieIdx >= 0)
            {
                doc.ApplyPreset(packs[zombieIdx]);
                int zc = 0, zDamage = 0;
                for (int i = 0; i < doc.Props.Count; i++)
                {
                    PropItem p = doc.Props[i];
                    if (!(p.Id.StartsWith("Zombie") && p.Prop == "Damage")) continue;
                    zDamage++;
                    if (p.Changed) zc++;
                }
                Console.WriteLine("zombie preset -> changed " + doc.ChangedCount + " total | zombie Damage changed " + zc + "/" + zDamage);
                if (zc != zDamage || zDamage == 0) { Console.WriteLine("FAIL zombie preset does not cover zombie attacks"); fail++; }
                if (packs[zombieIdx].Matched < 100) { Console.WriteLine("FAIL preset matched too few rules"); fail++; }
            }

            if (playerIdx >= 0)
            {
                doc.ApplyPreset(packs[playerIdx]);
                int zUnder = 0;
                for (int i = 0; i < doc.Props.Count; i++)
                {
                    PropItem p = doc.Props[i];
                    if (p.Id.StartsWith("Zombie") && p.Changed) zUnder++;
                }
                Console.WriteLine("player preset -> changed " + doc.ChangedCount + " | zombie touched " + zUnder);
                if (zUnder != 0) { Console.WriteLine("FAIL player preset touched zombies"); fail++; }
            }

            doc.ResetAll();
            if (doc.ChangedCount != 0) { Console.WriteLine("FAIL reset"); fail++; }

            // 不依赖系统临时目录：写到被测 cfg 旁边，避免被环境策略影响
            string tmp = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(cfg)), "tabbalance_selftest_out.cfg");
            doc.Save(tmp);
            int assign = 0;
            string[] lines = File.ReadAllLines(tmp, Encoding.UTF8);
            foreach (string l in lines)
            {
                string t = l.Trim();
                if (t.Length == 0 || t[0] == '#') continue;
                if (t.IndexOf('=') > 0) assign++;
            }
            Console.WriteLine("written rules : " + assign);
            if (assign != expectRules) { Console.WriteLine("FAIL written rules"); fail++; }

            int bad = 0;
            foreach (string l in lines)
            {
                string t = l.Trim();
                if (t.Length == 0 || t[0] == '#') continue;
                int cut = t.IndexOf('#');
                if (cut >= 0) t = t.Substring(0, cut).Trim();
                int eq = t.IndexOf('=');
                if (eq <= 0) { bad++; continue; }
                string left = t.Substring(0, eq).Trim();
                int dot = left.IndexOf('.');
                if (dot <= 0 || dot == left.Length - 1) bad++;
            }
            Console.WriteLine("grammar errors: " + bad);
            if (bad != 0) { Console.WriteLine("FAIL grammar"); fail++; }

            Console.WriteLine(fail == 0 ? "SELFTEST PASS" : "SELFTEST FAIL " + fail);
            return fail == 0 ? 0 : 1;
        }


        public static int InstallTest(string sandbox)
        {
            int fail = 0;
            Directory.CreateDirectory(sandbox);
            string fakeExe = Path.Combine(sandbox, GameFinder.ExeName);
            if (!File.Exists(fakeExe)) File.WriteAllText(fakeExe, "fake");

            string original = @"<?xml version=""1.0"" encoding=""utf-8""?>
<configuration>
  <startup>
    <supportedRuntime version=""v4.0"" sku="".NETFramework,Version=v4.6""/>
  </startup>
  <runtime>
    <gcServer enabled=""true""/>
  </runtime>
</configuration>";
            string cfgPath = Path.Combine(sandbox, Mod.ConfigName);
            File.WriteAllText(cfgPath, original, new UTF8Encoding(false));

            Settings keep = Settings.Load();
            CfgDoc doc = CfgDoc.Load(@"F:\dpsk\projects\tab-balance-mod\build\TABBalance.cfg");

            string detail;
            string ok = Mod.Install(sandbox, doc.Render(), out detail);
            Console.WriteLine("install: " + (ok != null ? "ok" : "FAILED " + detail));
            if (ok == null) fail++;

            if (!File.Exists(Path.Combine(sandbox, Mod.DllName))) { Console.WriteLine("FAIL dll missing"); fail++; }
            if (!File.Exists(Path.Combine(sandbox, Mod.CfgName))) { Console.WriteLine("FAIL cfg missing"); fail++; }
            string text = File.ReadAllText(cfgPath);
            if (text.IndexOf("appDomainManagerAssembly") < 0) { Console.WriteLine("FAIL assembly not injected"); fail++; }
            if (text.IndexOf("TABBalance.ModAppDomainManager") < 0) { Console.WriteLine("FAIL type not injected"); fail++; }
            if (text.IndexOf("gcServer") < 0) { Console.WriteLine("FAIL lost existing runtime setting"); fail++; }
            Console.WriteLine("config after install:");
            Console.WriteLine(text);

            CfgDoc reread = CfgDoc.Load(Path.Combine(sandbox, Mod.CfgName));
            Console.WriteLine("reinstalled cfg rules: " + reread.Props.Count + " (source " + doc.Props.Count + ")");
            if (reread.Props.Count != doc.Props.Count) { Console.WriteLine("FAIL cfg round trip through install"); fail++; }

            if (!Mod.Installed(sandbox)) { Console.WriteLine("FAIL Installed() returned false"); fail++; }

            Mod.Uninstall(sandbox, false);
            string after = File.ReadAllText(cfgPath);
            if (after.IndexOf("appDomainManager") >= 0) { Console.WriteLine("FAIL uninstall left injection"); fail++; }
            if (File.Exists(Path.Combine(sandbox, Mod.DllName))) { Console.WriteLine("FAIL dll not removed"); fail++; }
            if (!File.Exists(Path.Combine(sandbox, Mod.CfgName))) { Console.WriteLine("FAIL cfg should be kept on uninstall"); fail++; }
            Console.WriteLine("config after uninstall:");
            Console.WriteLine(after);

            Console.WriteLine(fail == 0 ? "INSTALLTEST PASS" : "INSTALLTEST FAIL " + fail);
            return fail == 0 ? 0 : 1;
        }

        static int CountCards(Section s)
        {
            int n = 0;
            for (int i = 0; i < s.Blocks.Count; i++) n += s.Blocks[i].Cards.Count;
            return n;
        }
    }
}