using System;
using System.Globalization;
using Lumi.Core;

namespace Lumi.Gameplay
{
    /// <summary>One day of the gift ladder: sparks plus optional bonus extra hints.</summary>
    public readonly struct GiftReward
    {
        public readonly int Day;      // 1..7, 0 = nothing (not claimable)
        public readonly int Sparks;
        public readonly int Hints;

        public GiftReward(int day, int sparks, int hints) { Day = day; Sparks = sparks; Hints = hints; }

        public bool IsEmpty => Day <= 0;
        public bool IsBigDay => Day == DailyGiftTable.Days;
    }

    /// <summary>
    /// The 7-day ladder (F-F1, F-B8 "gift 20-200"). Tuned against solve +25 and hint prices 30:
    /// a week of gifts is 480 sparks + 3 hints, roughly 19 solved words.
    /// </summary>
    public static class DailyGiftTable
    {
        public const int Days = 7;

        static readonly int[] SparksByDay = { 20, 30, 40, 50, 60, 80, 200 };
        static readonly int[] HintsByDay  = {  0,  0,  0,  0,  1,  0,   2 };

        /// <summary>Reward for a 0-based ladder index (0..6).</summary>
        public static GiftReward Get(int index)
        {
            int i = Math.Max(0, Math.Min(Days - 1, index));
            return new GiftReward(i + 1, SparksByDay[i], HintsByDay[i]);
        }
    }

    /// <summary>
    /// Daily gift [12] (F-F1): one claim per local date. Claiming on consecutive days climbs the 7-day ladder,
    /// after day 7 it starts again at day 1, and missing a day resets to day 1.
    /// Cheat guard: if the device clock is moved back before the last claim date, nothing can be claimed
    /// until the local date passes the last claim date again, so a gift can never be claimed twice.
    /// Pure logic: the caller saves (SaveService.Save) after <see cref="Claim"/>.
    /// </summary>
    public sealed class DailyGiftService
    {
        const string DateFormat = "yyyy-MM-dd";

        readonly PlayerData _data;
        readonly ITimeProvider _time;
        readonly Economy _economy;

        public DailyGiftService(PlayerData data, ITimeProvider time, Economy economy)
        {
            _data = data; _time = time; _economy = economy;
            _data.gift ??= new GiftState();
        }

        GiftState G => _data.gift;
        DateTime Now => _time.LocalNow;
        DateTime Today => Now.Date;

        /// <summary>Last claim date, or null if never claimed (or the saved value is unreadable).</summary>
        DateTime? LastClaim
        {
            get
            {
                if (string.IsNullOrEmpty(G.lastClaimDate)) return null;
                return DateTime.TryParseExact(G.lastClaimDate, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
                    ? d.Date : (DateTime?)null;
            }
        }

        /// <summary>Whole days from the last claim to today (negative = clock moved back), null if never claimed.</summary>
        int? DaysSinceClaim
        {
            get { var last = LastClaim; return last.HasValue ? (int)(Today - last.Value).TotalDays : (int?)null; }
        }

        /// <summary>A gift is waiting for today.</summary>
        public bool CanClaim
        {
            get { var d = DaysSinceClaim; return !d.HasValue || d.Value >= 1; }
        }

        /// <summary>The clock is set before the last claim date: the guard blocks claiming.</summary>
        public bool ClockBehind
        {
            get { var d = DaysSinceClaim; return d.HasValue && d.Value < 0; }
        }

        /// <summary>
        /// Ladder cells to draw as claimed (0..7). When a claim is waiting and the streak was broken (or a full
        /// ladder was finished yesterday), this is 0 because the new claim starts again at day 1.
        /// </summary>
        public int ClaimedCount
        {
            get
            {
                int day = Math.Max(0, Math.Min(DailyGiftTable.Days, G.ladderDay));
                var d = DaysSinceClaim;
                if (!d.HasValue) return 0;
                if (d.Value >= 2) return 0;                                 // missed a day: reset
                if (d.Value == 1 && day >= DailyGiftTable.Days) return 0;   // finished the ladder: start again
                return day;
            }
        }

        /// <summary>
        /// The 0-based ladder index for today: the gift to claim now when <see cref="CanClaim"/>, otherwise the
        /// gift already claimed today (or the last one claimed, if the clock moved back).
        /// </summary>
        public int TodayIndex
        {
            get
            {
                if (CanClaim) return ClaimedCount;
                return Math.Max(0, Math.Min(DailyGiftTable.Days, G.ladderDay) - 1);
            }
        }

        /// <summary>The 0-based index of the next gift that will become claimable (tomorrow, if claimed today).</summary>
        public int NextIndex
        {
            get
            {
                if (CanClaim) return ClaimedCount;
                int day = Math.Max(0, Math.Min(DailyGiftTable.Days, G.ladderDay));
                return day >= DailyGiftTable.Days ? 0 : day;
            }
        }

        /// <summary>The reward waiting today, or the next one if today's was claimed.</summary>
        public GiftReward Upcoming => DailyGiftTable.Get(CanClaim ? TodayIndex : NextIndex);

        /// <summary>Zero when a gift is waiting; otherwise the time until the local date passes the last claim date.</summary>
        public TimeSpan TimeUntilNext
        {
            get
            {
                if (CanClaim) return TimeSpan.Zero;
                var next = LastClaim.Value.AddDays(1);
                var left = next - Now;
                return left < TimeSpan.Zero ? TimeSpan.Zero : left;
            }
        }

        /// <summary>
        /// Claims today's gift: adds sparks and bonus extra hints, records the date and publishes the "coin" cue.
        /// Returns an empty reward (Day 0) and changes nothing if a gift was already claimed for this date.
        /// </summary>
        public GiftReward Claim()
        {
            if (!CanClaim) return default;
            int index = ClaimedCount;
            var reward = DailyGiftTable.Get(index);

            G.lastClaimDate = Today.ToString(DateFormat, CultureInfo.InvariantCulture);
            G.ladderDay = index + 1;
            G.totalClaims++;

            _data.hints ??= new HintState();
            if (reward.Hints > 0) _data.hints.extra += reward.Hints;
            _economy.Add(reward.Sparks);
            EventBus.Publish(new UiCueEvent("coin"));
            return reward;
        }

        /// <summary>Countdown text: "1d 3h", "14h 05m", "22m 05s" or "9s".</summary>
        public static string FormatCountdown(TimeSpan t)
        {
            if (t <= TimeSpan.Zero) return "now";
            int h = (int)t.TotalHours;
            if (h >= 24) return $"{h / 24}d {h % 24}h";
            if (h > 0) return $"{h}h {t.Minutes:00}m";
            if (t.Minutes > 0) return $"{t.Minutes}m {t.Seconds:00}s";
            return $"{Math.Max(1, t.Seconds)}s";
        }
    }
}
