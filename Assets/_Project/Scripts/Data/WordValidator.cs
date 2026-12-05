using System.Collections.Generic;
using System.Linq;

namespace Lumi.Data
{
    /// <summary>Content checks run by the importer and the Lumi menu (F-H3).</summary>
    public static class WordValidator
    {
        public static List<string> Validate(IReadOnlyList<WordEntry> words, string lang)
        {
            var errors = new List<string>();
            var seenIds = new HashSet<string>();
            var seenAnswers = new HashSet<string>();
            bool km = TileSplitter.IsKhmer(lang);
            foreach (var w in words)
            {
                string at = $"[{w.id}] {w.answer}";
                if (string.IsNullOrWhiteSpace(w.id)) errors.Add($"{at}: missing id");
                else if (!seenIds.Add(w.id)) errors.Add($"{at}: duplicate id");
                if (!seenAnswers.Add(w.answer)) errors.Add($"{at}: duplicate answer");
                if (string.IsNullOrWhiteSpace(w.clue)) errors.Add($"{at}: empty clue");
                if (w.rank < 1 || w.rank > 8) errors.Add($"{at}: rank must be 1–8");
                int n = w.tiles.Count;
                if (km)
                {
                    if (n < 1 || n > 5) errors.Add($"{at}: Khmer answers need 1–5 tiles (has {n})");
                    if (string.Concat(w.tiles) != w.answer.Replace("​", "")) errors.Add($"{at}: tiles don't join back into the answer");
                    if (w.tiles.Any(t => !KhmerTokenizer.ContainsKhmer(t))) errors.Add($"{at}: non-Khmer tile");
                }
                else
                {
                    if (n < 3 || n > 10) errors.Add($"{at}: answer must be 3–10 letters (has {n})");
                    if (w.tiles.Any(t => t.Length != 1 || !char.IsLetter(t[0]))) errors.Add($"{at}: only letters allowed");
                }
            }
            return errors;
        }
    }
}
