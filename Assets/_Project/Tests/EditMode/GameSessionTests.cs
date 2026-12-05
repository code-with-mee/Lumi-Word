using System.Collections.Generic;
using System.Linq;
using Lumi.Core;
using Lumi.Data;
using Lumi.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Lumi.Tests
{
    public class GameSessionTests
    {
        GameConfig _cfg;
        [SetUp] public void SetUp() => _cfg = ScriptableObject.CreateInstance<GameConfig>();
        [TearDown] public void TearDown() => Object.DestroyImmediate(_cfg);

        static WordEntry Word(string answer, string lang = "en") =>
            new() { id = "t-" + answer, lang = lang, rank = 1, answer = answer, clue = "c", tiles = TileSplitter.Split(lang, answer) };

        GameSession Start(string answer, int seed = 1, string lang = "en") =>
            GameSession.Start(Word(answer, lang), new CurrentWord(), _cfg, new System.Random(seed));

        static int FreeIndexOf(GameSession g, string tile) =>
            Enumerable.Range(0, g.Dock.Count).First(i => g.Dock[i] == tile && !g.IsDockUsed(i));

        void Spell(GameSession g, IEnumerable<string> tiles) { foreach (var t in tiles) Assert.IsTrue(g.Place(FreeIndexOf(g, t))); }

        [Test] public void Dock_HasTwelveTiles_AndCanSpellAnswer()
        {
            var g = Start("BEACON");
            Assert.AreEqual(12, g.Dock.Count);
            Assert.IsTrue(DockGenerator.CanSpell(g.Word.tiles, g.Dock));
        }

        [Test] public void EveryWord_CanBeSpelled_ForManySeeds()
        {
            foreach (var w in new[] { "OWL", "UMBRELLA", "BALLOON", "COMPASS", "DOLPHIN" })
                for (int seed = 0; seed < 50; seed++)
                    Assert.IsTrue(DockGenerator.CanSpell(Word(w).tiles, Start(w, seed).Dock), $"{w} seed {seed}");
        }

        [Test] public void CorrectSpelling_IsCorrect()
        {
            var g = Start("FERRY");
            Spell(g, g.Word.tiles);
            Assert.AreEqual(CheckResult.Correct, g.Check());
        }

        [Test] public void WrongSpelling_IsWrong_AndKeepsTiles()
        {
            var g = Start("OWL");
            Spell(g, new[] { "L", "W", "O" });
            Assert.AreEqual(CheckResult.Wrong, g.Check());
            Assert.IsTrue(g.IsFull);
        }

        [Test] public void PlaceReturnErase_NeverLosesOrDuplicatesTiles()
        {
            var g = Start("BEACON", 3);
            var rng = new System.Random(9);
            for (int step = 0; step < 500; step++)
            {
                int op = rng.Next(4);
                if (op == 0) g.Place(rng.Next(g.Dock.Count));
                else if (op == 1) g.ReturnSlot(rng.Next(g.SlotCount));
                else if (op == 2) g.Erase();
                else g.Shuffle(rng);
                var used = g.State.slots.Where(s => s >= 0).ToList();
                Assert.AreEqual(used.Count, used.Distinct().Count(), "a dock tile is in two slots");
                Assert.IsTrue(used.All(i => i < g.Dock.Count));
                Assert.IsTrue(DockGenerator.CanSpell(g.Word.tiles, g.Dock));
            }
        }

        [Test] public void Shuffle_KeepsPlacedLetters()
        {
            var g = Start("PLANET");
            Spell(g, new[] { "P", "L", "A" });
            g.Shuffle(new System.Random(5));
            Assert.AreEqual("P", g.SlotTile(0)); Assert.AreEqual("L", g.SlotTile(1)); Assert.AreEqual("A", g.SlotTile(2));
        }

        [Test] public void Reveal_PlacesCorrectTile_ThatEraseCannotRemove()
        {
            var g = Start("CANDLE");
            Spell(g, new[] { "D" });              // wrong letter in slot 0
            int s = g.RevealOne();
            Assert.AreEqual(0, s);
            Assert.AreEqual("C", g.SlotTile(0));
            Assert.IsTrue(g.IsSlotHinted(0));
            Assert.IsFalse(g.Erase());
            Assert.AreEqual(1, g.State.hintsUsed);
        }

        [Test] public void RevealAll_SolvesWord()
        {
            var g = Start("GALAXY");
            while (g.RevealOne() >= 0) { }
            Assert.AreEqual(CheckResult.Correct, g.Check());
        }

        [Test] public void SavedState_IsResumed()
        {
            var w = Word("ISLAND");
            var state = new CurrentWord();
            var g = GameSession.Start(w, state, _cfg, new System.Random(1));
            Spell(g, new[] { "I", "S" });
            var dock = new List<string>(state.dock);
            var g2 = GameSession.Start(w, state, _cfg, new System.Random(99));
            CollectionAssert.AreEqual(dock, g2.Dock);
            Assert.AreEqual("I", g2.SlotTile(0)); Assert.AreEqual("S", g2.SlotTile(1));
        }

        [Test] public void Khmer_UsesClusterTiles_AndSmallerDock()
        {
            var g = Start("សាលារៀន", 1, "km");
            Assert.AreEqual(4, g.SlotCount);          // សា លា រៀ ន (automatic split)
            Assert.LessOrEqual(g.Dock.Count, _cfg.khmerDockMax);
            Spell(g, g.Word.tiles);
            Assert.AreEqual(CheckResult.Correct, g.Check());
        }
    
        [Test] public void Erase_AfterStateCleared_DoesNotThrow()
        {
            var g = Start("OWL");
            Spell(g, g.Word.tiles);
            g.State.Clear();                       // what MarkSolved does to the saved word
            Assert.IsFalse(g.Erase());
            Assert.AreEqual(CheckResult.Incomplete, g.Check());
        }
    
        [Test] public void FrenchAndSpanishDocks_HaveNoAccentedDecoys()
        {
            foreach (var lang in new[] { "fr", "es" })
                for (int seed = 0; seed < 40; seed++)
                {
                    var g = Start("MAISON", seed, lang);
                    Assert.IsTrue(g.Dock.All(t => System.Text.RegularExpressions.Regex.IsMatch(t, "^[A-ZÑ]$")), $"{lang}: {string.Join(" ", g.Dock)}");
                }
        }
    }
}
