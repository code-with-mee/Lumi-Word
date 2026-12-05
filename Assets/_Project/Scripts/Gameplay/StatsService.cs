using System;
using System.Globalization;
using Lumi.Core;

namespace Lumi.Gameplay
{
    /// <summary>
    /// Personal stats (F-F3). Listens to the EventBus and updates <see cref="PlayerData.stats"/>:
    /// words solved (total, per language, without hints), best no-hint run, daily play streak and days played
    /// (local date), hints used by kind, wrong answers and ranks completed.
    ///
    /// Saving: the publishers in GameScreen call SaveService.Save() right AFTER publishing HintUsedEvent,
    /// WrongAnswerEvent and RankUpEvent, so those changes are only marked dirty here and ride along with that write.
    /// WordSolvedEvent is published after the solve has already been saved, so it is flushed here at once.
    /// <see cref="Flush"/> writes any pending change (e.g. from OnApplicationPause).
    ///
    /// PlayerData is read through a getter on every event, so Settings' "Reset progress" (which replaces
    /// SaveService.Data) is picked up without re-creating the service.
    /// </summary>
    public sealed class StatsService
    {
        /// <summary>Launch languages (D3), in display order.</summary>
        public static readonly string[] Languages = { "en", "fr", "es", "km" };

        static StatsService _attached;   // EventBus is static: only one instance may listen at a time

        readonly Func<PlayerData> _data;
        readonly ITimeProvider _time;
        readonly Action _save;
        readonly int _wordsPerRank;

        public bool Dirty { get; private set; }
        public bool IsAttached => _attached == this;

        public StatsService(Func<PlayerData> data, ITimeProvider time, Action save, int wordsPerRank = 60)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _save = save;
            _wordsPerRank = Math.Max(1, wordsPerRank);
        }

        public StatsService(SaveService save, ITimeProvider time, int wordsPerRank = 60)
            : this(() => save.Data, time, save.Save, wordsPerRank) { }

        /// <summary>Current stats block (created / seeded if needed).</summary>
        public PlayerStats Stats => Ensure(_data(), _wordsPerRank);

        public void Attach()
        {
            if (_attached == this) return;
            _attached?.Detach();                 // e.g. Boot retry or Play Mode without domain reload
            EventBus.Subscribe<WordSolvedEvent>(OnWordSolved);
            EventBus.Subscribe<HintUsedEvent>(OnHintUsed);
            EventBus.Subscribe<RankUpEvent>(OnRankUp);
            EventBus.Subscribe<WrongAnswerEvent>(OnWrongAnswer);
            _attached = this;
            bool seeded = _data()?.stats?.seeded ?? false;
            _ = Stats;                           // repair / seed an older save right away
            if (!seeded) Dirty = true;           // written with the next save
        }

        public void Detach()
        {
            EventBus.Unsubscribe<WordSolvedEvent>(OnWordSolved);
            EventBus.Unsubscribe<HintUsedEvent>(OnHintUsed);
            EventBus.Unsubscribe<RankUpEvent>(OnRankUp);
            EventBus.Unsubscribe<WrongAnswerEvent>(OnWrongAnswer);
            if (_attached == this) _attached = null;
        }

        public void Flush()
        {
            if (!Dirty) return;
            Dirty = false;
            _save?.Invoke();
        }

        // ---------- event handlers ----------

        void OnWordSolved(WordSolvedEvent e)
        {
            var d = _data();
            var s = Ensure(d, _wordsPerRank);
            s.wordsSolved++;
            s.GetLanguage(string.IsNullOrEmpty(d.language) ? "en" : d.language).count++;
            if (e.HintsUsed == 0)
            {
                s.solvedNoHints++;
                s.currentRun++;
            }
            else s.currentRun = 0;
            s.bestStreak = Math.Max(s.bestStreak, Math.Max(s.currentRun, d.streak));
            MarkPlayed(s);
            Dirty = true;
            Flush();                             // the publisher saved BEFORE publishing this one
        }

        void OnHintUsed(HintUsedEvent e)
        {
            var s = Stats;
            switch (e.Kind)
            {
                case "reveal": s.hintsReveal++; break;
                case "clear": s.hintsClear++; break;
                case "solve": s.hintsSolve++; break;
                default: return;
            }
            MarkPlayed(s);
            Dirty = true;                        // GameScreen.UseHint saves right after
        }

        void OnRankUp(RankUpEvent e)
        {
            var s = Stats;
            s.ranksCompleted++;
            s.highestRank = Math.Max(s.highestRank, e.Rank);
            Dirty = true;                        // GameScreen.Solved saves right after
        }

        void OnWrongAnswer(WrongAnswerEvent e)
        {
            var s = Stats;
            s.wrongAnswers++;
            s.currentRun = 0;                    // mirrors GameScreen: a wrong check resets the streak
            MarkPlayed(s);
            Dirty = true;                        // GameScreen.Evaluate saves right after
        }

        // ---------- daily play streak ----------

        /// <summary>Counts today as a played day. Returns true when something changed.</summary>
        public bool MarkPlayedToday()
        {
            bool changed = MarkPlayed(Stats);
            if (changed) Dirty = true;
            return changed;
        }

        bool MarkPlayed(PlayerStats s)
        {
            var today = _time.LocalNow.Date;
            if (!string.IsNullOrEmpty(s.lastPlayedDate) &&
                DateTime.TryParseExact(s.lastPlayedDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var last))
            {
                if (today <= last) return false;         // same day, or the clock went backwards: no change
                s.dailyStreak = today == last.AddDays(1) ? s.dailyStreak + 1 : 1;
            }
            else s.dailyStreak = 1;
            s.daysPlayed++;
            s.longestDailyStreak = Math.Max(s.longestDailyStreak, s.dailyStreak);
            s.lastPlayedDate = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            return true;
        }

        /// <summary>Daily streak as it stands today: 0 when the last played day was before yesterday.</summary>
        public int CurrentDailyStreak => LiveDailyStreak(Stats, _time);

        public static int LiveDailyStreak(PlayerStats s, ITimeProvider time)
        {
            if (s == null || string.IsNullOrEmpty(s.lastPlayedDate)) return 0;
            if (!DateTime.TryParseExact(s.lastPlayedDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var last)) return 0;
            return time.LocalNow.Date <= last.AddDays(1) ? s.dailyStreak : 0;
        }

        // ---------- save repair / seeding ----------

        /// <summary>
        /// Makes sure the stats block exists (old saves have none) and, once, seeds the word / rank counters
        /// from LanguageProgress so players who solved words before this feature keep credit.
        /// </summary>
        public static PlayerStats Ensure(PlayerData d, int wordsPerRank = 60)
        {
            if (d == null) return new PlayerStats();
            d.stats ??= new PlayerStats();
            var s = d.stats;
            s.solvedByLanguage ??= new();
            s.claimed ??= new();
            s.lastPlayedDate ??= "";
            if (s.seeded) return s;
            s.seeded = true;
            if (d.progress == null) return s;
            wordsPerRank = Math.Max(1, wordsPerRank);
            int total = 0, ranks = 0, highest = 0;
            foreach (var p in d.progress)
            {
                if (p == null || string.IsNullOrEmpty(p.language) || p.solved <= 0) continue;
                var c = s.GetLanguage(p.language);
                c.count = Math.Max(c.count, p.solved);
                total += p.solved;
                int full = Math.Min(Ranks.Count, p.solved / wordsPerRank);
                ranks += full;
                highest = Math.Max(highest, full);
            }
            s.wordsSolved = Math.Max(s.wordsSolved, total);
            s.ranksCompleted = Math.Max(s.ranksCompleted, ranks);
            s.highestRank = Math.Max(s.highestRank, highest);
            return s;
        }
    }
}
