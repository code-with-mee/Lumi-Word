using System.Collections.Generic;
using System.IO;
using System.Linq;
using Lumi.Data;
using UnityEditor;
using UnityEngine;

namespace Lumi.Editor
{
    /// <summary>
    /// Builds one WordPack asset per language from Data/Words/&lt;lang&gt;/*.csv and refreshes
    /// Resources/WordDatabase (F-H2). Runs from the Lumi menu and automatically when a CSV changes.
    /// </summary>
    public static class WordPackImporter
    {
        public const string WordsDir = "Assets/_Project/Data/Words";
        public const string DatabasePath = "Assets/_Project/Resources/WordDatabase.asset";
        static readonly string[] Languages = { "en", "fr", "es", "km" };

        [MenuItem("Lumi/Import Word Packs")]
        public static void ImportAllMenu() => Debug.Log(ImportAll());

        public static string ImportAll()
        {
            var db = AssetDatabase.LoadAssetAtPath<WordDatabase>(DatabasePath);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<WordDatabase>();
                AssetDatabase.CreateAsset(db, DatabasePath);
            }
            db.packs.Clear();
            var report = new List<string>();
            int totalErrors = 0;
            foreach (var lang in Languages)
            {
                var dir = $"{WordsDir}/{lang}";
                if (!Directory.Exists(dir)) continue;
                var csvs = Directory.GetFiles(dir, "*.csv").OrderBy(f => f).ToArray();
                if (csvs.Length == 0) continue;
                var words = new List<WordEntry>();
                var errors = new List<string>();
                foreach (var f in csvs) words.AddRange(WordCsv.Parse(lang, File.ReadAllText(f), errors));
                words = words.OrderBy(w => w.rank).ThenBy(w => w.id).ToList();
                errors.AddRange(WordValidator.Validate(words, lang));
                var packPath = $"{WordsDir}/WordPack_{lang}.asset";
                var pack = AssetDatabase.LoadAssetAtPath<WordPack>(packPath);
                if (pack == null) { pack = ScriptableObject.CreateInstance<WordPack>(); AssetDatabase.CreateAsset(pack, packPath); }
                pack.language = lang;
                pack.words = words;
                pack.source = string.Join(", ", csvs.Select(Path.GetFileName));
                EditorUtility.SetDirty(pack);
                db.packs.Add(pack);
                foreach (var e in errors) Debug.LogWarning($"[Lumi words:{lang}] {e}");
                totalErrors += errors.Count;
                report.Add($"{lang}: {words.Count} words, {errors.Count} problems");
            }
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            return "[Lumi] Word packs imported — " + string.Join(" · ", report) + (totalErrors > 0 ? " (see warnings)" : "");
        }

        [MenuItem("Lumi/Validate Word Packs")]
        public static void ValidateMenu()
        {
            var db = AssetDatabase.LoadAssetAtPath<WordDatabase>(DatabasePath);
            if (db == null) { Debug.LogWarning("[Lumi] No WordDatabase yet. Run Lumi > Import Word Packs."); return; }
            foreach (var p in db.packs.Where(p => p != null))
            {
                var errors = WordValidator.Validate(p.words, p.language);
                foreach (var e in errors) Debug.LogWarning($"[Lumi words:{p.language}] {e}");
                Debug.Log($"[Lumi] {p.language}: {p.words.Count} words, {errors.Count} problems");
            }
        }
    }

    sealed class WordCsvWatcher : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            bool Touches(string[] paths) => paths.Any(p => p.StartsWith(WordPackImporter.WordsDir) && p.EndsWith(".csv"));
            if (Touches(imported) || Touches(deleted) || Touches(moved))
                EditorApplication.delayCall += () => Debug.Log(WordPackImporter.ImportAll());
        }
    }
}
