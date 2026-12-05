using System.Collections.Generic;
using System.Linq;
using Lumi.Core;
using Lumi.Gameplay;
using NUnit.Framework;

namespace Lumi.Tests
{
    public class AchievementServiceTests
    {
        PlayerData _data; AchievementService _ach; int _saves;

        [SetUp] public void SetUp()
        {
            EventBus.Clear();
            _data = new PlayerData();
            _data.stats.seeded = true;
            _saves = 0;
            _ach = new AchievementService(() => _data, () => _saves++, 60);
        }

        [TearDown] public void TearDown() => EventBus.Clear();

        [Test] public void TableIsValid()
        {
            var all = AchievementDefs.All;
            Assert.GreaterOrEqual(all.Count, 16);
            Assert.AreEqual(all.Count, all.Select(a => a.Id).Distinct().Count(), "ids must be unique");
            foreach (var a in all)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(a.Name), a.Id);
                Assert.IsFalse(string.IsNullOrWhiteSpace(a.Description), a.Id);
                Assert.That(a.Reward, Is.InRange(50, 200), a.Id);   // F-B8
                Assert.GreaterOrEqual(a.Target, 1, a.Id);
                Assert.IsNotNull(a.Metric, a.Id);
            }
        }

        [Test] public void FreshPlayerHasEverythingLocked()
        {
            Assert.IsTrue(_ach.All().All(a => a.State == AchievementState.Locked));
            Assert.AreEqual(0, _ach.ClaimableCount);
            Assert.IsFalse(AchievementService.AnyClaimable(_data));
        }

        [Test] public void ProgressIsClampedAndStateFollows()
        {
            _data.stats.wordsSolved = 4;
            Assert.AreEqual(AchievementState.Claimable, _ach.Status("first_light").State);
            var owl = _ach.Status("night_owl");
            Assert.AreEqual(AchievementState.InProgress, owl.State);
            Assert.AreEqual(4, owl.Current);
            Assert.AreEqual(0.4f, owl.Fraction, 1e-4);
            _data.stats.wordsSolved = 500;
            Assert.AreEqual(10, _ach.Status("night_owl").Current);
        }

        [Test] public void ClaimGrantsSparksExactlyOnce()
        {
            _data.stats.wordsSolved = 1;
            int reward = AchievementDefs.Find("first_light").Reward;
            int published = 0;
            System.Action<SparksChangedEvent> h = _ => published++;
            EventBus.Subscribe(h);
            Assert.AreEqual(ClaimResult.Claimed, _ach.TryClaim("first_light"));
            Assert.AreEqual(reward, _data.sparks);
            Assert.AreEqual(1, _saves);
            Assert.AreEqual(1, published);
            Assert.AreEqual(ClaimResult.AlreadyClaimed, _ach.TryClaim("first_light"));
            Assert.AreEqual(reward, _data.sparks);
            Assert.AreEqual(1, _saves);
            Assert.AreEqual(AchievementState.Claimed, _ach.Status("first_light").State);
            EventBus.Unsubscribe(h);
        }

        [Test] public void CannotClaimIncompleteOrUnknown()
        {
            Assert.AreEqual(ClaimResult.NotComplete, _ach.TryClaim("night_owl"));
            Assert.AreEqual(ClaimResult.Unknown, _ach.TryClaim("nope"));
            Assert.AreEqual(0, _data.sparks);
            Assert.AreEqual(0, _saves);
        }

        [Test] public void ClaimedStaysClaimedEvenIfStatsDrop()
        {
            _data.stats.wordsSolved = 1;
            _ach.TryClaim("first_light");
            _data.stats.wordsSolved = 0;
            var st = _ach.Status("first_light");
            Assert.AreEqual(AchievementState.Claimed, st.State);
            Assert.AreEqual(1f, st.Fraction);
        }

        [Test] public void MetricsReadTheRightStats()
        {
            var s = _data.stats;
            s.bestStreak = 5;
            s.hintsReveal = 1; s.hintsClear = 2; s.hintsSolve = 1;
            s.highestRank = 4;
            s.longestDailyStreak = 3;
            s.daysPlayed = 14;
            s.solvedNoHints = 10;
            foreach (var l in StatsService.Languages) s.GetLanguage(l).count = 1;
            var claimable = new HashSet<string>(_ach.All().Where(a => a.State == AchievementState.Claimable).Select(a => a.Def.Id));
            foreach (var id in new[] { "on_a_roll", "shooting_star", "guiding_lights", "first_constellation", "halfway_heavens",
                                       "rising_moon", "steady_orbit", "clear_skies", "star_traveller" })
                Assert.IsTrue(claimable.Contains(id), id);
            foreach (var id in new[] { "supernova", "sky_legend", "seven_sisters", "first_light" })
                Assert.IsFalse(claimable.Contains(id), id);
        }

        [Test] public void LanguagesOutsideTheLaunchSetDoNotCount()
        {
            _data.stats.GetLanguage("en").count = 3;
            _data.stats.GetLanguage("de").count = 3;
            Assert.AreEqual(1, _ach.Status("star_traveller").Current);
        }

        [Test] public void SortedPutsClaimableFirstAndClaimedLast()
        {
            _data.stats.wordsSolved = 10;
            _ach.TryClaim("first_light");
            var sorted = _ach.Sorted();
            Assert.AreEqual("night_owl", sorted[0].Def.Id);
            Assert.AreEqual("first_light", sorted[sorted.Count - 1].Def.Id);
            Assert.AreEqual(AchievementDefs.All.Count, sorted.Count);
        }

        [Test] public void EndToEnd_EventsUnlockThenClaim()
        {
            var clock = new FakeTime();
            var stats = new StatsService(() => _data, clock, null, 60);
            stats.Attach();
            EventBus.Publish(new WordSolvedEvent("a", 0));
            Assert.AreEqual(1, AchievementService.ClaimableCountOf(_data));
            Assert.AreEqual(ClaimResult.Claimed, _ach.TryClaim("first_light"));
            Assert.AreEqual(0, AchievementService.ClaimableCountOf(_data));
            stats.Detach();
        }

        [Test] public void OldSaveWithoutStatsBlockWorks()
        {
            var old = new PlayerData { stats = null };
            old.GetProgress("en").solved = 12;
            Assert.AreEqual(2, AchievementService.ClaimableCountOf(old));   // first_light + night_owl, seeded from progress
        }

        sealed class FakeTime : ITimeProvider
        {
            public System.DateTime LocalNow { get; set; } = new System.DateTime(2026, 12, 5, 10, 0, 0);
            public System.DateTime UtcNow => LocalNow.ToUniversalTime();
        }
    }
}
