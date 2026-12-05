using System.Collections.Generic;
using UnityEngine;

namespace Lumi.Data
{
    /// <summary>Index of every word pack. Lives in Resources so any scene can load it.</summary>
    [CreateAssetMenu(menuName = "Lumi/Word Database", fileName = "WordDatabase")]
    public sealed class WordDatabase : ScriptableObject
    {
        public List<WordPack> packs = new();

        public WordPack GetPack(string language) => packs.Find(p => p != null && p.language == language);

        public static WordDatabase LoadDefault() => Resources.Load<WordDatabase>("WordDatabase");
    }
}
