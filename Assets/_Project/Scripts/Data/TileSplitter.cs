using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Lumi.Data
{
    /// <summary>Turns an answer into tiles for any language.</summary>
    public static class TileSplitter
    {
        public static bool IsKhmer(string lang) => lang == "km";

        /// <param name="manualTiles">Optional '|' separated tiles from the CSV (used for Khmer syllables).</param>
        public static List<string> Split(string lang, string answer, string manualTiles = null)
        {
            if (!string.IsNullOrWhiteSpace(manualTiles))
                return manualTiles.Split('|').Select(t => t.Trim()).Where(t => t.Length > 0).ToList();
            if (IsKhmer(lang)) return KhmerTokenizer.Split(answer);
            return answer.Trim().ToUpper(CultureInfo.GetCultureInfo(lang == "fr" ? "fr-FR" : lang == "es" ? "es-ES" : "en-US"))
                         .Where(char.IsLetter).Select(c => c.ToString()).ToList();
        }
    }
}
