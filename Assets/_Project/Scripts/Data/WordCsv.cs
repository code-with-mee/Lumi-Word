using System.Collections.Generic;
using System.Text;

namespace Lumi.Data
{
    /// <summary>
    /// Parses word CSV files: id,rank,answer,clue,fact[,tiles]. Quoted fields may contain commas and "" escapes.
    /// </summary>
    public static class WordCsv
    {
        public static List<WordEntry> Parse(string lang, string csv, List<string> errors = null)
        {
            var list = new List<WordEntry>();
            var rows = ReadRows(csv);
            for (int r = 0; r < rows.Count; r++)
            {
                var f = rows[r];
                if (f.Count == 0 || f.Count == 1 && string.IsNullOrWhiteSpace(f[0])) continue;
                if (r == 0 && f[0].Trim().ToLowerInvariant() == "id") continue; // header
                if (f.Count < 4) { errors?.Add($"Line {r + 1}: expected at least 4 columns, got {f.Count}"); continue; }
                int.TryParse(f[1].Trim(), out var rank);
                var answer = f[2].Trim();
                var manual = f.Count > 5 ? f[5] : null;
                var e = new WordEntry
                {
                    id = f[0].Trim(), lang = lang, rank = rank, answer = answer,
                    clue = f[3].Trim(), fact = f.Count > 4 ? f[4].Trim() : "",
                    tiles = TileSplitter.Split(lang, answer, manual),
                };
                if (lang != "km") e.answer = string.Concat(e.tiles);
                list.Add(e);
            }
            return list;
        }

        static List<List<string>> ReadRows(string text)
        {
            var rows = new List<List<string>>();
            var row = new List<string>();
            var sb = new StringBuilder();
            bool quoted = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (quoted)
                {
                    if (c == '"' && i + 1 < text.Length && text[i + 1] == '"') { sb.Append('"'); i++; }
                    else if (c == '"') quoted = false;
                    else sb.Append(c);
                }
                else if (c == '"') quoted = true;
                else if (c == ',') { row.Add(sb.ToString()); sb.Clear(); }
                else if (c == '\n' || c == '\r')
                {
                    if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                    row.Add(sb.ToString()); sb.Clear(); rows.Add(row); row = new List<string>();
                }
                else if (c != '﻿') sb.Append(c);
            }
            if (sb.Length > 0 || row.Count > 0) { row.Add(sb.ToString()); rows.Add(row); }
            return rows;
        }
    }
}
