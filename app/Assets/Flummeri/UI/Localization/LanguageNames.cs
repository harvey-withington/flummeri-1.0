using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Flummeri.UI.Localization
{
    /// <summary>A language's name for an ISO 639 code as Jellyfin keeps them ("eng", "ger", or "en").</summary>
    public static class LanguageNames
    {
        // Jellyfin uses the bibliographic ISO 639-2 codes; .NET knows the terminology ones.
        private static readonly Dictionary<string, string> Terminology = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["alb"] = "sqi", ["arm"] = "hye", ["baq"] = "eus", ["bur"] = "mya", ["chi"] = "zho", ["cze"] = "ces",
            ["dut"] = "nld", ["fre"] = "fra", ["geo"] = "kat", ["ger"] = "deu", ["gre"] = "ell", ["ice"] = "isl",
            ["mac"] = "mkd", ["may"] = "msa", ["per"] = "fas", ["rum"] = "ron", ["slo"] = "slk", ["tib"] = "bod",
            ["wel"] = "cym",
        };

        /// <summary>The language's name, or the code itself for one no culture knows.</summary>
        public static string For(string code)
        {
            var known = Terminology.TryGetValue(code, out var terminology) ? terminology : code;
            var culture = CultureInfo.GetCultures(CultureTypes.NeutralCultures).FirstOrDefault(c =>
                string.Equals(c.ThreeLetterISOLanguageName, known, StringComparison.OrdinalIgnoreCase)
                || string.Equals(c.TwoLetterISOLanguageName, known, StringComparison.OrdinalIgnoreCase));
            return culture?.DisplayName ?? code;
        }
    }
}
