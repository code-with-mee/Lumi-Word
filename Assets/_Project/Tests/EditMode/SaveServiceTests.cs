using System.IO;
using Lumi.Core;
using NUnit.Framework;

namespace Lumi.Tests
{
    public class SaveServiceTests
    {
        string _dir;

        [SetUp] public void SetUp() { _dir = Path.Combine(Path.GetTempPath(), "lumi-save-" + System.Guid.NewGuid()); }
        [TearDown] public void TearDown() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

        [Test] public void NewSave_HasDefaults()
        {
            var s = new SaveService(_dir); var d = s.Load();
            Assert.AreEqual("en", d.language);
            Assert.AreEqual(5, d.hints.freeLeft);
        }

        [Test] public void SaveThenLoad_RoundTrips()
        {
            var s = new SaveService(_dir); var d = s.Load();
            d.sparks = 1240; d.language = "km"; d.GetProgress("km").solved = 7;
            d.GetProgress("km").current.wordId = "km-0008";
            s.Save();
            var d2 = new SaveService(_dir).Load();
            Assert.AreEqual(1240, d2.sparks);
            Assert.AreEqual("km", d2.language);
            Assert.AreEqual(7, d2.GetProgress("km").solved);
            Assert.AreEqual("km-0008", d2.GetProgress("km").current.wordId);
        }

        [Test] public void CorruptMainFile_FallsBackToBackup()
        {
            var s = new SaveService(_dir); var d = s.Load();
            d.sparks = 10; s.Save();
            d.sparks = 20; s.Save();                       // backup now holds 10
            File.WriteAllText(Path.Combine(_dir, "save.json"), "{ not json");
            var d2 = new SaveService(_dir).Load();
            Assert.AreEqual(10, d2.sparks);
        }

        [Test] public void Reset_ClearsEverything()
        {
            var s = new SaveService(_dir); var d = s.Load(); d.sparks = 99; s.Save();
            s.ResetAll();
            Assert.AreEqual(0, new SaveService(_dir).Load().sparks);
        }
    }
}
