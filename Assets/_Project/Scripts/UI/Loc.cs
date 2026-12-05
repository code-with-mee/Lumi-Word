using System;
using System.Collections.Generic;
using System.Globalization;
using Lumi.Core;
using Lumi.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumi.UI
{
    /// <summary>
    /// UI localisation (F-L1 / F-L2). The UI language follows PlayerData.language (the word-pack language).
    /// English source strings are the keys: <c>Loc.T("Next word")</c> returns the translation for the current
    /// language, or the English text when there is none. Format strings: <c>Loc.F("Word {0}", n)</c>.
    /// Tables come from Resources/Loc/strings.json ({ "entries": [ { "en", "fr", "es", "km" } ] }), loaded on first use.
    /// <c>Loc.Apply(root)</c> translates every Label / Button under a root whose text is an English source string,
    /// and switches the Khmer font on (class <c>km-font</c>) when the language is Khmer.
    /// </summary>
    public static class Loc
    {
        public const string ResourcePath = "Loc/strings";
        public const string KhmerFontClass = "km-font";

        [Serializable] sealed class Entry { public string en = "", fr = "", es = "", km = ""; }
        [Serializable] sealed class Table { public List<Entry> entries = new(); }

        /// <summary>Remembers the English source of a text element translated by Apply (kept in userData).</summary>
        sealed class Tag { public string en, shown; }

        static Dictionary<string, Entry> _table;
        static readonly Dictionary<string, NumberFormatInfo> Formats = new();

        /// <summary>Forces a language (tests, previews). Null = follow PlayerData.language.</summary>
        public static string LanguageOverride;

        /// <summary>Current UI language code: "en", "fr", "es" or "km".</summary>
        public static string Language
        {
            get
            {
                if (!string.IsNullOrEmpty(LanguageOverride)) return LanguageOverride;
                return Services.TryGet<SaveService>(out var save) && save.Data != null && !string.IsNullOrEmpty(save.Data.language)
                    ? save.Data.language
                    : "en";
            }
        }

        public static bool IsKhmer => Language == "km";

        /// <summary>Number of source strings loaded (loads the table if needed).</summary>
        public static int Count { get { EnsureLoaded(); return _table.Count; } }

        /// <summary>Replaces the tables with this JSON (tests). Pass null to reload from Resources on next use.</summary>
        public static void LoadJson(string json)
        {
            if (json == null) { _table = null; return; }
            _table = Parse(json);
        }

        /// <summary>Drops the tables so the next call reloads Resources/Loc/strings.json.</summary>
        public static void Reload() => _table = null;

        static void EnsureLoaded()
        {
            if (_table != null) return;
            var asset = Resources.Load<TextAsset>(ResourcePath);
            if (asset == null)
            {
                Debug.LogWarning("[Lumi] Resources/" + ResourcePath + ".json missing: UI stays in English.");
                _table = new Dictionary<string, Entry>();
                return;
            }
            _table = Parse(asset.text);
        }

        static Dictionary<string, Entry> Parse(string json)
        {
            var map = new Dictionary<string, Entry>(StringComparer.Ordinal);
            Table t = null;
            try { t = JsonUtility.FromJson<Table>(json); }
            catch (Exception e) { Debug.LogWarning("[Lumi] Loc table is not valid JSON: " + e.Message); }
            if (t?.entries == null) return map;
            foreach (var e in t.entries)
                if (e != null && !string.IsNullOrEmpty(e.en)) map[e.en] = e;
            return map;
        }

        /// <summary>True when this English text is a source string in the table.</summary>
        public static bool Has(string english)
        {
            if (string.IsNullOrEmpty(english)) return false;
            EnsureLoaded();
            return _table.ContainsKey(english);
        }

        /// <summary>Translation of <paramref name="english"/> for the current language (English when missing).</summary>
        public static string T(string english) => T(english, Language);

        public static string T(string english, string lang)
        {
            if (string.IsNullOrEmpty(english)) return english ?? "";
            EnsureLoaded();
            if (!_table.TryGetValue(english, out var e)) return english;
            string s = lang switch { "fr" => e.fr, "es" => e.es, "km" => e.km, _ => e.en };
            return string.IsNullOrEmpty(s) ? english : s;
        }

        /// <summary>Translated format string, e.g. <c>Loc.F("Word {0} of {1}", a, b)</c>. Numbers use the language's separators.</summary>
        public static string F(string englishFormat, params object[] args)
        {
            string lang = Language;
            string fmt = T(englishFormat, lang);
            try { return string.Format(FormatFor(lang), fmt, args); }
            catch (FormatException)
            {
                // a broken translation must never break the screen: fall back to the English format
                try { return string.Format(FormatFor("en"), englishFormat, args); }
                catch (FormatException) { return englishFormat; }
            }
        }

        /// <summary>Translated rank name (Ranks lives in Lumi.Gameplay, which cannot see Loc).</summary>
        public static string Rank(int rank) => T(Ranks.Name(rank));

        /// <summary>Short translated countdown ("3d 4h", "5h 07m", "2m 09s", "8s", "now"); same rules as DailyGiftService.FormatCountdown.</summary>
        public static string Countdown(TimeSpan t)
        {
            if (t <= TimeSpan.Zero) return T("now");
            int h = (int)t.TotalHours;
            if (h >= 24) return F("{0}d {1}h", h / 24, h % 24);
            if (h > 0) return F("{0}h {1:00}m", h, t.Minutes);
            if (t.Minutes > 0) return F("{0}m {1:00}s", t.Minutes, t.Seconds);
            return F("{0}s", Math.Max(1, t.Seconds));
        }

        /// <summary>
        /// Number formatting per language. Invariant digits and patterns with a custom group separator only,
        /// so every glyph exists in Nunito / Baloo 2 / Noto Sans Khmer (no narrow no-break space).
        /// </summary>
        static IFormatProvider FormatFor(string lang)
        {
            if (Formats.TryGetValue(lang, out var nfi)) return nfi;
            nfi = (NumberFormatInfo)NumberFormatInfo.InvariantInfo.Clone();
            switch (lang)
            {
                case "fr": nfi.NumberGroupSeparator = " "; nfi.NumberDecimalSeparator = ","; break;
                case "es": nfi.NumberGroupSeparator = "."; nfi.NumberDecimalSeparator = ","; break;
            }
            Formats[lang] = nfi;
            return nfi;
        }

        /// <summary>
        /// Translates every TextElement (Label, Button...) under <paramref name="root"/> whose text is an English source
        /// string, and keeps the English source in userData so calling Apply again after a language switch works.
        /// Adds / removes the <c>km-font</c> class on root. Call once in OnEnable after the UI is built (and again after
        /// Settings changes the language). Texts set from C# must use T / F themselves.
        /// </summary>
        public static void Apply(VisualElement root)
        {
            if (root == null) return;
            string lang = Language;
            root.EnableInClassList(KhmerFontClass, lang == "km");
            root.Query<TextElement>().ForEach(te =>
            {
                string text = te.text;
                string source = null;
                if (te.userData is Tag tag)
                {
                    if (text == tag.shown) source = tag.en;              // untouched since the last Apply
                    else if (Has(text)) { tag.en = text; source = text; } // code put a new English source here
                    if (source == null) return;                          // code set a dynamic / already-translated text
                    tag.shown = T(source, lang);
                    te.text = tag.shown;
                    return;
                }
                if (te.userData != null || !Has(text)) return;          // userData owned by someone else, or not a key
                var t = new Tag { en = text, shown = T(text, lang) };
                te.userData = t;
                te.text = t.shown;
            });
        }
    }
}
