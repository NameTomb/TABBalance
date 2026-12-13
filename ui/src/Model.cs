using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace TabBalanceUI
{
    /// <summary>
    /// A preset is nothing but an official TABBalance.cfg file (dist预设文件夹).
    /// 不自己造数值：文件里写多少就套多少。
    /// </summary>
    internal sealed class PresetPack
    {
        public string Name = "";
        public string Description = "";
        public string Source = "";
        public Dictionary<string, double> Values = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        public int RuleCount { get { return Values.Count; } }
        public int Matched;
        public int Changed;
        public string FilePath;
        public bool BuiltIn;
        public List<string> MissingKeys = new List<string>();
        public List<string> ExtraKeys = new List<string>();

        /// <summary>英文界面下的显示名（内置预设按名称关键字映射，自建预设保留原名）</summary>
        public string DisplayName
        {
            get
            {
                if (!L.En || !BuiltIn) return Name;
                if (Name.IndexOf("原版", StringComparison.Ordinal) >= 0) return "Vanilla";
                if (Name.IndexOf("僵尸", StringComparison.Ordinal) >= 0) return "Small zombie buff";
                if (Name.IndexOf("大幅", StringComparison.Ordinal) >= 0) return "Big player buff";
                if (Name.IndexOf("小幅", StringComparison.Ordinal) >= 0) return "Small player buff";
                return Name;
            }
        }

        public string DisplayDesc
        {
            get
            {
                if (!L.En || !BuiltIn) return Description;
                if (Name.IndexOf("原版", StringComparison.Ordinal) >= 0)
                    return "All values are the game's default.";
                if (Name.IndexOf("僵尸", StringComparison.Ordinal) >= 0)
                    return "Zombie life +15%, armor +0.05, run speed +5%, damage +10%, bounty +20%.";
                if (Name.IndexOf("大幅", StringComparison.Ordinal) >= 0)
                    return "Player costs -30%, life +30%, damage +25%, research -30%, upkeep -40%.";
                if (Name.IndexOf("小幅", StringComparison.Ordinal) >= 0)
                    return "Player costs -10%, life +10%, damage +10%, research -10%, upkeep -10%.";
                return Description;
            }
        }

        public string ExportedAt = "";
        public string ExportedBy = "";
        public int DeclaredRules = -1;

        public static PresetPack FromFile(string path)
        {
            PresetPack pack = Parse(File.ReadAllText(path, Encoding.UTF8), Path.GetFileName(path));
            pack.FilePath = path;
            return pack;
        }

        /// <summary>比对文件与当前配置：命中多少、文件缺哪些、文件多出哪些。</summary>
        public void Compare(CfgDoc doc)
        {
            MissingKeys = new List<string>();
            ExtraKeys = new List<string>();
            Matched = 0;
            for (int i = 0; i < doc.Props.Count; i++)
            {
                if (Values.ContainsKey(doc.Props[i].Key)) Matched++;
                else MissingKeys.Add(doc.Props[i].Key);
            }
            foreach (KeyValuePair<string, double> kv in Values)
                if (!doc.HasKey(kv.Key)) ExtraKeys.Add(kv.Key);
            ExtraKeys.Sort(StringComparer.OrdinalIgnoreCase);
        }

        public static PresetPack Parse(string text, string source)
        {
            PresetPack pack = new PresetPack();
            pack.Source = source;
            pack.Name = source;
            pack.Description = "";

            if (text != null)
            {
                string[] lines = text.Replace("\r\n", "\n").Split('\n');
                // 文件头在头两条装饰线之间，别把后面的目录/分区注释也吞进来
                
                int first = -1, second = -1;
                for (int i = 0; i < lines.Length; i++)
                {
                    string t = lines[i].Trim();
                    if (t.Length < 2 || t[0] != '#') continue;
                    string body = t.TrimStart('#').Trim();
                    if (body.Length == 0 || body[0] != '\u2550') continue;
                    if (first < 0) first = i;
                    else { second = i; break; }
                }
                int from = first >= 0 ? first + 1 : 0;
                int to = second >= 0 ? second - 1 : Math.Min(lines.Length - 1, from + 7);
                for (int i = from; i <= to; i++)
                {
                    string t = lines[i].Trim().TrimStart('#').Trim();
                    if (t.Length == 0) continue;
                    if (t[0] == '\u2550' || t[0] == '\u2500') continue;
                    if (t.StartsWith("\u5BFC\u51FA\u4E8E\uFF1A", StringComparison.Ordinal))   // 导出于：
                    { pack.ExportedAt = t.Substring(4).Trim(); continue; }
                    if (t.StartsWith("\u7A0B\u5E8F\uFF1A", StringComparison.Ordinal))            // 程序：
                    { pack.ExportedBy = t.Substring(3).Trim(); continue; }
                    if (t.StartsWith("\u89C4\u5219\uFF1A", StringComparison.Ordinal))            // 规则：
                    {
                        string digits = Regex.Match(t.Substring(3), "\\d+").Value;
                        int n;
                        if (int.TryParse(digits, out n)) pack.DeclaredRules = n;
                        continue;
                    }
                    int k = t.IndexOf("\u9884\u8BBE\uFF1A", StringComparison.Ordinal);   // 预设：
                    if (k >= 0) { pack.Name = t.Substring(k + 3).Trim(); continue; }
                    if (t.StartsWith("TABBalance.cfg", StringComparison.OrdinalIgnoreCase)) continue;
                    if (t.StartsWith("\u7528\u6CD5\uFF1A", StringComparison.Ordinal)) continue;  // 用法：
                    if (t.StartsWith("\u6CE8\uFF1A", StringComparison.Ordinal)) continue;        // 注：
                    if (pack.Description.Length > 0) pack.Description += "\n";
                    pack.Description += t;
                }
            }

            CfgDoc doc = CfgDoc.Parse(text == null ? "" : text, null);
            for (int i = 0; i < doc.Props.Count; i++)
                pack.Values[doc.Props[i].Key] = doc.Props[i].Value;
            return pack;
        }

        public void ApplyTo(CfgDoc doc)
        {
            Matched = 0;
            for (int i = 0; i < doc.Props.Count; i++)
            {
                PropItem p = doc.Props[i];
                double v;
                if (Values.TryGetValue(p.Key, out v)) { p.SetValue(v); Matched++; }
                else p.Value = p.Vanilla;   // preset file is a complete config
            }
            Changed = doc.ChangedCount;
        }
    }

    internal static class Num
    {
        public static string F(double v)
        {
            if (Math.Abs(v - Math.Round(v)) < 1e-9) return ((long)Math.Round(v)).ToString(CultureInfo.InvariantCulture);
            string s = v.ToString("0.###", CultureInfo.InvariantCulture);
            return s;
        }

        public static bool TryParse(string s, out double v)
        {
            return double.TryParse((s ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        }

        public static double Clamp(double v, double lo, double hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }
    }

    internal sealed class PropItem
    {
        public string Id;
        public string Prop;
        public string Label;
        public string Kind;          // unit | bld | zombie | attack | tech | other
        public string Indent;        // original leading whitespace
        public double Vanilla;
        public double Value;
        public int Decimals;
        public bool IsInt;
        public bool IsBool;
        public int LineIndex;
        public double RMin;
        public double RMax;
        public double Step = 1;      // 拖动/滚轮的最小步进
        public Card Owner;
        public Group Grp;

        public bool Changed
        {
            get { return Math.Abs(Value - Vanilla) > 1e-9; }
        }

        /// <summary>界面显示用的属性名（英文界面用英文表）</summary>
        public string DisplayLabel
        {
            get { return L.En ? CfgDoc.LabelOfEn(Prop) : Label; }
        }

        public string Key
        {
            get { return Id + "." + Prop; }
        }

        public string ValueText
        {
            get { return Fmt(Value); }
        }

        public string VanillaText
        {
            get { return Fmt(Vanilla); }
        }

        public string StepText
        {
            get
            {
                if (IsBool) return "开/关";
                return "步进 " + Num.F(Step);
            }
        }

        public string Fmt(double v)
        {
            if (IsBool) return v != 0 ? "True" : "False";
            return Num.F(v);
        }

        public double T
        {
            get
            {
                double span = RMax - RMin;
                if (span <= 0) return 0;
                return Num.Clamp((Value - RMin) / span, 0, 1);
            }
        }

        public void SetFromT(double t)
        {
            double v = RMin + (RMax - RMin) * Num.Clamp(t, 0, 1);
            SetValue(Snap(v));
        }

        /// 吸附到最近的步进档位（拖动/滚轮用）
        public double Snap(double v)
        {
            if (Step <= 0) return v;
            // 以 0 为基准吸附，数值才是 90/120/130 这种整数，而不是 91/121
            return Math.Round(v / Step) * Step;
        }

        /// 滚轮/方向键微调
        public void Nudge(int dir, int mult)
        {
            double v = Value + dir * Step * Math.Max(1, mult);
            SetValue(Snap(v));
            if (IsBool) Value = Value >= 0.5 ? 1 : 0;
        }

        public void SetValue(double v)
        {
            if (IsBool) v = v >= 0.5 ? 1 : 0;
            else if (IsInt) v = Math.Round(v);
            else v = Math.Round(v, Math.Max(Decimals, 1));
            Value = v;
        }
    }

    internal sealed class Group
    {
        public string Title;          // null = main property block
        public string GrpId;          // entity id of the group header (attack groups)
        public bool Attack;
        public List<PropItem> Items = new List<PropItem>();
    }

    internal sealed class Card
    {
        public string Title;
        public string Id;
        public string Kind;
        public string Note;
        public bool Expanded = true;
        public List<Group> Groups = new List<Group>();

        public Group Main
        {
            get
            {
                for (int i = 0; i < Groups.Count; i++)
                    if (Groups[i].Title == null) return Groups[i];
                Group g = new Group();
                Groups.Insert(0, g);
                return g;
            }
        }

        public IEnumerable<PropItem> All
        {
            get
            {
                for (int i = 0; i < Groups.Count; i++)
                    for (int j = 0; j < Groups[i].Items.Count; j++)
                        yield return Groups[i].Items[j];
            }
        }

        public int Count
        {
            get
            {
                int n = 0;
                foreach (PropItem p in All) n++;
                return n;
            }
        }

        public int ChangedCount
        {
            get
            {
                int n = 0;
                foreach (PropItem p in All) if (p.Changed) n++;
                return n;
            }
        }
    }

    internal sealed class SubBlock
    {
        public string Title;          // null = no sub heading
        public string Kind = "other";
        public int Num;

        static readonly string[][] SubNames = new string[][]
        {
            new string[] { "", "Regular units", "Advanced units", "Heroes" },
            new string[] { "", "Core", "Resource", "Defense", "Military", "Housing", "Wonders" }
        };

        public string DisplayTitle
        {
            get
            {
                if (!L.En || Title == null) return Title;
                int set = Kind == "unit" ? 0 : (Kind == "bld" ? 1 : -1);
                if (set < 0 || Num <= 0 || Num >= SubNames[set].Length) return Title;
                return Num + ". " + SubNames[set][Num];
            }
        }
        public List<Card> Cards = new List<Card>();
    }

    internal sealed class Section
    {
        public string Title;
        public string ShortTitle;
        public string Kind = "other";

        /// <summary>界面上显示的分类名（英文界面按 Kind 映射）</summary>
        public string DisplayTitle
        {
            get
            {
                if (!L.En) return ShortTitle;
                switch (Kind)
                {
                    case "unit": return "Units";
                    case "bld": return "Buildings";
                    case "zombie": return "Zombies";
                    case "attack": return "Other attacks";
                    case "tech": return "Research";
                    default: return ShortTitle;
                }
            }
        }
        public List<SubBlock> Blocks = new List<SubBlock>();

        public SubBlock Last
        {
            get
            {
                if (Blocks.Count == 0) Blocks.Add(new SubBlock());
                return Blocks[Blocks.Count - 1];
            }
        }

        public int Count
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Blocks.Count; i++)
                    for (int j = 0; j < Blocks[i].Cards.Count; j++)
                        n += Blocks[i].Cards[j].Count;
                return n;
            }
        }

        public int ChangedCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Blocks.Count; i++)
                    for (int j = 0; j < Blocks[i].Cards.Count; j++)
                        n += Blocks[i].Cards[j].ChangedCount;
                return n;
            }
        }
    }

    internal sealed class CfgDoc
    {
        public string SourcePath;
        public List<string> Lines = new List<string>();
        public List<Section> Sections = new List<Section>();
        public List<Card> Cards = new List<Card>();
        public List<PropItem> Props = new List<PropItem>();

        // 行号 -> 该行对应的属性项
        SortedDictionary<int, PropItem> byLine = new SortedDictionary<int, PropItem>();

        static readonly Dictionary<string, string> Labels = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            {"Life","生命"},{"Armor","护甲"},{"GoldCost","造价·金"},{"WoodCost","造价·能源"},
            {"StoneCost","造价·石料"},{"IronCost","造价·铁"},{"OilCost","造价·石油"},
            {"GoldGen","收支·金"},{"WoodGen","收支·能源"},{"StoneGen","收支·石料"},
            {"IronGen","收支·铁"},{"OilGen","收支·石油"},{"FoodSupply","产出·食物"},
            {"EnergySupply","产出·电"},{"EnergyNeeded","耗电"},{"WorkersNeeded","工人"},
            {"ResourcesStorage","仓储"},{"FoodNeeded","食物"},{"RunSpeed","移速"},
            {"WalkSpeed","行速"},{"GoldPerKill","击杀奖金"},{"Damage","伤害"},
            {"ActionRange","射程"},{"TimeAction","攻击间隔"},{"TimePreAction","前摇"},
            {"ResourceCollectionRadius","采集半径"},{"ResourceCollectionCellValue","每格系数"},
            {"ResourcesGenerationTimeFactor","产出周期"},{"WatchRange","视野"},
            {"WatchThroughOpaque","透视"},{"RangeBonus","射程加成"}
        };

        static readonly Dictionary<string, string> LabelsEn = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            {"Life","Life"},{"Armor","Armor"},{"GoldCost","Gold cost"},{"WoodCost","Wood cost"},
            {"StoneCost","Stone cost"},{"IronCost","Iron cost"},{"OilCost","Oil cost"},
            {"GoldGen","Gold income"},{"WoodGen","Wood income"},{"StoneGen","Stone income"},
            {"IronGen","Iron income"},{"OilGen","Oil income"},{"FoodSupply","Food supply"},
            {"EnergySupply","Power supply"},{"EnergyNeeded","Power use"},{"WorkersNeeded","Workers"},
            {"ResourcesStorage","Storage"},{"FoodNeeded","Food"},{"RunSpeed","Run speed"},
            {"WalkSpeed","Walk speed"},{"GoldPerKill","Gold per kill"},{"Damage","Damage"},
            {"ActionRange","Range"},{"TimeAction","Attack interval"},{"TimePreAction","Wind-up"},
            {"ResourceCollectionRadius","Harvest radius"},{"ResourceCollectionCellValue","Per-cell value"},
            {"ResourcesGenerationTimeFactor","Production time"},{"WatchRange","Sight range"},
            {"WatchThroughOpaque","See through walls"},{"RangeBonus","Range bonus"},
            {"MaxUnitsInside","Max units inside"}
        };

        public static string LabelOfEn(string prop)
        {
            string v;
            return LabelsEn.TryGetValue(prop, out v) ? v : prop;
        }

        static readonly HashSet<string> IntProps = new HashSet<string>(StringComparer.Ordinal)
        {
            "Life","GoldCost","WoodCost","StoneCost","IronCost","OilCost","Damage","TimeAction",
            "TimePreAction","GoldGen","WoodGen","StoneGen","IronGen","OilGen","WorkersNeeded",
            "EnergyNeeded","EnergySupply","FoodSupply","ResourcesStorage","GoldPerKill","FoodNeeded",
            "MaxUnitsInside"
        };

        static readonly HashSet<string> CostProps = new HashSet<string>(StringComparer.Ordinal)
        {
            "GoldCost","WoodCost","StoneCost","IronCost","OilCost"
        };

        static readonly HashSet<string> GenProps = new HashSet<string>(StringComparer.Ordinal)
        {
            "GoldGen","WoodGen","StoneGen","IronGen","OilGen"
        };

        public static string LabelOf(string prop)
        {
            string v;
            return Labels.TryGetValue(prop, out v) ? v : prop;
        }

        public static CfgDoc Load(string path)
        {
            string text = File.ReadAllText(path, Encoding.UTF8);
            CfgDoc d = Parse(text, path);
            return d;
        }

        public static CfgDoc Parse(string text, string sourcePath)
        {
            CfgDoc doc = new CfgDoc();
            doc.SourcePath = sourcePath;
            if (text == null) text = "";
            if (text.Length > 0 && text[0] == '\uFEFF') text = text.Substring(1);
            string[] raw = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            doc.Lines.AddRange(raw);

            Section sec = null;
            SubBlock sub = null;
            Card card = null;
            Group grp = null;
            string kind = "other";

            for (int i = 0; i < raw.Length; i++)
            {
                string line = raw[i];
                string t = line.Trim();
                if (t.Length == 0) continue;

                if (t[0] == '#' || t[0] == ';' || t.StartsWith("//"))
                {
                    string body = t.TrimStart('#', ';', '/').Trim();
                    if (body.Length == 0) continue;
                    if (body[0] == '\u2550' || body[0] == '\u2500' || body[0] == '-' || body[0] == '=') continue;

                    if (Regex.IsMatch(body, "^[一二三四五六七八九十]+、"))
                    {
                        sec = new Section();
                        sec.Title = body;
                        int cut = body.IndexOfAny(new char[] { '（', '(' });
                        sec.ShortTitle = (cut > 0 ? body.Substring(0, cut) : body).Trim();
                        kind = KindOfSection(sec.ShortTitle);
                        sec.Kind = kind;
                        doc.Sections.Add(sec);
                        sub = null; card = null; grp = null;
                        continue;
                    }
                    if (Regex.IsMatch(body, @"^\d+\.\s"))
                    {
                        if (sec == null) { sec = NewSection(doc, "其他"); kind = "other"; }
                        sub = new SubBlock();
                        sub.Title = body;
                        sub.Kind = sec.Kind;
                        System.Text.RegularExpressions.Match mm = Regex.Match(body, "^(\\d+)\\.");
                        if (mm.Success) { int nn; if (int.TryParse(mm.Groups[1].Value, out nn)) sub.Num = nn; }
                        sec.Blocks.Add(sub);
                        card = null; grp = null;
                        continue;
                    }
                    if (body[0] == '\u00B7')
                    {
                        if (sec == null) { sec = NewSection(doc, "其他"); kind = "other"; }
                        card = new Card();
                        string name = body.Substring(1).Trim();
                        card.Note = "";
                        int ni = name.IndexOf("※");
                        if (ni >= 0) { card.Note = name.Substring(ni).Trim(); name = name.Substring(0, ni).Trim(); }
                        string id;
                        card.Title = SplitTitle(name, out id);
                        card.Id = id;
                        card.Kind = kind;
                        if (sub == null) { sub = new SubBlock(); sec.Blocks.Add(sub); }
                        sub.Cards.Add(card);
                        doc.Cards.Add(card);
                        grp = null;
                        continue;
                    }
                    if (body.IndexOf('\u21B3') >= 0)
                    {
                        if (card == null) continue;
                        string name = body.Substring(body.IndexOf('\u21B3') + 1).Trim();
                        bool attack = name.StartsWith("攻击");
                        int ni = name.IndexOf("※");
                        if (ni >= 0) name = name.Substring(0, ni).Trim();
                        string gid;
                        string clean = SplitTitle(name, out gid);
                        grp = new Group();
                        grp.Title = clean;
                        grp.GrpId = gid;
                        grp.Attack = attack;
                        card.Groups.Add(grp);
                        continue;
                    }
                    continue;
                }

                // 属性行
                int eq = t.IndexOf('=');
                if (eq <= 0) continue;
                string left = t.Substring(0, eq).Trim();
                string right = t.Substring(eq + 1);
                if (left.Length > 0 && (left[left.Length - 1] == '*' || left[left.Length - 1] == '+')) continue;
                int dot = left.IndexOf('.');
                if (dot <= 0) continue;
                string eid = left.Substring(0, dot).Trim();
                string prop = left.Substring(dot + 1).Trim();
                if (eid.Length == 0 || prop.Length == 0) continue;

                string valText = right;
                string comment = "";
                int cutc = IndexOfComment(right);
                if (cutc >= 0) { valText = right.Substring(0, cutc); comment = right.Substring(cutc + 1).Trim(); }
                valText = valText.Trim();

                double val;
                bool isBool = false;
                if (string.Equals(valText, "true", StringComparison.OrdinalIgnoreCase)) { val = 1; isBool = true; }
                else if (string.Equals(valText, "false", StringComparison.OrdinalIgnoreCase)) { val = 0; isBool = true; }
                else if (!Num.TryParse(valText, out val)) continue;

                Group target = null;
                bool inGroup = grp != null && card != null &&
                    (grp.GrpId == null
                        ? string.Equals(card.Id, eid, StringComparison.OrdinalIgnoreCase)
                        : string.Equals(grp.GrpId, eid, StringComparison.OrdinalIgnoreCase));
                if (inGroup) { target = grp; }
                else if (card != null && string.Equals(card.Id, eid, StringComparison.OrdinalIgnoreCase)) { grp = null; }
                else
                {
                    Card c = FindCard(doc, eid);
                    if (c == null)
                    {
                        if (sec == null) { sec = NewSection(doc, "其他"); kind = "other"; }
                        c = new Card();
                        c.Id = eid;
                        c.Title = CfgDoc.LabelOf(prop) + "（" + eid + "）";
                        c.Kind = kind;
                        if (sub == null) { sub = new SubBlock(); sec.Blocks.Add(sub); }
                        sub.Cards.Add(c);
                        doc.Cards.Add(c);
                    }
                    card = c;
                    grp = null;
                }

                PropItem it = new PropItem();
                it.Id = eid;
                it.Prop = prop;
                it.Kind = (target != null && target.Attack) ? "attack" : card.Kind;
                it.LineIndex = i;
                it.Owner = card;
                it.Indent = line.Substring(0, line.Length - line.TrimStart().Length);
                it.IsInt = IntProps.Contains(prop) && !isBool;
                it.IsBool = isBool;

                string label, vanTxt;
                SplitComment(comment, prop, out label, out vanTxt);
                it.Label = label;
                double van;
                if (vanTxt != null && string.Equals(vanTxt, "true", StringComparison.OrdinalIgnoreCase)) it.Vanilla = 1;
                else if (vanTxt != null && string.Equals(vanTxt, "false", StringComparison.OrdinalIgnoreCase)) it.Vanilla = 0;
                else if (vanTxt != null && Num.TryParse(vanTxt, out van)) it.Vanilla = van;
                else it.Vanilla = val;
                it.Value = val;

                int dec = Math.Max(DecimalsOf(it.VanillaText), DecimalsOf(valText));
                it.Decimals = it.IsInt ? 0 : Math.Min(dec, 3);
                if (it.IsInt) it.Value = Math.Round(it.Value);
                it.Vanilla = Math.Round(it.Vanilla, 4);
                it.Value = Math.Round(it.Value, 4);

                Ranges.For(it);

                Group g = target != null ? target : card.Main;
                it.Grp = g;
                g.Items.Add(it);
                doc.Props.Add(it);
                doc.byLine[i] = it;
            }

            // 丢掉空分区（目录里那些同名条目）
            List<Section> keep = new List<Section>();
            for (int i = 0; i < doc.Sections.Count; i++)
            {
                Section s = doc.Sections[i];
                if (s.Count > 0) keep.Add(s);
            }
            doc.Sections = keep;
            return doc;
        }

        static Section NewSection(CfgDoc doc, string title)
        {
            Section s = new Section();
            s.Title = title;
            s.ShortTitle = title;
            doc.Sections.Add(s);
            return s;
        }

        static Card FindCard(CfgDoc doc, string eid)
        {
            for (int i = doc.Cards.Count - 1; i >= 0; i--)
                if (string.Equals(doc.Cards[i].Id, eid, StringComparison.OrdinalIgnoreCase)) return doc.Cards[i];
            return null;
        }

        static int IndexOfComment(string s)
        {
            for (int i = 0; i < s.Length; i++)
                if (s[i] == '#' || s[i] == ';') return i;
            return -1;
        }

        static string KindOfSection(string shortTitle)
        {
            if (shortTitle.IndexOf("僵尸", StringComparison.Ordinal) >= 0) return "zombie";
            if (shortTitle.IndexOf("攻击", StringComparison.Ordinal) >= 0) return "attack";
            if (shortTitle.IndexOf("单位", StringComparison.Ordinal) >= 0) return "unit";
            if (shortTitle.IndexOf("建筑", StringComparison.Ordinal) >= 0) return "bld";
            if (shortTitle.IndexOf("研究", StringComparison.Ordinal) >= 0) return "tech";
            return "other";
        }

        // "游侠（Ranger）" -> Title "游侠", Id "Ranger"
        static string SplitTitle(string name, out string id)
        {
            id = null;
            name = name.Trim();
            int a = name.LastIndexOf('（');
            int b = name.LastIndexOf('）');
            if (a > 0 && b > a)
            {
                string inner = name.Substring(a + 1, b - a - 1).Trim();
                if (Regex.IsMatch(inner, "^[A-Za-z0-9_]+$"))
                {
                    id = inner;
                    return name.Substring(0, a).Trim();
                }
            }
            int c1 = name.LastIndexOf('(');
            int c2 = name.LastIndexOf(')');
            if (c1 > 0 && c2 > c1)
            {
                string inner = name.Substring(c1 + 1, c2 - c1 - 1).Trim();
                if (Regex.IsMatch(inner, "^[A-Za-z0-9_]+$"))
                {
                    id = inner;
                    return name.Substring(0, c1).Trim();
                }
            }
            return name;
        }

        static void SplitComment(string comment, string prop, out string label, out string vanillaText)
        {
            label = null;
            vanillaText = null;
            if (comment == null || comment.Length == 0) { label = LabelOf(prop); return; }
            string c = comment;
            int bar = c.IndexOf('｜');
            if (bar < 0) bar = c.IndexOf('|');
            string left = bar >= 0 ? c.Substring(0, bar).Trim() : "";
            string right = bar >= 0 ? c.Substring(bar + 1) : c;
            Match m = Regex.Match(right, "(?:原版|vanilla)\\s*([-+]?[0-9]*\\.?[0-9]+)", RegexOptions.IgnoreCase);
            if (m.Success) vanillaText = m.Groups[1].Value;
            if (left.Length == 0)
            {
                string head = Regex.Replace(right, "(?:原版|vanilla).*$", "", RegexOptions.IgnoreCase).Trim();
                head = head.TrimEnd('★', '←', '改', '[', ']', ' ', '\t');
                head = head.Replace("[changed]", "").Trim();
                left = head;
            }
            label = left.Length > 0 ? left : LabelOf(prop);
        }

        static int DecimalsOf(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            int dot = s.IndexOf('.');
            if (dot < 0) return 0;
            int n = 0;
            for (int i = dot + 1; i < s.Length; i++)
            {
                if (char.IsDigit(s[i])) n++; else break;
            }
            return n;
        }

        public int ChangedCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Props.Count; i++) if (Props[i].Changed) n++;
                return n;
            }
        }

        public bool HasKey(string key)
        {
            for (int i = 0; i < Props.Count; i++)
                if (string.Equals(Props[i].Key, key, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        public string Render()
        {
            List<string> outLines = new List<string>(Lines.Count);
            for (int i = 0; i < Lines.Count; i++)
            {
                PropItem it;
                if (!byLine.TryGetValue(i, out it)) { outLines.Add(Lines[i]); continue; }
                outLines.Add(RenderProp(it));
            }
            return string.Join("\n", outLines.ToArray());
        }

        static string RenderProp(PropItem it)
        {
            string head = it.Indent + it.Id + "." + it.Prop + " = " + it.ValueText;
            head = head.PadRight(Math.Max(40, head.Length + 2));
            string tag = it.Label + "\uFF5C\u539F\u7248 " + it.VanillaText;
            if (it.Changed) tag += " \u2605";
            return head + "# " + tag;
        }

        public void Save(string path)
        {
            string text = Render();
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path, text, new UTF8Encoding(true));
            SourcePath = path;
        }

        public void ResetAll()
        {
            for (int i = 0; i < Props.Count; i++) Props[i].Value = Props[i].Vanilla;
        }

        public void ApplyPreset(PresetPack pack)
        {
            if (pack != null) pack.ApplyTo(this);
        }

    }

    internal static class Ranges
    {
        /// 把“范围/50”规整成 1/2/5×10^n 这种人一眼能接受的档位
        public static double NiceStep(double span, bool isInt, bool isBool)
        {
            if (isBool) return 1;
            if (span <= 0) return 1;
            double raw = span / 120.0;
            if (isInt)
            {
                double[] cand = new double[] { 1, 2, 5, 10, 20, 25, 50, 100, 200, 250, 500, 1000, 2000, 5000 };
                for (int i = 0; i < cand.Length; i++) if (raw <= cand[i]) return cand[i];
                return 10000;
            }
            double[] small = new double[] { 0.001, 0.002, 0.005, 0.01, 0.02, 0.05, 0.1, 0.2, 0.25, 0.5, 1, 2, 5, 10, 20, 50, 100 };
            for (int i = 0; i < small.Length; i++) if (raw <= small[i]) return small[i];
            return 200;
        }

        public static void For(PropItem p)
        {
            double v = p.Vanilla;
            string prop = p.Prop;
            double lo = 0, hi = 0;
            if (p.IsBool) { lo = 0; hi = 1; }
            else if (prop == "Armor") { lo = 0; hi = 1; }
            else if (prop == "WatchThroughOpaque") { lo = 0; hi = 1; }
            else if (prop == "Life") { lo = 1; hi = Math.Max(v * 6, v + 300); }
            else if (prop == "GoldCost" || prop == "WoodCost" || prop == "StoneCost" || prop == "IronCost" || prop == "OilCost")
            { lo = 0; hi = Math.Max(v * 4, 50); }
            else if (prop == "GoldGen" || prop == "WoodGen" || prop == "StoneGen" || prop == "IronGen" || prop == "OilGen")
            {
                if (v < 0) { lo = v * 5; hi = 0; } else { lo = 0; hi = Math.Max(v * 4, 50); }
            }
            else if (prop == "Damage") { lo = 0; hi = Math.Max(v * 5, 10); }
            else if (prop == "ActionRange") { lo = 0; hi = Math.Max(v * 4, 10); }
            else if (prop == "TimeAction" || prop == "TimePreAction") { lo = 0; hi = Math.Max(v * 3, 100); }
            else if (prop == "RunSpeed" || prop == "WalkSpeed") { lo = 0; hi = Math.Max(v * 3, 1); }
            else if (prop == "WatchRange") { lo = 0; hi = Math.Max(v * 3, 10); }
            else if (prop == "ResourceCollectionRadius" || prop == "ResourceCollectionCellValue") { lo = 0; hi = Math.Max(v * 4, 10); }
            else if (prop == "RangeBonus") { lo = 0; hi = Math.Max(v * 4, 5); }
            else if (prop == "MaxUnitsInside") { lo = 0; hi = Math.Max(v * 3, 6); }
            else { lo = 0; hi = Math.Max(v * 4, 100); }
            if (Math.Abs(hi - lo) < 1e-9) hi = lo + 1;
            p.RMin = lo;
            p.RMax = hi;
            p.Step = NiceStep(hi - lo, p.IsInt || p.IsBool, p.IsBool);
        }
    }
}
