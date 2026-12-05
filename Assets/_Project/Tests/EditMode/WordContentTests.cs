using System.IO;
using System.Linq;
using Lumi.Data;
using NUnit.Framework;

namespace Lumi.Tests
{
    /// <summary>Validates the real CSV files in the project (F-H3).</summary>
    public class WordContentTests
    {
        const string Dir = "Assets/_Project/Data/Words";

        [TestCase("en")]
        [TestCase("km")]
        [TestCase("fr")]
        [TestCase("es")]
        public void WordFiles_ParseAndValidate(string lang)
        {
            var files = Directory.GetFiles($"{Dir}/{lang}", "*.csv");
            Assert.IsNotEmpty(files);
            var errors = new System.Collections.Generic.List<string>();
            var words = files.SelectMany(f => WordCsv.Parse(lang, File.ReadAllText(f), errors)).ToList();
            errors.AddRange(WordValidator.Validate(words, lang));
            Assert.IsEmpty(errors, string.Join("\n", errors));
            Assert.Greater(words.Count, 0);
        }

        [Test] public void Csv_HandlesQuotesAndCommas()
        {
            var w = WordCsv.Parse("en", "id,rank,answer,clue,fact\nx1,1,owl,\"A bird, wise \"\"and\"\" round\",\n");
            Assert.AreEqual(1, w.Count);
            Assert.AreEqual("OWL", w[0].answer);
            Assert.AreEqual("A bird, wise \"and\" round", w[0].clue);
        }

        [Test] public void Validator_FlagsBadEntries()
        {
            var w = WordCsv.Parse("en", "id,rank,answer,clue\na,1,AB,clue\na,9,GOOD,\n");
            var e = WordValidator.Validate(w, "en");
            Assert.IsTrue(e.Any(x => x.Contains("3–10")));
            Assert.IsTrue(e.Any(x => x.Contains("duplicate id")));
            Assert.IsTrue(e.Any(x => x.Contains("empty clue")));
            Assert.IsTrue(e.Any(x => x.Contains("rank")));
        }
    }
}
