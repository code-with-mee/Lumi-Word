using System;
using Lumi.Core;
using Lumi.Gameplay;
using NUnit.Framework;

namespace Lumi.Tests
{
    public class StatsServiceTests
    {
        sealed class FakeClock : ITimeProvider
        {
            public DateTime LocalNow { get; set; } = new DateTime(2026, 12, 5, 10, 0, 0);
            public DateTime UtcNow => LocalNow.ToUniversalTime();
        }

        PlayerData _data; FakeClock _clock; StatsService _stats; int _saves;

        [SetUp] public void SetUp()
        {
            EventBus.Clear();
            _data = new PlayerData(); _clock = new FakeClock(); _saves = 0;
            _stats = new StatsService(() => _data, _clock, () => _saves++, 60);
            _stats.Attach();
        }

        [TearDown] public void TearDown() { _stats.Detach(); EventBus.Clear(); }

        PlayerStats S => _data.stats;

        static void Solve(int hints = 0) => EventBus.Publish(new WordSolvedEvent("w", hints));

        [Test] public void SolveCountsTotalPerLanguageAndNoHints()
        {
            Solve();
            _data.language = "fr";
            Solve(hints: 2);
            Assert.AreEqual(2, S.wordsSolved);
            Assert.AreEqual(1, S.SolvedIn("en"));
            Assert.AreEqual(1, S.SolvedIn("fr"));
            Assert.AreEqual(1, S.solvedNoHints);
        }

        [Test] public void WordSolvedIsSavedImmediately_OthersOnlyMarkDirty()
        {
            int before = _saves;
            EventBus.Publish(new HintUsedEvent("reveal"));
            EventBus.Publish(new WrongAnswerEvent());
            EventBus.Publish(new RankUpEvent(1));
            Assert.AreEqual(before, _saves);
            Assert.IsTrue(_stats.Dirty);
            Solve();
            Assert.AreEqual(before + 1, _saves);
            Assert.IsFalse(_stats.Dirty);
        }

        [Test] public void BestStreakIsUncappedRunOfNoHintSolves()
        {
            for (int i = 0; i < 6; i++) Solve();
            Assert.AreEqual(6, S.currentRun);
            Assert.AreEqual(6, S.bestStreak);
            Solve(hints: 1);
            Assert.AreEqual(0, S.currentRun);
            Solve(); Solve();
            EventBus.Publish(new WrongAnswerEvent());
            Assert.AreEqual(0, S.currentRun);
            Assert.AreEqual(6, S.bestStreak);
            Assert.AreEqual(1, S.wrongAnswers);
        }

        [Test] public void BestStreakAlsoReadsPlayerDataStreak()
        {
            _data.streak = 3;            // GameScreen sets this before publishing
            Solve(hints: 1);
            Assert.AreEqual(3, S.bestStreak);
        }

        [Test] public void HintsCountedByKind()
        {
            EventBus.Publish(new HintUsedEvent("reveal"));
            EventBus.Publish(new HintUsedEvent("reveal"));
            EventBus.Publish(new HintUsedEvent("clear"));
            EventBus.Publish(new HintUsedEvent("solve"));
            EventBus.Publish(new HintUsedEvent("bogus"));
            Assert.AreEqual(2, S.hintsReveal);
            Assert.AreEqual(1, S.hintsClear);
            Assert.AreEqual(1, S.hintsSolve);
            Assert.AreEqual(4, S.HintsUsedTotal());
        }

        [Test] public void RankUpTracksCountAndHighest()
        {
            EventBus.Publish(new RankUpEvent(1));
            EventBus.Publish(new RankUpEvent(2));
            _data.language = "fr";
            EventBus.Publish(new RankUpEvent(1));
            Assert.AreEqual(3, S.ranksCompleted);
            Assert.AreEqual(2, S.highestRank);
        }

        [Test] public void DailyStreakAndDaysPlayed()
        {
            Solve(); Solve();                                   // same day counts once
            Assert.AreEqual(1, S.daysPlayed);
            Assert.AreEqual(1, S.dailyStreak);
            _clock.LocalNow = _clock.LocalNow.AddDays(1);
            Solve();
            _clock.LocalNow = _clock.LocalNow.AddDays(1).Date.AddMinutes(1);   // just after midnight
            EventBus.Publish(new HintUsedEvent("clear"));
            Assert.AreEqual(3, S.dailyStreak);
            Assert.AreEqual(3, S.longestDailyStreak);
            _clock.LocalNow = _clock.LocalNow.AddDays(3);        // missed two days
            Assert.AreEqual(0, _stats.CurrentDailyStreak);
            Solve();
            Assert.AreEqual(1, S.dailyStreak);
            Assert.AreEqual(3, S.longestDailyStreak);
            Assert.AreEqual(4, S.daysPlayed);
        }

        [Test] public void ClockBackwardsChangesNothing()
        {
            Solve();
            _clock.LocalNow = _clock.LocalNow.AddDays(-5);
            Solve();
            Assert.AreEqual(1, S.daysPlayed);
            Assert.AreEqual(1, S.dailyStreak);
            Assert.AreEqual("2026-12-05", S.lastPlayedDate);
        }

        [Test] public void RankUpAloneDoesNotCountAPlayedDay()
        {
            EventBus.Publish(new RankUpEvent(1));
            Assert.AreEqual(0, S.daysPlayed);
        }

        [Test] public void DetachStopsListening_AndSecondAttachReplacesFirst()
        {
            var other = new StatsService(() => _data, _clock, null, 60);
            other.Attach();                                      // replaces _stats on the static bus
            Assert.IsFalse(_stats.IsAttached);
            Solve();
            Assert.AreEqual(1, S.wordsSolved);                   // counted once, not twice
            other.Detach();
            Solve();
            Assert.AreEqual(1, S.wordsSolved);
        }

        [Test] public void OldSaveIsSeededOnceFromProgress()
        {
            _stats.Detach();
            var old = new PlayerData { stats = null };
            old.GetProgress("en").solved = 125;
            old.GetProgress("km").solved = 3;
            var svc = new StatsService(() => old, _clock, null, 60);
            svc.Attach();
            Assert.AreEqual(128, old.stats.wordsSolved);
            Assert.AreEqual(125, old.stats.SolvedIn("en"));
            Assert.AreEqual(2, old.stats.ranksCompleted);
            Assert.AreEqual(2, old.stats.highestRank);
            Assert.IsTrue(old.stats.seeded);
            Assert.IsTrue(svc.Dirty);
            old.GetProgress("en").solved = 300;                  // never re-seeded
            StatsService.Ensure(old, 60);
            Assert.AreEqual(128, old.stats.wordsSolved);
            svc.Detach();
        }

        [Test] public void ResetProgressIsPickedUpThroughTheGetter()
        {
            Solve(); Solve();
            _data = new PlayerData();                             // what SaveService.ResetAll does
            Solve();
            Assert.AreEqual(1, _data.stats.wordsSolved);
        }

        [Test] public void StatsSurviveJsonRoundTrip()
        {
            Solve(); EventBus.Publish(new HintUsedEvent("solve"));
            S.claimed.Add("first_light");
            var json = UnityEngine.JsonUtility.ToJson(_data);
            var back = UnityEngine.JsonUtility.FromJson<PlayerData>(json);
            Assert.AreEqual(1, back.stats.wordsSolved);
            Assert.AreEqual(1, back.stats.hintsSolve);
            Assert.AreEqual(1, back.stats.SolvedIn("en"));
            Assert.AreEqual("2026-12-05", back.stats.lastPlayedDate);
            CollectionAssert.Contains(back.stats.claimed, "first_light");
        }
    }
}
