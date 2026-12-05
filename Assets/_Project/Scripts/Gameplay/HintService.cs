using System;
using System.Globalization;
using Lumi.Core;

namespace Lumi.Gameplay
{
    public enum HintKind { Reveal, ClearWrong, Solve }
    public enum HintResult { Used, NotAvailable, CantAfford }

    /// <summary>
    /// Hints (F-B2…F-B7, D5): 5 free hints a day that refill at local midnight, then hints bought
    /// with sparks ("extra"), then the spark price of each hint. Free hints are always spent first.
    /// </summary>
    public sealed class HintService
    {
        readonly PlayerData _data;
        readonly GameConfig _cfg;
        readonly ITimeProvider _time;
        readonly Economy _economy;

        public HintService(PlayerData data, GameConfig cfg, ITimeProvider time, Economy economy)
        { _data = data; _cfg = cfg; _time = time; _economy = economy; Refresh(); }

        HintState H => _data.hints;

        /// <summary>Editor demo mode: every hint is free and nothing is spent.</summary>
        public bool Unlimited { get; set; }
        string Today => _time.LocalNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        /// <summary>Refill once per new local date. A clock set backwards never refills (no double refill).</summary>
        public bool Refresh()
        {
            var today = Today;
            if (string.IsNullOrEmpty(H.lastRefillLocalDate)) { H.lastRefillLocalDate = today; H.freeLeft = _cfg.freeHintsPerDay; return true; }
            if (string.CompareOrdinal(today, H.lastRefillLocalDate) <= 0) return false;
            H.lastRefillLocalDate = today;
            H.freeLeft = _cfg.freeHintsPerDay;      // refill, unused free hints don't pile up
            return true;
        }

        public int FreeLeft { get { Refresh(); return H.freeLeft; } }
        public int Extra => H.extra;
        public int FreeAndExtra => FreeLeft + Extra;

        public TimeSpan TimeUntilRefill
        {
            get { var now = _time.LocalNow; return now.Date.AddDays(1) - now; }
        }

        public int HintCost(HintKind k) => k == HintKind.Solve ? _cfg.solveFreeHintCost : 1;

        public int SparkCost(HintKind k) => k switch
        {
            HintKind.Reveal => _cfg.revealCostSparks,
            HintKind.ClearWrong => _cfg.clearWrongCostSparks,
            _ => _cfg.solveCostSparks,
        };

        /// <summary>True when this hint would be paid with free/extra hints (shows "Free" in the sheet).</summary>
        public bool PaidWithHints(HintKind k) => Unlimited || FreeAndExtra >= HintCost(k);
        public bool CanPay(HintKind k) => PaidWithHints(k) || _economy.CanAfford(SparkCost(k));

        public static bool IsAvailable(HintKind k, GameSession s) => s != null && k switch
        {
            HintKind.ClearWrong => s.CanClearWrong,
            _ => s.HasUnsolvedSlot,
        };

        public HintResult TryUse(HintKind k, GameSession s)
        {
            if (!IsAvailable(k, s)) return HintResult.NotAvailable;
            if (Unlimited) { }
            else if (PaidWithHints(k))
            {
                int cost = HintCost(k);
                int fromFree = Math.Min(cost, H.freeLeft);
                H.freeLeft -= fromFree;
                H.extra -= cost - fromFree;
            }
            else if (!_economy.TrySpend(SparkCost(k))) return HintResult.CantAfford;

            switch (k)
            {
                case HintKind.Reveal: s.RevealOne(); break;
                case HintKind.ClearWrong: s.ClearWrong(); break;
                case HintKind.Solve: s.SolveAll(); break;
            }
            EventBus.Publish(new HintUsedEvent(k == HintKind.Reveal ? "reveal" : k == HintKind.ClearWrong ? "clear" : "solve"));
            return HintResult.Used;
        }

        /// <summary>Out of hints popup [10]: buy one extra hint with sparks.</summary>
        public bool BuyExtraHint()
        {
            if (!_economy.TrySpend(_cfg.buyHintCostSparks)) return false;
            H.extra++;
            return true;
        }
    }
}
