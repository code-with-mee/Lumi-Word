using Lumi.Core;
using Lumi.Data;

namespace Lumi.Gameplay
{
    /// <summary>Which word the player is on, per language (simple linear order for now; ranks in Phase 5).</summary>
    public sealed class WordProgress
    {
        readonly PlayerData _data;
        readonly WordDatabase _db;

        public WordProgress(PlayerData data, WordDatabase db) { _data = data; _db = db; }

        public WordPack Pack => _db != null ? _db.GetPack(_data.language) : null;
        public LanguageProgress Progress => _data.GetProgress(_data.language);
        public int TotalWords => Pack != null ? Pack.words.Count : 0;
        public bool Finished => Pack == null || Progress.solved >= TotalWords;

        /// <summary>The word to play now (the in-progress one, else the next unsolved).</summary>
        public WordEntry CurrentWord => Finished ? null : Pack.Get(Progress.solved);

        public void MarkSolved()
        {
            Progress.solved++;
            Progress.current.Clear();
        }
    }
}
