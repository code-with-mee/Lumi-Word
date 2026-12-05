using System;
using Lumi.Core;
using Lumi.Gameplay;
using UnityEngine.UIElements;

namespace Lumi.UI
{
    /// <summary>
    /// Daily gift popup [12] (F-F1) on Home: 7-day grid (claimed / today / upcoming / big day 7), Claim button and
    /// a live countdown to the next gift. Uses the "daily-gift" overlay from DailyGift.uxml.fragment.
    /// Closing without claiming keeps the gift available. No videos, no money (D4).
    /// </summary>
    public sealed class DailyGiftPopup
    {
        readonly VisualElement _root, _overlay, _grid, _art;
        readonly Button _claim;
        readonly Label _reward, _next, _sub;
        readonly VisualElement[] _cells = new VisualElement[DailyGiftTable.Days];
        IVisualElementScheduledItem _ticker;
        bool _lastCanClaim;

        /// <summary>Raised after a successful claim (already saved).</summary>
        public event Action<GiftReward> Claimed;

        /// <param name="root">The UIDocument root (or any ancestor of the "daily-gift" overlay).</param>
        public DailyGiftPopup(VisualElement root)
        {
            _root = root;
            _overlay = root.Need<VisualElement>("daily-gift");
            _grid = root.Need<VisualElement>("gift-grid");
            _art = root.Need<VisualElement>("gift-art");
            _claim = root.Need<Button>("gift-claim");
            _reward = root.Need<Label>("gift-reward");
            _next = root.Need<Label>("gift-next");
            _sub = root.Need<Label>("gift-sub");

            LumiIcon.Into(_art, LumiIcon.Shape.Gift);
            BuildGrid();

            root.Need<Button>("gift-close").clicked += Close;
            _claim.clicked += OnClaim;
            _overlay.RegisterCallback<PointerDownEvent>(e => { if (e.target == _overlay) Close(); });
            _overlay.Show(false);
        }

        // ---------------------------------------------------------------- services

        static PlayerData Data => Services.Get<SaveService>().Data;
        static DailyGiftService NewService()
        {
            var data = Data;
            return new DailyGiftService(data, Services.Get<ITimeProvider>(), new Economy(data));
        }

        /// <summary>Home: show the red dot on the gift button when a gift is waiting.</summary>
        public static bool ShouldShowBadge()
        {
            if (!Services.Has<SaveService>() || !Services.Has<ITimeProvider>()) return false;
            return NewService().CanClaim;
        }

        // ---------------------------------------------------------------- open / close

        public bool IsOpen => _overlay.IsOpen();

        public void Open()
        {
            EventBus.Publish(new UiCueEvent("open"));
            _reward.RemoveFromClassList("dg-show");
            Refresh();
            _overlay.Open();
            UiUtil.Pop(_art);
            UiUtil.Stagger(_grid, "dg-enter", 45, 120);
            _ticker?.Pause();
            _ticker = _overlay.schedule.Execute(Tick).Every(1000);
        }

        public void Close()
        {
            if (!_overlay.IsOpen() && _overlay.style.display == DisplayStyle.None) return;
            EventBus.Publish(new UiCueEvent("close"));
            _ticker?.Pause();
            _overlay.Close();
        }

        /// <summary>For the Home back handler: closes the popup and returns true if it was open.</summary>
        public bool HandleBack()
        {
            if (!IsOpen) return false;
            Close();
            return true;
        }

        /// <summary>Call from the screen's OnDisable.</summary>
        public void Stop() => _ticker?.Pause();

        // ---------------------------------------------------------------- grid

        void BuildGrid()
        {
            _grid.Clear();
            for (int i = 0; i < DailyGiftTable.Days; i++)
            {
                var r = DailyGiftTable.Get(i);
                var cell = new VisualElement { name = $"gift-day-{i + 1}", pickingMode = PickingMode.Ignore };
                cell.AddToClassList("dg-day");
                if (r.IsBigDay) cell.AddToClassList("dg-big");
                cell.Add(new Label(Loc.F("DAY {0}", r.Day)) { name = "label" }.With("dg-day-label"));
                cell.Add(new VisualElement { name = "check" }.With("dg-check"));
                cell.Add(new Label(ValueText(r)) { name = "value" }.With("display", "dg-day-value"));
                cell.Add(new Label(NoteText(r)) { name = "note" }.With("dg-day-note"));
                _cells[i] = cell;
                _grid.Add(cell);
            }
        }

        static string ValueText(GiftReward r) => r.Hints > 0 ? $"{r.Sparks} +{r.Hints}" : r.Sparks.ToString();
        static string NoteText(GiftReward r) =>
            Loc.T(r.Hints > 0 ? (r.Hints == 1 ? "Sparks + hint" : "Sparks + hints") : "Sparks");

        void Refresh()
        {
            var gift = NewService();
            bool can = gift.CanClaim;
            _lastCanClaim = can;
            int claimed = gift.ClaimedCount;
            int today = gift.TodayIndex;
            int next = gift.NextIndex;
            bool fullLadder = !can && claimed >= DailyGiftTable.Days;

            for (int i = 0; i < _cells.Length; i++)
            {
                var c = _cells[i];
                var r = DailyGiftTable.Get(i);
                bool isClaimed = i < claimed;
                bool isToday = can && i == today;
                bool isNext = !can && !fullLadder && i == next;
                c.EnableInClassList("dg-claimed", isClaimed);
                c.EnableInClassList("dg-today", isToday);
                c.EnableInClassList("dg-next", isNext);
                c.Q("check").Show(isClaimed);
                c.Q("value").Show(!isClaimed);
                c.Q<Label>("note").text = isClaimed ? Loc.T("Claimed") : isToday ? Loc.T("Today") : isNext ? Loc.T("Tomorrow") : NoteText(r);
            }

            var up = gift.Upcoming;
            _claim.SetEnabled(can);
            _claim.text = can ? ClaimText(up) : Loc.T("Come back tomorrow");
            _sub.text = gift.ClockBehind
                ? Loc.T("Your device clock looks earlier than your last gift. The next gift unlocks when the date catches up.")
                : Loc.T("Come back every day. Day 7 is the big one. Missing a day starts again at day 1.");
            UpdateCountdown(gift);
        }

        static string ClaimText(GiftReward r)
        {
            if (r.Hints <= 0) return Loc.F("Claim {0} sparks", r.Sparks);
            return r.Hints == 1 ? Loc.F("Claim {0} sparks + 1 hint", r.Sparks) : Loc.F("Claim {0} sparks + {1} hints", r.Sparks, r.Hints);
        }

        void UpdateCountdown(DailyGiftService gift)
        {
            if (gift.CanClaim) { _next.text = Loc.T("Your gift is ready!"); return; }
            _next.text = Loc.F("Next gift in {0}", Loc.Countdown(gift.TimeUntilNext));
        }

        void Tick()
        {
            if (!IsOpen) return;
            var gift = NewService();
            if (gift.CanClaim != _lastCanClaim) Refresh();      // midnight passed while open
            else UpdateCountdown(gift);
        }

        // ---------------------------------------------------------------- claim

        void OnClaim()
        {
            var gift = NewService();
            int index = gift.TodayIndex;
            int before = Data.sparks;
            var reward = gift.Claim();
            if (reward.IsEmpty) { Refresh(); return; }
            Services.Get<SaveService>().Save();

            // burst on the claimed cell, then show the new state
            var cell = _cells[Math.Max(0, Math.Min(_cells.Length - 1, index))];
            cell.AddToClassList("dg-burst");
            cell.schedule.Execute(() => cell.RemoveFromClassList("dg-burst")).StartingIn(220);
            Refresh();

            _reward.text = reward.Hints > 0
                ? (reward.Hints == 1 ? Loc.F("+{0} sparks  +1 hint", reward.Sparks) : Loc.F("+{0} sparks  +{1} hints", reward.Sparks, reward.Hints))
                : Loc.F("+{0} sparks", reward.Sparks);
            _reward.AddToClassList("dg-show");

            // coin animation on a sparks pill behind the popup (Home), and clear the badge dot
            var pillLabel = _root.Q<Label>("sparks");
            if (pillLabel != null) SparkCountUp.Animate(pillLabel, before, Data.sparks, _root.Q("sparks-pill"), 800);
            _root.Q("gift-dot")?.Show(false);

            Claimed?.Invoke(reward);
        }
    }

    static class DailyGiftVeExt
    {
        public static T With<T>(this T e, params string[] classes) where T : VisualElement
        {
            foreach (var c in classes) e.AddToClassList(c);
            return e;
        }
    }
}
