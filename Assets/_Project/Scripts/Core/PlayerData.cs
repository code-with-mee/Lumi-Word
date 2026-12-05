using System;
using System.Collections.Generic;

namespace Lumi.Core
{
    /// <summary>Everything saved for the player (Docs/TECH_SPEC.md §6). Plain serializable data, no logic.</summary>
    [Serializable]
    public sealed partial class PlayerData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public string language = "en";
        public string theme = "daybreak";          // D23: the light theme is the default
        public int sparks;
        public int streak;
        public HintState hints = new();
        public List<LanguageProgress> progress = new();
        public Settings settings = new();
        public Flags flags = new();

        public LanguageProgress GetProgress(string lang)
        {
            var p = progress.Find(x => x.language == lang);
            if (p == null) { p = new LanguageProgress { language = lang }; progress.Add(p); }
            return p;
        }
    }

    [Serializable]
    public sealed class LanguageProgress
    {
        public string language;
        public int solved;
        public CurrentWord current = new();
    }

    /// <summary>The word in progress, so a player can leave and come back (F-A10).</summary>
    [Serializable]
    public sealed class CurrentWord
    {
        public string wordId = "";
        public List<string> dock = new();       // tile text, in dock order
        public List<int> slots = new();         // dock index per slot, -1 = empty
        public List<int> hinted = new();        // slot indexes filled by hints (locked)
        public List<int> removed = new();      // dock indexes taken away by "Clear wrong letters"
        public bool clearedWrong;
        public int hintsUsed;

        public bool IsActive => !string.IsNullOrEmpty(wordId) && dock.Count > 0;
        public void Clear() { wordId = ""; dock.Clear(); slots.Clear(); hinted.Clear(); removed.Clear(); clearedWrong = false; hintsUsed = 0; }
    }

    [Serializable]
    public sealed partial class HintState
    {
        public int freeLeft = 5;
        public string lastRefillLocalDate = "";
        public int extra;                       // hints bought with sparks; used after the free ones
    }

    [Serializable]
    public sealed partial class Settings
    {
        public bool music = true;
        public bool sfx = true;
        public bool vibration = true;
        public bool liveBackground = true;
        public bool reminder = true;
        public float textScale = 1f;
    }

    [Serializable]
    public sealed partial class Flags
    {
        public bool tutorialDone;
        public bool languageChosen;
    }
}
