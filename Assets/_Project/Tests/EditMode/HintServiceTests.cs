using System;
using System.Linq;
using Lumi.Core;
using Lumi.Data;
using Lumi.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Lumi.Tests
{
    public class HintServiceTests
    {
        sealed class FakeClock : ITimeProvider
        {
            public DateTime LocalNow { get; set; } = new DateTime(2026, 12, 5, 10, 0, 0);
            public DateTime UtcNow => LocalNow.ToUniversalTime();
        }

        GameConfig _cfg; PlayerData _data; FakeClock _clock; Economy _eco; HintService _hints;

        [SetUp] public void SetUp()
        {
            _cfg = ScriptableObject.CreateInstance<GameConfig>();
            _data = new PlayerData(); _clock = new FakeClock(); _eco = new Economy(_data);
            _hints = new HintService(_data, _cfg, _clock, _eco);
        }
        [TearDown] public void TearDown() => UnityEngine.Object.DestroyImmediate(_cfg);

        GameSession Session(string answer) =>
            GameSession.Start(new WordEntry { id = "t", lang = "en", rank = 1, answer = answer, clue = "c", tiles = TileSplitter.Split("en", answer) },
                new CurrentWord(), _cfg, new System.Random(4));

        [Test] public void StartsWithFiveFree() => Assert.AreEqual(5, _hints.FreeLeft);

        [Test] public void FreeHintsAreSpentBeforeSparks()
        {
            _data.sparks = 1000;
            var s = Session("LANTERN");
            for (int i = 0; i < 5; i++) Assert.AreEqual(HintResult.Used, _hints.TryUse(HintKind.Reveal, s));
            Assert.AreEqual(0, _hints.FreeLeft);
            Assert.AreEqual(1000, _data.sparks);
            Assert.AreEqual(HintResult.Used, _hints.TryUse(HintKind.Reveal, s));
            Assert.AreEqual(1000 - _cfg.revealCostSparks, _data.sparks);
        }

        [Test] public void ExtraHintsUsedAfterFree_BeforeSparks()
        {
            _data.sparks = 500; _data.hints.freeLeft = 0; _data.hints.lastRefillLocalDate = "2026-12-05";
            Assert.IsTrue(_hints.BuyExtraHint());
            Assert.AreEqual(500 - _cfg.buyHintCostSparks, _data.sparks);
            int before = _data.sparks;
            Assert.AreEqual(HintResult.Used, _hints.TryUse(HintKind.Reveal, Session("PLANET")));
            Assert.AreEqual(0, _hints.Extra);
            Assert.AreEqual(before, _data.sparks);
        }

        [Test] public void NoFreeNoSparks_CantAfford_AndNothingChanges()
        {
            _data.hints.freeLeft = 0; _data.hints.lastRefillLocalDate = "2026-12-05";
            var s = Session("ROCKET");
            Assert.AreEqual(HintResult.CantAfford, _hints.TryUse(HintKind.Reveal, s));
            Assert.AreEqual(0, s.State.hinted.Count);
            Assert.AreEqual(0, _data.sparks);
            Assert.IsFalse(_hints.BuyExtraHint());
        }

        [Test] public void SparksNeverGoNegative()
        {
            _data.sparks = 10;
            Assert.IsFalse(_eco.TrySpend(11));
            Assert.AreEqual(10, _data.sparks);
            _eco.Add(-50);
            Assert.AreEqual(10, _data.sparks);
        }

        [Test] public void RefillsAtLocalMidnight_NotBefore()
        {
            _data.hints.freeLeft = 1;
            _clock.LocalNow = new DateTime(2026, 12, 5, 23, 59, 0);
            Assert.AreEqual(1, _hints.FreeLeft);
            _clock.LocalNow = new DateTime(2026, 12, 6, 0, 1, 0);
            Assert.AreEqual(5, _hints.FreeLeft);
        }

        [Test] public void ClockMovedBack_DoesNotRefillAgain()
        {
            _clock.LocalNow = new DateTime(2026, 12, 9, 9, 0, 0);
            Assert.AreEqual(5, _hints.FreeLeft);
            _data.hints.freeLeft = 0;
            _clock.LocalNow = new DateTime(2026, 12, 8, 9, 0, 0);   // back one day
            Assert.AreEqual(0, _hints.FreeLeft);
            _clock.LocalNow = new DateTime(2026, 12, 9, 22, 0, 0);  // same day as last refill
            Assert.AreEqual(0, _hints.FreeLeft);
        }

        [Test] public void Unlimited_NeverSpendsAnything()
        {
            _hints.Unlimited = true;
            _data.hints.freeLeft = 0; _data.hints.lastRefillLocalDate = "2026-12-05";
            var s = Session("UMBRELLA");
            Assert.AreEqual(HintResult.Used, _hints.TryUse(HintKind.ClearWrong, s));
            Assert.AreEqual(HintResult.Used, _hints.TryUse(HintKind.Solve, s));
            Assert.AreEqual(CheckResult.Correct, s.Check());
            Assert.AreEqual(0, _data.sparks);
            Assert.AreEqual(0, _data.hints.freeLeft);
        }

        [Test] public void Solve_CostsTwoFree_AndSolvesWord()
        {
            var s = Session("ZEBRA");
            Assert.AreEqual(HintResult.Used, _hints.TryUse(HintKind.Solve, s));
            Assert.AreEqual(3, _hints.FreeLeft);
            Assert.AreEqual(CheckResult.Correct, s.Check());
        }

        [Test] public void Solve_WithOneFreeLeft_UsesSparksInstead()
        {
            _data.hints.freeLeft = 1; _data.hints.lastRefillLocalDate = "2026-12-05"; _data.sparks = 300;
            Assert.AreEqual(HintResult.Used, _hints.TryUse(HintKind.Solve, Session("ZEBRA")));
            Assert.AreEqual(1, _hints.FreeLeft);
            Assert.AreEqual(300 - _cfg.solveCostSparks, _data.sparks);
        }

        [Test] public void ClearWrong_RemovesOnlyUnneededTiles_OncePerWord()
        {
            var s = Session("BEACON");
            int wrongIdx = Enumerable.Range(0, s.Dock.Count).First(i => !s.Word.tiles.Contains(s.Dock[i]));
            s.Place(wrongIdx);                                // a wrong tile in slot 0
            Assert.AreEqual(HintResult.Used, _hints.TryUse(HintKind.ClearWrong, s));
            Assert.AreEqual(12 - 6, s.State.removed.Count);
            Assert.AreEqual(-1, s.State.slots[0]);            // wrong tile went away
            Assert.IsFalse(s.Place(wrongIdx));
            Assert.IsTrue(DockGenerator.CanSpell(s.Word.tiles, Enumerable.Range(0, s.Dock.Count).Where(i => !s.IsDockRemoved(i)).Select(i => s.Dock[i]).ToList()));
            Assert.AreEqual(HintResult.NotAvailable, _hints.TryUse(HintKind.ClearWrong, s));
            Assert.AreEqual(4, _hints.FreeLeft);
        }

        [Test] public void ClearWrong_ThenShuffle_KeepsRemovedTilesRemoved()
        {
            var s = Session("CANDLE");
            s.ClearWrong();
            var removedTiles = s.State.removed.Select(i => s.Dock[i]).OrderBy(x => x).ToList();
            s.Shuffle(new System.Random(3));
            CollectionAssert.AreEqual(removedTiles, s.State.removed.Select(i => s.Dock[i]).OrderBy(x => x).ToList());
            foreach (var t in s.Word.tiles)
                Assert.IsTrue(s.Place(Enumerable.Range(0, s.Dock.Count).First(i => s.Dock[i] == t && !s.IsDockUsed(i) && !s.IsDockRemoved(i))));
            Assert.AreEqual(CheckResult.Correct, s.Check());
        }
    }
}
