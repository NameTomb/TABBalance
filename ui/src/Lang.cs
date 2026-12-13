using System;
using System.Collections.Generic;
using System.Globalization;

namespace TabBalanceUI
{
    /// <summary>
    /// 极简双语：每个可见字符串就地写成 S("中文", "English")，
    /// 不建资源表，改一处不用同步两处。
    /// </summary>
    internal static class L
    {
        public static bool En;

        /// <summary>按系统语言自动选；settings 里写 lang=en/zh 可强制覆盖。</summary>
        public static void Init(string forced)
        {
            if (!string.IsNullOrEmpty(forced))
            {
                En = forced.StartsWith("en", StringComparison.OrdinalIgnoreCase);
                return;
            }
            try
            {
                string n = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
                En = !string.Equals(n, "zh", StringComparison.OrdinalIgnoreCase);
            }
            catch { En = false; }
        }

        public static string S(string zh, string en)
        {
            return En ? en : zh;
        }
    }
}
