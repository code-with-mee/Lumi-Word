using System;
using Lumi.Core;
using Lumi.Gameplay;
using NUnit.Framework;

namespace Lumi.Tests
{
    public class DailyGiftServiceTests
    {
        sealed class FakeClock : ITimeProvider
        {
            public DateTime LocalNow { get; set; } = new DateTime(2026, 12, 5, 10, 0, 0);
            public DateTime UtcNow => LocalNow.ToUniversalTime();
        }

        PlayerData _data; FakeClock _clock; Economy _eco; DailyGiftService _gift;

        [SetUp] public void SetUp()
        {
            _data = new PlayerData(); _clock = new FakeClock(); _eco = new Economy(_data);
            _gift = new DailyGiftService(_data, _clock, _eco);
        }

        void NextDay(int days = 1) => _clock.LocalNow = _clock.LocalNow.AddDays(days);

        [Test] public void FirstLaunch_Day1IsClaimable()
        {
            Assert.IsTrue(_gift.CanClaim);
            Assert.AreEqual(0, _gift.TodayIndex);
            Assert.AreEqual(0, _gift.ClaimedCount);
            Assert.AreEqual(TimeSpan.Zero, _gift.TimeUntilNext);
        }

        [Test] public void Claim_AddsSparks_AndOnlyOncePerDate()
        {
            var r = _gift.Claim();
            Assert.AreEqual(1, r.Day);
            Assert.AreEqual(20, r.Sparks);
            Assert.AreEqual(20, _data.sparks);
            Assert.IsFalse(_gift.CanClaim);
            Assert.IsTrue(_gift.Claim().IsEmpty);
            _clock.LocalNow = new DateTime(2026, 12, 5, 23, 59, 59);
            Assert.IsFalse(_gift.CanClaim);
            Assert.IsTrue(_gift.Claim().IsEmpty);
            Assert.AreEqual(20, _data.sparks);
            Assert.AreEqual(1, _data.gift.totalClaims);
        }

        [Test] public void ConsecutiveDays_ClimbLadder_WithBonusHints()
        {
            int sparks = 0, hints = 0;
            for (int day = 1; day <= 7; day++)
            {
                Assert.IsTrue(_gift.CanClaim, $"day {day}");
                Assert.AreEqual(day - 1, _gift.TodayIndex);
                var r = _gift.Claim();
                Assert.AreEqual(day, r.Day);
                sparks += r.Sparks; hints += r.Hints;
                NextDay();
            }
            Assert.AreEqual(sparks, _data.sparks);
            Assert.AreEqual(480, sparks);
            Assert.AreEqual(3, hints);
            Assert.AreEqual(3, _data.hints.extra);
            Assert.AreEqual(1, DailyGiftTable.Get(4).Hints);
            Assert.AreEqual(2, DailyGiftTable.Get(6).Hints);
            Assert.IsTrue(DailyGiftTable.Get(6).IsBigDay);
        }

        [Test] public void AfterDay7_NextDayStartsAgainAtDay1()
        {
            for (int i = 0; i < 7; i++) { _gift.Claim(); NextDay(); }
            Assert.IsTrue(_gift.CanClaim);
            Assert.AreEqual(0, _gift.ClaimedCount);
            Assert.AreEqual(1, _gift.Claim().Day);
        }

        [Test] public void Day7ClaimedToday_ShowsAllClaimed_NextIsDay1()
        {
            for (int i = 0; i < 6; i++) { _gift.Claim(); NextDay(); }
            Assert.AreEqual(7, _gift.Claim().Day);
            Assert.AreEqual(7, _gift.ClaimedCount);
            Assert.AreEqual(6, _gift.TodayIndex);
            Assert.AreEqual(0, _gift.NextIndex);
        }

        [Test] public void MissingADay_ResetsToDay1()
        {
            _gift.Claim(); NextDay();
            _gift.Claim(); NextDay();
            Assert.AreEqual(2, _gift.ClaimedCount);
            NextDay();                                      // skipped a whole day
            Assert.IsTrue(_gift.CanClaim);
            Assert.AreEqual(0, _gift.ClaimedCount);
            Assert.AreEqual(0, _gift.TodayIndex);
            Assert.AreEqual(1, _gift.Claim().Day);
        }

        [Test] public void LateNightThenEarlyMorning_IsConsecutive()
        {
            _clock.LocalNow = new DateTime(2026, 12, 5, 23, 58, 0);
            _gift.Claim();
            _clock.LocalNow = new DateTime(2026, 12, 6, 0, 1, 0);
            Assert.IsTrue(_gift.CanClaim);
            Assert.AreEqual(2, _gift.Claim().Day);
        }

        [Test] public void TimeUntilNext_IsTimeToLocalMidnight()
        {
            _clock.LocalNow = new DateTime(2026, 12, 5, 21, 30, 0);
            _gift.Claim();
            Assert.AreEqual(TimeSpan.FromMinutes(150), _gift.TimeUntilNext);
        }

        [Test] public void ClockMovedBack_NothingClaimable_UntilDatePassesLastClaim()
        {
            _clock.LocalNow = new DateTime(2026, 12, 9, 9, 0, 0);
            _gift.Claim();
            int sparks = _data.sparks;

            _clock.LocalNow = new DateTime(2026, 12, 7, 9, 0, 0);     // two days back
            Assert.IsTrue(_gift.ClockBehind);
            Assert.IsFalse(_gift.CanClaim);
            Assert.IsTrue(_gift.Claim().IsEmpty);
            Assert.AreEqual(new DateTime(2026, 12, 10) - _clock.LocalNow, _gift.TimeUntilNext);

            _clock.LocalNow = new DateTime(2026, 12, 9, 23, 0, 0);    // same date as the claim
            Assert.IsFalse(_gift.CanClaim);
            Assert.AreEqual(sparks, _data.sparks);

            _clock.LocalNow = new DateTime(2026, 12, 10, 0, 5, 0);    // passed it again
            Assert.IsTrue(_gift.CanClaim);
            Assert.AreEqual(2, _gift.Claim().Day);
        }

        [Test] public void ClaimForwardThenBack_CannotDoubleClaim()
        {
            _gift.Claim();                                            // 5 Dec
            _clock.LocalNow = new DateTime(2026, 12, 6, 10, 0, 0);    // jump forward, claim day 2
            _gift.Claim();
            _clock.LocalNow = new DateTime(2026, 12, 5, 10, 0, 0);    // back to the real date
            Assert.IsFalse(_gift.CanClaim);
            Assert.AreEqual(50, _data.sparks);
        }

        [Test] public void CorruptDate_TreatedAsNeverClaimed()
        {
            _data.gift.lastClaimDate = "garbage";
            _data.gift.ladderDay = 4;
            Assert.IsTrue(_gift.CanClaim);
            Assert.AreEqual(1, _gift.Claim().Day);
        }

        [Test] public void NullGiftState_FromOldSave_IsRepaired()
        {
            var data = new PlayerData { gift = null };
            var g = new DailyGiftService(data, _clock, new Economy(data));
            Assert.IsTrue(g.CanClaim);
            Assert.AreEqual(1, g.Claim().Day);
        }

        [Test] public void Claim_PublishesCoinCue()
        {
            string cue = null;
            Action<UiCueEvent> h = e => cue = e.Cue;
            EventBus.Subscribe(h);
            try { _gift.Claim(); }
            finally { EventBus.Unsubscribe(h); }
            Assert.AreEqual("coin", cue);
        }

        [Test] public void FormatCountdown_Readable()
        {
            Assert.AreEqual("14h 05m", DailyGiftService.FormatCountdown(new TimeSpan(14, 5, 30)));
            Assert.AreEqual("22m 05s", DailyGiftService.FormatCountdown(new TimeSpan(0, 22, 5)));
            Assert.AreEqual("9s", DailyGiftService.FormatCountdown(TimeSpan.FromSeconds(9)));
            Assert.AreEqual("2d 1h", DailyGiftService.FormatCountdown(TimeSpan.FromHours(49)));
        }
    }
}
