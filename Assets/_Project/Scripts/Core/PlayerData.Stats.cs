using System;
using System.Collections.Generic;

namespace Lumi.Core
{
    /// <summary>Personal stats (F-F3) and claimed achievements (F-F2). Saved with the rest of PlayerData.</summary>
    public sealed partial class PlayerData
    {
        public PlayerStats stats = new();
    }

    /// <summary>
    /// Plain save data, updated only by Lumi.Gameplay.StatsService (counters) and AchievementService (claimed).
    /// JsonUtility rules: public fields with defaults, lists instead of dictionaries.
    /// </summary>
    [Serializable]
    public sealed class PlayerStats
    {
        /// <summary>True once counters were seeded from an older save's LanguageProgress (one time).</summary>
        public bool seeded;

        public int wordsSolved;
        public int solvedNoHints;
        public List<LanguageCount> solvedByLanguage = new();

        /// <summary>Words solved in a row without hints (uncapped; same reset rules as PlayerData.streak).</summary>
        public int currentRun;
        public int bestStreak;

        public int hintsReveal;
        public int hintsClear;
        public int hintsSolve;
        public int wrongAnswers;

        public int ranksCompleted;
        public int highestRank;

        public int daysPlayed;
        public int dailyStreak;
        public int longestDailyStreak;
        public string lastPlayedDate = "";      // local yyyy-MM-dd

        public List<string> claimed = new();    // achievement ids whose reward was granted

        public int HintsUsedTotal() => hintsReveal + hintsClear + hintsSolve;

        public int SolvedIn(string lang)
        {
            var c = solvedByLanguage.Find(x => x.language == lang);
            return c != null ? c.count : 0;
        }

        public LanguageCount GetLanguage(string lang)
        {
            var c = solvedByLanguage.Find(x => x.language == lang);
            if (c == null) { c = new LanguageCount { language = lang }; solvedByLanguage.Add(c); }
            return c;
        }
    }

    [Serializable]
    public sealed class LanguageCount
    {
        public string language;
        public int count;
    }
}
