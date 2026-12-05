using System.IO;
using Lumi.Core;
using Lumi.Gameplay;
using NUnit.Framework;

namespace Lumi.Tests
{
    public class TextScaleRulesTests
    {
        [Test] public void Sizes_MapToSavedScales()
        {
            Assert.AreEqual(0.9f, TextScaleRules.ScaleOf(TextSize.Small), 1e-6f);
            Assert.AreEqual(1f, TextScaleRules.ScaleOf(TextSize.Normal), 1e-6f);
            Assert.AreEqual(1.15f, TextScaleRules.ScaleOf(TextSize.Large), 1e-6f);
        }

        [Test] public void Scales_RoundTripToSizesAndClasses()
        {
            foreach (TextSize s in System.Enum.GetValues(typeof(TextSize)))
                Assert.AreEqual(s, TextScaleRules.SizeOf(TextScaleRules.ScaleOf(s)));
            Assert.AreEqual("text-s", TextScaleRules.ClassOf(0.9f));
            Assert.AreEqual("text-m", TextScaleRules.ClassOf(1f));
            Assert.AreEqual("text-l", TextScaleRules.ClassOf(1.15f));
        }

        [Test] public void OddValues_SnapToNearestOrNormal()
        {
            Assert.AreEqual(TextSize.Normal, TextScaleRules.SizeOf(0f));          // missing field in a broken save
            Assert.AreEqual(TextSize.Normal, TextScaleRules.SizeOf(float.NaN));
            Assert.AreEqual(TextSize.Normal, TextScaleRules.SizeOf(-1f));
            Assert.AreEqual(TextSize.Small, TextScaleRules.SizeOf(0.5f));
            Assert.AreEqual(TextSize.Large, TextScaleRules.SizeOf(1.4f));
            Assert.AreEqual(TextSize.Normal, TextScaleRules.SizeOf(1.05f));
        }

        [Test] public void Labels()
        {
            Assert.AreEqual("Small", TextScaleRules.LabelOf(TextSize.Small));
            Assert.AreEqual("Normal", TextScaleRules.LabelOf(TextSize.Normal));
            Assert.AreEqual("Large", TextScaleRules.LabelOf(TextSize.Large));
        }
    }

    public class SettingsPersistenceTests
    {
        string _dir;

        [SetUp] public void SetUp() { _dir = Path.Combine(Path.GetTempPath(), "lumi-settings-" + System.Guid.NewGuid()); }
        [TearDown] public void TearDown() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

        [Test] public void Defaults()
        {
            var s = new SaveService(_dir).Load().settings;
            Assert.IsTrue(s.music); Assert.IsTrue(s.sfx); Assert.IsTrue(s.vibration);
            Assert.IsTrue(s.reminder); Assert.IsFalse(s.reducedMotion);
            Assert.AreEqual(1f, s.textScale, 1e-6f);
        }

        [Test] public void AllToggles_RoundTrip()
        {
            var save = new SaveService(_dir); var d = save.Load();
            d.settings.music = false; d.settings.sfx = false; d.settings.vibration = false;
            d.settings.reminder = false; d.settings.reducedMotion = true;
            d.settings.textScale = TextScaleRules.ScaleOf(TextSize.Large);
            d.flags.tutorialDone = false;
            save.Save();
            var s = new SaveService(_dir).Load().settings;
            Assert.IsFalse(s.music); Assert.IsFalse(s.sfx); Assert.IsFalse(s.vibration);
            Assert.IsFalse(s.reminder); Assert.IsTrue(s.reducedMotion);
            Assert.AreEqual(TextSize.Large, TextScaleRules.SizeOf(s.textScale));
        }

        [Test] public void OldSave_WithoutNewFields_LoadsDefaults()
        {
            Directory.CreateDirectory(_dir);
            File.WriteAllText(Path.Combine(_dir, "save.json"),
                "{\"version\":1,\"language\":\"fr\",\"sparks\":40,\"settings\":{\"music\":false,\"sfx\":true}}");
            var d = new SaveService(_dir).Load();
            Assert.AreEqual("fr", d.language);
            Assert.IsFalse(d.settings.music);
            Assert.IsFalse(d.settings.reducedMotion);
            Assert.AreEqual(TextSize.Normal, TextScaleRules.SizeOf(d.settings.textScale));
        }

        [Test] public void HowToPlay_ClearsTutorialFlag()
        {
            var save = new SaveService(_dir); var d = save.Load();
            d.flags.tutorialDone = true; save.Save();
            d.flags.tutorialDone = false; save.Save();       // what Settings > How to play does
            Assert.IsFalse(new SaveService(_dir).Load().flags.tutorialDone);
        }

        [Test] public void Reset_RestoresDefaultSettings()
        {
            var save = new SaveService(_dir); var d = save.Load();
            d.settings.reducedMotion = true; d.settings.music = false; save.Save();
            save.ResetAll();
            Assert.IsFalse(save.Data.settings.reducedMotion);
            Assert.IsTrue(save.Data.settings.music);
        }
    }

    public class CuePlannerTests
    {
        [Test] public void SameCue_WithinWindow_PlaysOnce()
        {
            var p = new CuePlanner();
            Assert.IsTrue(p.TryPlan("wrong", 1.00f, out _));
            Assert.IsFalse(p.TryPlan("wrong", 1.01f, out _));         // WrongAnswerEvent + UiCueEvent("wrong")
            Assert.IsTrue(p.TryPlan("wrong", 1.50f, out _));
        }

        [Test] public void DifferentCues_AreIndependent()
        {
            var p = new CuePlanner();
            Assert.IsTrue(p.TryPlan("tap", 0f, out _));
            Assert.IsTrue(p.TryPlan("place", 0f, out _));
        }

        [Test] public void CoinAndRankUp_PlayAfterSolved()
        {
            var p = new CuePlanner();
            p.TryPlan("solved", 2f, out var solvedAt);
            p.TryPlan("coin", 2f, out var coinAt);
            p.TryPlan("rankup", 2f, out var rankAt);
            Assert.AreEqual(2f, solvedAt, 1e-5f);
            Assert.Greater(coinAt, solvedAt);
            Assert.Greater(rankAt, coinAt);
        }

        [Test] public void EmptyCue_IsIgnored()
        {
            Assert.IsFalse(new CuePlanner().TryPlan(null, 0f, out _));
            Assert.IsFalse(new CuePlanner().TryPlan("", 0f, out _));
        }

        [Test] public void Sparks_CoinOnlyOnIncrease()
        {
            var p = new CuePlanner();
            Assert.IsNull(p.OnSparks(100));           // first value is the baseline
            Assert.AreEqual("coin", p.OnSparks(125));
            Assert.IsNull(p.OnSparks(95));            // spent on a hint
            Assert.IsNull(p.OnSparks(95));
            Assert.AreEqual("coin", p.OnSparks(96));
            p.SetSparksBaseline(0);                   // reset progress
            Assert.AreEqual("coin", p.OnSparks(25));
        }

        [Test] public void HintAndHaptics_Mapping()
        {
            Assert.AreEqual("hint", CuePlanner.ForHint("reveal"));
            Assert.AreEqual("hint", CuePlanner.ForHint("solve"));
            Assert.AreEqual("erase", CuePlanner.ForHint("clear"));
            Assert.AreEqual(HapticKind.Error, CuePlanner.HapticFor("wrong"));
            Assert.AreEqual(HapticKind.Success, CuePlanner.HapticFor("solved"));
            Assert.AreEqual(HapticKind.Light, CuePlanner.HapticFor("place"));
            Assert.AreEqual(HapticKind.None, CuePlanner.HapticFor("tap"));
        }
    }

    public class SoundSynthTests
    {
        [Test] public void EveryCue_IsShortAudibleAndInRange()
        {
            foreach (var name in SoundSynth.CueNames)
            {
                var s = SoundSynth.Cue(name);
                Assert.IsNotNull(s, name);
                Assert.Greater(s.Length, 0, name);
                Assert.LessOrEqual(s.Length, SoundSynth.SampleRate * 2.5, name + " too long");
                float peak = 0f;
                foreach (var v in s)
                {
                    Assert.IsFalse(float.IsNaN(v) || float.IsInfinity(v), name);
                    peak = System.Math.Max(peak, System.Math.Abs(v));
                }
                Assert.Greater(peak, 0.1f, name + " silent");
                Assert.LessOrEqual(peak, 1f, name + " clips");
            }
        }

        [Test] public void Cues_EndNearSilence()
        {
            foreach (var name in SoundSynth.CueNames)
            {
                var s = SoundSynth.Cue(name);
                Assert.Less(System.Math.Abs(s[s.Length - 1]), 0.05f, name + " ends with a click");
            }
        }

        [Test] public void UnknownCue_IsNull() => Assert.IsNull(SoundSynth.Cue("nope"));

        [Test] public void Synthesis_IsDeterministic()
        {
            CollectionAssert.AreEqual(SoundSynth.Cue("place"), SoundSynth.Cue("place"));
            CollectionAssert.AreEqual(SoundSynth.Cue("shuffle"), SoundSynth.Cue("shuffle"));
        }

        [Test] public void MusicLoop_HasLengthAndLoopsSeamlessly()
        {
            const int rate = 8000;                                // low rate keeps the test fast
            var m = SoundSynth.MusicLoop(rate);
            Assert.AreEqual(SoundSynth.MusicSeconds * rate, m.Length);
            float peak = 0f, maxStep = 0f;
            for (int i = 0; i < m.Length; i++)
            {
                peak = System.Math.Max(peak, System.Math.Abs(m[i]));
                if (i > 0) maxStep = System.Math.Max(maxStep, System.Math.Abs(m[i] - m[i - 1]));
            }
            Assert.Greater(peak, 0.2f);
            Assert.LessOrEqual(peak, 1f);
            float wrapStep = System.Math.Abs(m[0] - m[m.Length - 1]);
            Assert.LessOrEqual(wrapStep, maxStep + 1e-4f, "jump at the loop point");
        }
    }
}
