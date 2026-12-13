using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using Microsoft.Win32;

namespace TabBalanceUI
{
    internal static class AppPaths
    {
        public static string ExeDir
        {
            get { return Path.GetDirectoryName(Application2.ExePath); }
        }

        public static string LocalDir
        {
            get
            {
                string p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TABBalance");
                if (!Directory.Exists(p)) Directory.CreateDirectory(p);
                return p;
            }
        }

        public static string BackupDir
        {
            get
            {
                string p = Path.Combine(LocalDir, "backup");
                if (!Directory.Exists(p)) Directory.CreateDirectory(p);
                return p;
            }
        }

        public static string SettingsFile { get { return Path.Combine(LocalDir, "ui.settings"); } }
        public static string WorkCfg { get { return Path.Combine(LocalDir, "TABBalance.cfg"); } }
    }

    internal static class Application2
    {
        public static string ExePath
        {
            get
            {
                try { return Assembly.GetExecutingAssembly().Location; }
                catch { return Path.Combine(Environment.CurrentDirectory, "TabBalanceUI.exe"); }
            }
        }
    }

    internal sealed class Settings
    {
        public string GameDir = "";
        public string Lang = "auto";
        public string Preset = "custom";
        public int Width = 1180;
        public int Height = 800;

        public static Settings Load()
        {
            Settings s = new Settings();
            try
            {
                if (File.Exists(AppPaths.SettingsFile))
                {
                    foreach (string raw in File.ReadAllLines(AppPaths.SettingsFile, Encoding.UTF8))
                    {
                        int eq = raw.IndexOf('=');
                        if (eq <= 0) continue;
                        string k = raw.Substring(0, eq).Trim();
                        string v = raw.Substring(eq + 1).Trim();
                        if (k == "gameDir") s.GameDir = v;
                        else if (k == "lang") s.Lang = v;
                        else if (k == "preset") s.Preset = v;
                        else if (k == "width") { int n; if (int.TryParse(v, out n)) s.Width = n; }
                        else if (k == "height") { int n; if (int.TryParse(v, out n)) s.Height = n; }
                    }
                }
            }
            catch { }
            return s;
        }

        public void Save()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("gameDir=" + GameDir);
                sb.AppendLine("lang=" + Lang);
                sb.AppendLine("preset=" + Preset);
                sb.AppendLine("width=" + Width);
                sb.AppendLine("height=" + Height);
                File.WriteAllText(AppPaths.SettingsFile, sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
        }
    }

    internal static class GameFinder
    {
        public const string ExeName = "TheyAreBillions.exe";

        public static bool IsGameDir(string dir)
        {
            if (string.IsNullOrEmpty(dir)) return false;
            try { return File.Exists(Path.Combine(dir, ExeName)); }
            catch { return false; }
        }

        public static string Find(string hint)
        {
            if (IsGameDir(hint)) return hint;

            try
            {
                foreach (Process p in Process.GetProcessesByName("TheyAreBillions"))
                {
                    try
                    {
                        string path = p.MainModule.FileName;
                        if (!string.IsNullOrEmpty(path)) return Path.GetDirectoryName(path);
                    }
                    catch { }
                    finally { p.Dispose(); }
                }
            }
            catch { }

            List<string> roots = new List<string>();
            try
            {
                object sp = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null);
                if (sp is string && ((string)sp).Length > 0) roots.Add(((string)sp).Replace('/', '\\'));
                object sp64 = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath", null);
                if (sp64 is string && ((string)sp64).Length > 0) roots.Add((string)sp64);
            }
            catch { }

            roots.Add(@"C:\Program Files (x86)\Steam");
            roots.Add(@"D:\Steam");
            roots.Add(@"E:\Steam");

            List<string> libs = new List<string>();
            foreach (string r in roots)
            {
                libs.Add(r);
                try
                {
                    string vdf = Path.Combine(r, @"steamapps\libraryfolders.vdf");
                    if (File.Exists(vdf))
                    {
                        string txt = File.ReadAllText(vdf);
                        foreach (Match m in Regex.Matches(txt, "\"path\"\\s+\"([^\"]+)\""))
                            libs.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
                        foreach (Match m in Regex.Matches(txt, "\"\\d+\"\\s+\"([^\"]+)\""))
                        {
                            string v = m.Groups[1].Value.Replace(@"\\", @"\");
                            if (v.Length > 2 && v[1] == ':') libs.Add(v);
                        }
                    }
                }
                catch { }
            }

            libs.Add(@"E:\SteamLibrary");
            libs.Add(@"D:\SteamLibrary");
            libs.Add(@"F:\SteamLibrary");

            foreach (string lib in libs)
            {
                try
                {
                    string p = Path.Combine(lib, @"steamapps\common\They Are Billions");
                    if (IsGameDir(p)) return p;
                }
                catch { }
            }
            return null;
        }
    }

    internal static class Perm
    {
        public static bool IsDenied(Exception e)
        {
            for (Exception x = e; x != null; x = x.InnerException)
                if (x is UnauthorizedAccessException || x is System.Security.SecurityException) return true;
            return false;
        }

        public static string Hint
        {
            get
            {
                return L.S(
                    "写入被系统拒绝（拒绝访问）。\n\n" +
                    "请关闭本程序，右键 TabBalanceUI.exe →【以管理员身份运行】，再试一次。\n\n" +
                    "首次安装模组要往游戏目录写 dll / cfg / exe.config，受保护目录需要管理员权限；\n" +
                    "装好之后只是改数值，一般双击打开就够。\n\n" +
                    "详见同目录的《第一次启用请用管理员身份运行.txt》。",
                    "Windows denied the write (access denied).\n\n" +
                    "Close this program, right-click TabBalanceUI.exe → Run as administrator, then try again.\n\n" +
                    "Installing the mod writes dll / cfg / exe.config into the game folder, which needs admin rights\n" +
                    "when the game lives under Program Files. Once installed, plain editing is fine.\n\n" +
                    "See first-run-as-administrator.txt next to the exe.");
            }
        }
    }

    internal static class Portable
    {
        /// <summary>exe 直接放在游戏根目录（旁边就是 TheyAreBillions.exe）时走便携模式。</summary>
        public static bool IsGameFolder
        {
            get
            {
                try { return GameFinder.IsGameDir(AppPaths.ExeDir); }
                catch { return false; }
            }
        }

        /// <summary>游戏根目录（由界面在加载时设置），用于定位预设文件夹。</summary>
        public static string GameRoot = "";

        /// <summary>
        /// 预设文件夹：优先用游戏目录里的“预设文件夹”（官方那几份 cfg 就在那儿），
        /// 没有则退回 exe 同目录，保证随身带得走。
        /// </summary>
        public static string PresetDir
        {
            get
            {
                try
                {
                    if (!string.IsNullOrEmpty(GameRoot))
                    {
                        string g = System.IO.Path.Combine(GameRoot, "预设文件夹");
                        if (Directory.Exists(g)) return g;
                    }
                }
                catch { }
                return System.IO.Path.Combine(AppPaths.ExeDir, "预设文件夹");
            }
        }

        public static void EnsurePresetDir()
        {
            try { if (!Directory.Exists(PresetDir)) Directory.CreateDirectory(PresetDir); }
            catch { }
        }
    }

    internal static class Presets
    {
        /// <summary>
        /// 读取 build.ps1 嵌入的官方预设 cfg（不自己算数值）
        /// (dist\预设文件夹\TABBalance.cfg(...)) — we only mirror them.
        /// </summary>
        /// <summary>内置的官方预设（构建时嵌入）+ exe 同目录“预设文件夹”里的自建预设。</summary>
        public static List<PresetPack> Load()
        {
            List<PresetPack> list = new List<PresetPack>();

            Assembly asm = Assembly.GetExecutingAssembly();
            string[] names = asm.GetManifestResourceNames();
            List<string> pick = new List<string>();
            for (int i = 0; i < names.Length; i++)
                if (names[i].StartsWith("preset", StringComparison.OrdinalIgnoreCase)) pick.Add(names[i]);
            pick.Sort(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < pick.Count; i++)
            {
                try
                {
                    using (Stream s = asm.GetManifestResourceStream(pick[i]))
                    using (StreamReader r = new StreamReader(s, Encoding.UTF8, true))
                    {
                        PresetPack pack = PresetPack.Parse(r.ReadToEnd(), pick[i]);
                        pack.BuiltIn = true;
                        list.Add(pack);
                    }
                }
                catch { }
            }

            try
            {
                if (Directory.Exists(Portable.PresetDir))
                {
                    List<string> files = new List<string>();
                    foreach (string f in Directory.GetFiles(Portable.PresetDir))
                    {
                        // 兼容 "TABBalance.cfg(名字)" 这种扩展名不是 .cfg 的命名
                        if (f.IndexOf(".cfg", StringComparison.OrdinalIgnoreCase) < 0) continue;
                        files.Add(f);
                    }
                    files.Sort(StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < files.Count; i++)
                    {
                        try
                        {
                            PresetPack p = PresetPack.FromFile(files[i]);
                            p.BuiltIn = false;
                            list.Add(p);
                        }
                        catch { }
                    }
                }
            }
            catch { }

            return list;
        }

        /// <summary>把当前配置另存为自建预设，返回写出的完整路径。</summary>
        public static string SaveAs(string name, string cfgText)
        {
            Portable.EnsurePresetDir();
            string safe = name;
            char[] bad = System.IO.Path.GetInvalidFileNameChars();
            for (int i = 0; i < bad.Length; i++) safe = safe.Replace(bad[i], '_');
            safe = safe.Trim();
            if (safe.Length == 0) safe = "自定义";
            string path = System.IO.Path.Combine(Portable.PresetDir, "TABBalance.cfg(" + safe + ")");
            File.WriteAllText(path, cfgText, new UTF8Encoding(true));
            return path;
        }
    }

    internal static class Mod
    {
        public const string DllName = "TABBalanceMod.dll";
        public const string CfgName = "TABBalance.cfg";
        public const string ConfigName = "TheyAreBillions.exe.config";
        public const string LogName = "TABBalance.log";

        public static byte[] EmbeddedDll()
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("TABBalanceMod.dll"))
            {
                if (s == null) return null;
                byte[] buf = new byte[s.Length];
                s.Read(buf, 0, buf.Length);
                return buf;
            }
        }

        public static string EmbeddedCfg()
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("TABBalance.cfg"))
            {
                if (s == null) return null;
                using (StreamReader r = new StreamReader(s, Encoding.UTF8, true))
                    return r.ReadToEnd();
            }
        }

        public static string GameVersion(string dir)
        {
            try
            {
                string p = Path.Combine(dir, DllName);
                if (!File.Exists(p)) return null;
                return FileVersionInfo.GetVersionInfo(p).FileVersion;
            }
            catch { return null; }
        }

        public static bool ConfigInjected(string dir)
        {
            try
            {
                string p = Path.Combine(dir, ConfigName);
                if (!File.Exists(p)) return false;
                string t = File.ReadAllText(p);
                return t.IndexOf("TABBalanceMod", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            catch { return false; }
        }

        public static bool Installed(string dir)
        {
            if (!GameFinder.IsGameDir(dir)) return false;
            return File.Exists(Path.Combine(dir, DllName)) && ConfigInjected(dir);
        }

        public static bool GameRunning()
        {
            try
            {
                Process[] ps = Process.GetProcessesByName("TheyAreBillions");
                bool any = ps.Length > 0;
                for (int i = 0; i < ps.Length; i++) ps[i].Dispose();
                return any;
            }
            catch { return false; }
        }

        public static string Backup(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                string name = Path.GetFileName(path);
                string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
                string dst = Path.Combine(AppPaths.BackupDir, name + "." + stamp);
                File.Copy(path, dst, true);
                return dst;
            }
            catch { return null; }
        }

        public static void WriteConfig(string dir, string version)
        {
            string path = Path.Combine(dir, ConfigName);
            string original = Path.Combine(AppPaths.BackupDir, ConfigName + ".original");
            if (File.Exists(path) && !File.Exists(original))
            {
                try { File.Copy(path, original, true); } catch { }
            }

            XmlDocument doc = new XmlDocument();
            bool loaded = false;
            if (File.Exists(path))
            {
                try { doc.Load(path); loaded = true; }
                catch { loaded = false; }
            }
            if (!loaded)
            {
                doc.LoadXml("<?xml version=\"1.0\" encoding=\"utf-8\"?><configuration><startup><supportedRuntime version=\"v4.0\" sku=\".NETFramework,Version=v4.6\" /></startup><runtime></runtime></configuration>");
            }

            XmlElement root = doc.DocumentElement;
            if (root == null) throw new InvalidOperationException("配置文件格式无法识别");

            XmlNode startup = root.SelectSingleNode("startup");
            if (startup == null)
            {
                startup = doc.CreateElement("startup");
                root.AppendChild(startup);
            }

            XmlNode runtime = root.SelectSingleNode("runtime");
            if (runtime == null)
            {
                runtime = doc.CreateElement("runtime");
                root.AppendChild(runtime);
            }

            foreach (string key in new string[] { "appDomainManagerAssembly", "appDomainManagerType" })
            {
                XmlNodeList olds = runtime.SelectNodes(key);
                if (olds != null)
                    for (int i = olds.Count - 1; i >= 0; i--) runtime.RemoveChild(olds[i]);
            }

            XmlElement asm = doc.CreateElement("appDomainManagerAssembly");
            asm.SetAttribute("value", "TABBalanceMod, Version=" + version + ", Culture=neutral, PublicKeyToken=null");
            runtime.AppendChild(asm);

            XmlElement type = doc.CreateElement("appDomainManagerType");
            type.SetAttribute("value", "TABBalance.ModAppDomainManager");
            runtime.AppendChild(type);

            using (StreamWriter w = new StreamWriter(path, false, new UTF8Encoding(false)))
                doc.Save(w);
        }

        public static void ClearConfig(string dir)
        {
            string path = Path.Combine(dir, ConfigName);
            if (!File.Exists(path)) return;
            XmlDocument doc = new XmlDocument();
            try { doc.Load(path); } catch { return; }
            XmlNode runtime = doc.DocumentElement == null ? null : doc.DocumentElement.SelectSingleNode("runtime");
            if (runtime == null) return;
            foreach (string key in new string[] { "appDomainManagerAssembly", "appDomainManagerType" })
            {
                XmlNodeList olds = runtime.SelectNodes(key);
                if (olds != null)
                    for (int i = olds.Count - 1; i >= 0; i--) runtime.RemoveChild(olds[i]);
            }
            using (StreamWriter w = new StreamWriter(path, false, new UTF8Encoding(false)))
                doc.Save(w);
        }

        public static string Install(string dir, string cfgText, out string detail)
        {
            StringBuilder log = new StringBuilder();
            if (!GameFinder.IsGameDir(dir)) { detail = "目录里没有 " + GameFinder.ExeName; return null; }
            if (GameRunning()) { detail = "游戏正在运行，请先完全退出再安装"; return null; }

            byte[] dll = EmbeddedDll();
            if (dll == null) { detail = "内置模组文件缺失"; return null; }
            string dllPath = Path.Combine(dir, DllName);
            if (File.Exists(dllPath)) Backup(dllPath);
            File.WriteAllBytes(dllPath, dll);
            log.AppendLine("已写入 " + DllName);

            string ver = GameVersion(dir) ?? "1.2.0.0";
            Backup(Path.Combine(dir, ConfigName));
            WriteConfig(dir, ver);
            log.AppendLine("已注入 " + ConfigName);

            string cfgPath = Path.Combine(dir, CfgName);
            if (File.Exists(cfgPath)) Backup(cfgPath);
            File.WriteAllText(cfgPath, cfgText, new UTF8Encoding(true));
            log.AppendLine("已写入 " + CfgName + "（" + CountRules(cfgText) + " 条规则）");

            detail = log.ToString().TrimEnd();
            return cfgPath;
        }

        public static int CountRules(string cfgText)
        {
            int n = 0;
            string[] lines = (cfgText ?? "").Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string t = lines[i].Trim();
                if (t.Length == 0 || t[0] == '#' || t[0] == ';') continue;
                if (t.IndexOf('=') > 0) n++;
            }
            return n;
        }

        public static void Uninstall(string dir, bool removeCfg)
        {
            ClearConfig(dir);
            try { File.Delete(Path.Combine(dir, DllName)); } catch { }
            if (removeCfg)
            {
                Backup(Path.Combine(dir, CfgName));
                try { File.Delete(Path.Combine(dir, CfgName)); } catch { }
            }
        }

        public static string RestoreOriginalConfig(string dir)
        {
            string original = Path.Combine(AppPaths.BackupDir, ConfigName + ".original");
            if (!File.Exists(original)) return null;
            string path = Path.Combine(dir, ConfigName);
            Backup(path);
            File.Copy(original, path, true);
            return original;
        }
    }
}
