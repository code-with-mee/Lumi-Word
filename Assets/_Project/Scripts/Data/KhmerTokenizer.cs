using System.Collections.Generic;
using System.Text;

namespace Lumi.Data
{
    /// <summary>
    /// Splits Khmer text into written clusters (D7): a base consonant or independent vowel,
    /// any subscripts (coeng U+17D2 + consonant), then dependent vowels and signs.
    /// Example: ក្រុម → "ក្រុ", "ម". Syllable tiles can be given by hand with '|' in the CSV.
    /// </summary>
    public static class KhmerTokenizer
    {
        const char Coeng = '្';

        public static bool IsKhmer(char c) => c >= 'ក' && c <= '៿' || c >= '᧠' && c <= '᧿';
        static bool IsBase(char c) => c >= 'ក' && c <= 'ឳ';            // consonants + independent vowels
        static bool IsConsonant(char c) => c >= 'ក' && c <= 'អ';
        static bool IsMark(char c) => c >= '឴' && c <= '៑' || c == '៓' || c == '៝'; // vowels & signs (not coeng)
        static bool IsIgnorable(char c) => c == '​' || c == '‌' || c == '‍' || c == ' ';

        public static bool ContainsKhmer(string s)
        {
            foreach (var c in s) if (IsKhmer(c)) return true;
            return false;
        }

        public static List<string> Split(string text)
        {
            var result = new List<string>();
            if (string.IsNullOrEmpty(text)) return result;
            var sb = new StringBuilder();
            int i = 0;
            while (i < text.Length)
            {
                var c = text[i];
                if (IsIgnorable(c)) { i++; continue; }
                sb.Clear();
                sb.Append(c);
                i++;
                if (IsBase(c))
                {
                    // subscripts
                    while (i + 1 < text.Length && text[i] == Coeng && IsConsonant(text[i + 1]))
                    {
                        sb.Append(text[i]).Append(text[i + 1]);
                        i += 2;
                    }
                    // dependent vowels / signs (may include another coeng after a vowel in rare spellings)
                    while (i < text.Length && (IsMark(text[i]) || text[i] == Coeng && i + 1 < text.Length && IsConsonant(text[i + 1])))
                    {
                        if (text[i] == Coeng) { sb.Append(text[i]).Append(text[i + 1]); i += 2; }
                        else { sb.Append(text[i]); i++; }
                    }
                }
                result.Add(sb.ToString());
            }
            return result;
        }
    }
}
