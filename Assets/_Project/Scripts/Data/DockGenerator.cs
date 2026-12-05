using System;
using System.Collections.Generic;
using System.Linq;

namespace Lumi.Data
{
    /// <summary>
    /// Builds the letter dock: the answer's tiles plus distractors, shuffled (F-A3, F-H4).
    /// Every answer tile is always present, so the word can always be spelled.
    /// </summary>
    public static class DockGenerator
    {
        // Letters ordered by how common they are, weighted picks favour the front.
        static readonly Dictionary<string, string> Frequency = new()
        {
            ["en"] = "ETAOINSHRDLCUMWFGYPBVKJXQZ",
            ["fr"] = "ESAITNRULODCPMVQFBGHJXYZK"   /* answers drop accents (crossword rule) */,
            ["es"] = "EAOSRNIDLCTUMPBGVYQHFZJÑXKW",
        };

        public static List<string> Build(WordEntry word, int dockSize, int minDistractors, Random rng, IReadOnlyList<WordEntry> pool = null)
        {
            var tiles = new List<string>(word.tiles);
            int distractorCount = Math.Max(minDistractors, dockSize - tiles.Count);
            tiles.AddRange(TileSplitter.IsKhmer(word.lang)
                ? KhmerDistractors(word, distractorCount, rng, pool)
                : LetterDistractors(word, distractorCount, rng));
            Shuffle(tiles, rng);
            return tiles;
        }

        static IEnumerable<string> LetterDistractors(WordEntry word, int count, Random rng)
        {
            var freq = Frequency.TryGetValue(word.lang, out var f) ? f : Frequency["en"];
            var result = new List<string>();
            var answerSet = new HashSet<string>(word.tiles);
            int guard = 0;
            while (result.Count < count && guard++ < 500)
            {
                // Bias toward common letters: square the random number.
                double r = rng.NextDouble();
                int idx = (int)(r * r * freq.Length);
                var letter = freq[Math.Min(idx, freq.Length - 1)].ToString();
                // Prefer letters not in the answer, and avoid more than 2 copies of the same distractor.
                if (answerSet.Contains(letter) && rng.NextDouble() < 0.7) continue;
                if (result.Count(x => x == letter) >= 2) continue;
                result.Add(letter);
            }
            return result;
        }

        static IEnumerable<string> KhmerDistractors(WordEntry word, int count, Random rng, IReadOnlyList<WordEntry> pool)
        {
            var candidates = (pool ?? Array.Empty<WordEntry>())
                .Where(w => w != null && w.id != word.id)
                .SelectMany(w => w.tiles)
                .Where(t => !word.tiles.Contains(t))
                .Distinct().ToList();
            if (candidates.Count == 0) candidates = new List<string> { "ក", "ខ", "គ", "ង", "ច", "ជ", "ញ", "ត", "ន", "ប", "ម", "យ", "រ", "ល", "ស", "ហ" };
            Shuffle(candidates, rng);
            return candidates.Take(count);
        }

        public static void Shuffle<T>(IList<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        /// <summary>True if the answer can be spelled from the dock (multiset check).</summary>
        public static bool CanSpell(IReadOnlyList<string> answerTiles, IReadOnlyList<string> dock)
        {
            var counts = dock.GroupBy(t => t).ToDictionary(g => g.Key, g => g.Count());
            foreach (var t in answerTiles)
            {
                if (!counts.TryGetValue(t, out var n) || n == 0) return false;
                counts[t] = n - 1;
            }
            return true;
        }
    }
}
