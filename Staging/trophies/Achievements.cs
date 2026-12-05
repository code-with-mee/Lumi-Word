using System;
using System.Collections.Generic;
using Lumi.Core;

namespace Lumi.Gameplay
{
    /// <summary>Which little picture a trophy row draws (TrophiesScreen paints it, no image assets).</summary>
    public enum AchievementIcon { Star, Moon, Sparkle, Galaxy, Sun, Comet, Burst, Lantern, Constellation, Crown, Calendar, Orbit, Globe }

    /// <summary>One achievement: a metric read from the stats, a target and a spark reward (F-F2, F-B8: +50…200).</summary>
    public sealed class AchievementDef
    {
        public readonly string Id, Name, Description;
        public readonly int Target, Reward;
        public readonly AchievementIcon Icon;
        public readonly Func<PlayerStats, int> Metric;

        public AchievementDef(string id, string name, string description, int target, int reward, AchievementIcon icon, Func<PlayerStats, int> metric)
        {
            Id = id; Name = name; Description = description; Target = Math.Max(1, target); Reward = reward; Icon = icon; Metric = metric;
        }
    }

    /// <summary>The achievements table. Ids are saved in PlayerStats.claimed: never rename an id once shipped.</summary>
    public static class AchievementDefs
    {
        static int Words(PlayerStats s) => s.wordsSolved;
        static int Run(PlayerStats s) => s.bestStreak;
        static int Rank(PlayerStats s) => s.highestRank;
        static int DayRun(PlayerStats s) => s.longestDailyStreak;

        static int HintKinds(PlayerStats s) => (s.hintsReveal > 0 ? 1 : 0) + (s.hintsClear > 0 ? 1 : 0) + (s.hintsSolve > 0 ? 1 : 0);

        static int LanguagesSolved(PlayerStats s)
        {
            int n = 0;
            foreach (var l in StatsService.Languages) if (s.SolvedIn(l) > 0) n++;
            return n;
        }

        public static readonly IReadOnlyList<AchievementDef> All = new[]
        {
            new AchievementDef("first_light", "First Light", "Solve your first word", 1, 50, AchievementIcon.Star, Words),
            new AchievementDef("night_owl", "Night Owl", "Solve 10 words", 10, 75, AchievementIcon.Moon, Words),
            new AchievementDef("stardust", "Stardust Collector", "Solve 50 words", 50, 100, AchievementIcon.Sparkle, Words),
            new AchievementDef("galaxy_brain", "Galaxy Brain", "Solve 200 words", 200, 200, AchievementIcon.Galaxy, Words),
            new AchievementDef("clear_skies", "Clear Skies", "Solve 10 words without any hints", 10, 100, AchievementIcon.Sun, s => s.solvedNoHints),
            new AchievementDef("on_a_roll", "On a Roll", "Solve 3 words in a row without hints", 3, 50, AchievementIcon.Comet, Run),
            new AchievementDef("shooting_star", "Shooting Star", "Solve 5 words in a row without hints", 5, 100, AchievementIcon.Comet, Run),
            new AchievementDef("supernova", "Supernova", "Solve 10 words in a row without hints", 10, 200, AchievementIcon.Burst, Run),
            new AchievementDef("guiding_lights", "Guiding Lights", "Use each kind of hint once", 3, 50, AchievementIcon.Lantern, HintKinds),
            new AchievementDef("first_constellation", "First Constellation", "Complete rank 1", 1, 100, AchievementIcon.Constellation, Rank),
            new AchievementDef("halfway_heavens", "Halfway to the Heavens", "Complete rank 4", 4, 150, AchievementIcon.Constellation, Rank),
            new AchievementDef("sky_legend", "Legend of the Sky", "Complete all 8 ranks", 8, 200, AchievementIcon.Crown, Rank),
            new AchievementDef("rising_moon", "Rising Moon", "Play 3 days in a row", 3, 75, AchievementIcon.Calendar, DayRun),
            new AchievementDef("seven_sisters", "Seven Sisters", "Play 7 days in a row", 7, 150, AchievementIcon.Calendar, DayRun),
            new AchievementDef("steady_orbit", "Steady Orbit", "Play on 14 different days", 14, 150, AchievementIcon.Orbit, s => s.daysPlayed),
            new AchievementDef("star_traveller", "Star Traveller", "Solve a word in every language", 4, 150, AchievementIcon.Globe, LanguagesSolved),
        };

        public static AchievementDef Find(string id)
        {
            foreach (var a in All) if (a.Id == id) return a;
            return null;
        }
    }

    public enum AchievementState { Locked, InProgress, Claimable, Claimed }

    /// <summary>Snapshot of one achievement for the UI.</summary>
    public readonly struct AchievementStatus
    {
        public readonly AchievementDef Def;
        public readonly int Current;        // clamped to Target
        public readonly AchievementState State;

        public AchievementStatus(AchievementDef def, int current, AchievementState state) { Def = def; Current = current; State = state; }

        public float Fraction => Def.Target <= 0 ? 1f : Math.Min(1f, Current / (float)Def.Target);
        public bool IsComplete => State == AchievementState.Claimable || State == AchievementState.Claimed;
    }

    public enum ClaimResult { Claimed, NotComplete, AlreadyClaimed, Unknown }

    /// <summary>
    /// Achievements (F-F2): progress comes straight from <see cref="PlayerStats"/>, so nothing has to "unlock" at event time
    /// and progress is always accurate after a restart. A completed achievement is claimable until the player taps Claim,
    /// which grants its sparks through Economy exactly once (id stored in PlayerStats.claimed) and saves.
    /// </summary>
    public sealed class AchievementService
    {
        readonly Func<PlayerData> _data;
        readonly Action _save;
        readonly int _wordsPerRank;

        public AchievementService(Func<PlayerData> data, Action save, int wordsPerRank = 60)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _save = save;
            _wordsPerRank = wordsPerRank;
        }

        public AchievementService(SaveService save, int wordsPerRank = 60) : this(() => save.Data, save.Save, wordsPerRank) { }

        PlayerStats Stats => StatsService.Ensure(_data(), _wordsPerRank);

        public static AchievementStatus StatusOf(AchievementDef def, PlayerStats s)
        {
            int raw = def.Metric != null ? Math.Max(0, def.Metric(s)) : 0;
            int cur = Math.Min(raw, def.Target);
            AchievementState st;
            if (s.claimed.Contains(def.Id)) st = AchievementState.Claimed;
            else if (cur >= def.Target) st = AchievementState.Claimable;
            else st = cur > 0 ? AchievementState.InProgress : AchievementState.Locked;
            return new AchievementStatus(def, st == AchievementState.Claimed ? def.Target : cur, st);
        }

        public AchievementStatus Status(string id)
        {
            var def = AchievementDefs.Find(id) ?? throw new ArgumentException("Unknown achievement " + id);
            return StatusOf(def, Stats);
        }

        /// <summary>All achievements in table order.</summary>
        public List<AchievementStatus> All()
        {
            var s = Stats;
            var list = new List<AchievementStatus>(AchievementDefs.All.Count);
            foreach (var def in AchievementDefs.All) list.Add(StatusOf(def, s));
            return list;
        }

        /// <summary>Display order: claimable first, then in progress / locked (table order), claimed last.</summary>
        public List<AchievementStatus> Sorted()
        {
            var all = All();
            var result = new List<AchievementStatus>(all.Count);
            foreach (var a in all) if (a.State == AchievementState.Claimable) result.Add(a);
            foreach (var a in all) if (a.State == AchievementState.InProgress || a.State == AchievementState.Locked) result.Add(a);
            foreach (var a in all) if (a.State == AchievementState.Claimed) result.Add(a);
            return result;
        }

        public int CompletedCount { get { int n = 0; foreach (var a in All()) if (a.IsComplete) n++; return n; } }
        public int ClaimableCount => ClaimableCountOf(_data());

        public ClaimResult TryClaim(string id)
        {
            var def = AchievementDefs.Find(id);
            if (def == null) return ClaimResult.Unknown;
            var d = _data();
            var s = StatsService.Ensure(d, _wordsPerRank);
            var st = StatusOf(def, s);
            if (st.State == AchievementState.Claimed) return ClaimResult.AlreadyClaimed;
            if (st.State != AchievementState.Claimable) return ClaimResult.NotComplete;
            s.claimed.Add(def.Id);
            new Economy(d).Add(def.Reward);
            _save?.Invoke();
            return ClaimResult.Claimed;
        }

        /// <summary>Static helper for the Home badge: how many rewards are waiting to be claimed.</summary>
        public static int ClaimableCountOf(PlayerData d, int wordsPerRank = 60)
        {
            if (d == null) return 0;
            var s = StatsService.Ensure(d, wordsPerRank);
            int n = 0;
            foreach (var def in AchievementDefs.All)
                if (StatusOf(def, s).State == AchievementState.Claimable) n++;
            return n;
        }

        public static bool AnyClaimable(PlayerData d, int wordsPerRank = 60) => ClaimableCountOf(d, wordsPerRank) > 0;
    }
}
