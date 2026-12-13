using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace TabBalanceUI
{
    /// <summary>
    /// 导出→导入往返自检，以及与一份旧版本 cfg 的差异核对。
    /// </summary>
    internal static class IeTest
    {
        public static int Run(string workDir)
        {
            int fail = 0;
            if (!Directory.Exists(workDir)) Directory.CreateDirectory(workDir);

            using (MainForm f = new MainForm())
            {
                CfgDoc doc = f.TestDoc;
                int rules = doc.Props.Count;
                Console.WriteLine("source rules  : " + rules + " (changed " + doc.ChangedCount + ")");

                // ---- 1. 导出 ---------------------------------------------------
                string exp = Path.Combine(workDir, "TBUI-export.cfg");
                f.TestExport(exp);
                long size = new FileInfo(exp).Length;
                string[] head = File.ReadAllLines(exp, Encoding.UTF8);
                Console.WriteLine("export file   : " + exp + " (" + size + " bytes)");
                for (int i = 0; i < Math.Min(6, head.Length); i++) Console.WriteLine("   " + head[i]);

                int exportedRules = 0;
                bool hasAt = false, hasApp = false, hasDecl = false;
                for (int i = 0; i < Math.Min(8, head.Length); i++)
                {
                    if (head[i].Contains("导出于：")) hasAt = true;
                    if (head[i].Contains("程序：")) hasApp = true;
                    if (head[i].Contains("规则：")) hasDecl = true;
                }
                foreach (string l in head)
                {
                    string t = l.Trim();
                    if (t.Length == 0 || t[0] == '#') continue;
                    if (t.IndexOf('=') > 0) exportedRules++;
                }
                Console.WriteLine("export header : time=" + hasAt + " app=" + hasApp + " rules=" + hasDecl);
                if (!hasAt || !hasApp || !hasDecl) { Console.WriteLine("FAIL export header incomplete"); fail++; }
                if (exportedRules != rules) { Console.WriteLine("FAIL export rule count " + exportedRules); fail++; }

                // ---- 2. 原样导回（同版本往返） ----------------------------------
                PresetPack back = PresetPack.FromFile(exp);
                back.Compare(doc);
                Console.WriteLine("re-import     : file=" + back.RuleCount + " declared=" + back.DeclaredRules
                    + " matched=" + back.Matched + "/" + rules
                    + " extra=" + back.ExtraKeys.Count + " missing=" + back.MissingKeys.Count);
                Console.WriteLine("meta          : at='" + back.ExportedAt + "' by='" + back.ExportedBy + "'");
                if (back.DeclaredRules != rules) { Console.WriteLine("FAIL declared rules"); fail++; }
                if (back.Matched != rules) { Console.WriteLine("FAIL matched"); fail++; }
                if (back.ExtraKeys.Count != 0 || back.MissingKeys.Count != 0) { Console.WriteLine("FAIL round-trip diff"); fail++; }

                string before = doc.Render();
                back.ApplyTo(doc);
                string after = doc.Render();
                Console.WriteLine("apply -> identical render: " + (before == after));
                if (before != after) { Console.WriteLine("FAIL apply changed the document"); fail++; }
                if (back.Changed != doc.ChangedCount) { Console.WriteLine("FAIL changed count"); fail++; }

                // ---- 3. 导入旧版本配置（版本核对） -------------------------------
                string[] oldCandidates = new string[]
                {
                    @"F:\dpsk\projects\TABBalance_unpacked\dist\TABBalance.cfg",
                    @"F:\dpsk\projects\tab-balance-mod\TABBalance_v2.0\TABBalance.cfg"
                };
                string old = null;
                for (int i = 0; i < oldCandidates.Length; i++)
                    if (File.Exists(oldCandidates[i])) { old = oldCandidates[i]; break; }

                if (old != null)
                {
                    PresetPack legacy = PresetPack.FromFile(old);
                    legacy.Compare(doc);
                    Console.WriteLine("legacy file   : " + old);
                    Console.WriteLine("legacy rules  : " + legacy.RuleCount + " | matched=" + legacy.Matched
                        + " extra=" + legacy.ExtraKeys.Count + " missing=" + legacy.MissingKeys.Count);
                    if (legacy.MissingKeys.Count > 0)
                        Console.WriteLine("  missing: " + string.Join(", ", legacy.MissingKeys.ToArray()));
                    if (legacy.ExtraKeys.Count > 0)
                        Console.WriteLine("  extra  : " + string.Join(", ", legacy.ExtraKeys.ToArray()));
                    if (legacy.Matched <= 0) { Console.WriteLine("FAIL legacy matched nothing"); fail++; }

                    string summary = f.BuildImportSummary(legacy, old);
                    Console.WriteLine("--- import dialog text ---");
                    Console.WriteLine(summary);

                    legacy.ApplyTo(doc);
                    int stillRules = doc.Props.Count;
                    int changed = doc.ChangedCount;
                    Console.WriteLine("after legacy apply: rules=" + stillRules + " changed=" + changed);
                    if (stillRules != rules) { Console.WriteLine("FAIL applying a legacy file changed the structure"); fail++; }
                    string rendered = doc.Render();
                    int renderedRules = 0;
                    foreach (string l in rendered.Split('\n'))
                    {
                        string t = l.Trim();
                        if (t.Length == 0 || t[0] == '#') continue;
                        if (t.IndexOf('=') > 0) renderedRules++;
                    }
                    Console.WriteLine("rendered rules: " + renderedRules + " (expect " + rules + ")");
                    if (renderedRules != rules) { Console.WriteLine("FAIL rendered rule count"); fail++; }
                }

                // ---- 4. 导入一份官方预设 -----------------------------------------
                List<PresetPack> packs = Presets.Load();
                if (packs.Count > 0)
                {
                    PresetPack p = packs[0];
                    p.Compare(doc);
                    Console.WriteLine("preset import : " + p.Name + " rules=" + p.RuleCount
                        + " matched=" + p.Matched + " extra=" + p.ExtraKeys.Count + " missing=" + p.MissingKeys.Count);
                    if (p.Matched != rules) { Console.WriteLine("FAIL preset does not cover the config"); fail++; }
                }

                doc.ResetAll();
            }

            Console.WriteLine(fail == 0 ? "IETEST PASS" : "IETEST FAIL " + fail);
            return fail == 0 ? 0 : 1;
        }
    }
}
