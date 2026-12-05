using System.Collections.Generic;
using UnityEngine;

namespace Lumi.Data
{
    /// <summary>All words for one language, generated from CSV by the importer (F-H2).</summary>
    [CreateAssetMenu(menuName = "Lumi/Word Pack", fileName = "WordPack")]
    public sealed class WordPack : ScriptableObject
    {
        public string language = "en";
        [Tooltip("Where the words came from and their licence (F-H5).")]
        public string source = "";
        public List<WordEntry> words = new();

        public WordEntry Get(int index) => index >= 0 && index < words.Count ? words[index] : null;
        public WordEntry Find(string id) => words.Find(w => w.id == id);
        public int IndexOf(string id) => words.FindIndex(w => w.id == id);
    }
}
