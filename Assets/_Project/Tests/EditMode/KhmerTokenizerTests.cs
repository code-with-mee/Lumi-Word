using Lumi.Data;
using NUnit.Framework;

namespace Lumi.Tests
{
    public class KhmerTokenizerTests
    {
        [TestCase("ទឹក", new[] { "ទឹ", "ក" })]
        [TestCase("ក្រុម", new[] { "ក្រុ", "ម" })]
        [TestCase("ផ្ទះ", new[] { "ផ្ទះ" })]
        [TestCase("ស្ត្រី", new[] { "ស្ត្រី" })]
        [TestCase("សៀវភៅ", new[] { "សៀ", "វ", "ភៅ" })]
        [TestCase("ខ្យល់", new[] { "ខ្យ", "ល់" })]
        public void SplitsIntoClusters(string word, string[] expected) =>
            CollectionAssert.AreEqual(expected, KhmerTokenizer.Split(word));

        [Test] public void ClustersAlwaysJoinBack()
        {
            foreach (var w in new[] { "ព្រះអាទិត្យ", "សាលារៀន", "ទន្លេ", "សមុទ្រ", "ដើមឈើ", "ព្រះចន្ទ" })
                Assert.AreEqual(w, string.Concat(KhmerTokenizer.Split(w)), w);
        }

        [Test] public void ManualTilesOverrideAutomaticSplit() =>
            CollectionAssert.AreEqual(new[] { "សា", "លា", "រៀន" }, TileSplitter.Split("km", "សាលារៀន", "សា|លា|រៀន"));
    }
}
