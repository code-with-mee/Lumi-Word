using Lumi.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumi.Tests
{
    public class LocTests
    {
        const string Json = @"{ ""entries"": [
            { ""en"": ""Next word"", ""fr"": ""Mot suivant"", ""es"": ""Siguiente palabra"", ""km"": ""ពាក្យបន្ទាប់"" },
            { ""en"": ""Word {0} of {1}"", ""fr"": ""Mot {0} sur {1}"", ""es"": ""Palabra {0} de {1}"", ""km"": ""ពាក្យទី {0}/{1}"" },
            { ""en"": ""You have {0:N0} sparks"", ""fr"": ""Tu as {0:N0} étincelles"", ""es"": ""Tienes {0:N0} chispas"", ""km"": """" },
            { ""en"": ""Broken {0}"", ""fr"": ""Cassé {1}"", ""es"": ""Roto {0}"", ""km"": ""{0}"" },
            { ""en"": ""Star map"", ""fr"": ""Carte des étoiles"", ""es"": ""Mapa estelar"", ""km"": ""ផែនទីផ្កាយ"" },
            { ""en"": ""Stargazer"", ""fr"": ""Rêveur d'étoiles"", ""es"": ""Soñador de estrellas"", ""km"": ""អ្នកសម្លឹងផ្កាយ"" }
        ] }";

        [SetUp] public void SetUp() { Loc.LoadJson(Json); Loc.LanguageOverride = "en"; }
        [TearDown] public void TearDown() { Loc.LanguageOverride = null; Loc.Reload(); }

        [Test] public void EnglishReturnsSource() => Assert.AreEqual("Next word", Loc.T("Next word"));

        [Test] public void TranslatesForCurrentLanguage()
        {
            Loc.LanguageOverride = "fr"; Assert.AreEqual("Mot suivant", Loc.T("Next word"));
            Loc.LanguageOverride = "es"; Assert.AreEqual("Siguiente palabra", Loc.T("Next word"));
            Loc.LanguageOverride = "km"; Assert.AreEqual("ពាក្យបន្ទាប់", Loc.T("Next word"));
        }

        [Test] public void UnknownKeyFallsBackToEnglish()
        {
            Loc.LanguageOverride = "fr";
            Assert.AreEqual("Not in the table", Loc.T("Not in the table"));
            Assert.AreEqual("", Loc.T(null));
        }

        [Test] public void EmptyTranslationFallsBackToEnglish()
        {
            Loc.LanguageOverride = "km";
            Assert.AreEqual("You have 5 sparks", Loc.F("You have {0:N0} sparks", 5));
        }

        [Test] public void UnknownLanguageFallsBackToEnglish()
        {
            Loc.LanguageOverride = "de";
            Assert.AreEqual("Next word", Loc.T("Next word"));
        }

        [Test] public void FormatsArguments()
        {
            Assert.AreEqual("Word 3 of 60", Loc.F("Word {0} of {1}", 3, 60));
            Loc.LanguageOverride = "es"; Assert.AreEqual("Palabra 3 de 60", Loc.F("Word {0} of {1}", 3, 60));
            Loc.LanguageOverride = "km"; Assert.AreEqual("ពាក្យទី 3/60", Loc.F("Word {0} of {1}", 3, 60));
        }

        [Test] public void FormatsNumbersPerLanguage()
        {
            Assert.AreEqual("You have 1,234 sparks", Loc.F("You have {0:N0} sparks", 1234));
            Loc.LanguageOverride = "fr"; Assert.AreEqual("Tu as 1 234 étincelles", Loc.F("You have {0:N0} sparks", 1234));
            Loc.LanguageOverride = "es"; Assert.AreEqual("Tienes 1.234 chispas", Loc.F("You have {0:N0} sparks", 1234));
        }

        [Test] public void BrokenTranslationFallsBackToEnglishFormat()
        {
            Loc.LanguageOverride = "fr";                      // "Cassé {1}" has no argument 1
            Assert.AreEqual("Broken 7", Loc.F("Broken {0}", 7));
        }

        [Test] public void RankNamesAreTranslated()
        {
            Loc.LanguageOverride = "fr";
            Assert.AreEqual("Rêveur d'étoiles", Loc.Rank(1));
        }

        [Test] public void ApplyTranslatesAndReapplies()
        {
            var root = new VisualElement();
            var title = new Label("Star map");
            var button = new Button { text = "Next word" };
            var dynamicLabel = new Label("12 sparks");     // not a source string: left alone
            root.Add(title); root.Add(button); root.Add(dynamicLabel);

            Loc.LanguageOverride = "fr";
            Loc.Apply(root);
            Assert.AreEqual("Carte des étoiles", title.text);
            Assert.AreEqual("Mot suivant", button.text);
            Assert.AreEqual("12 sparks", dynamicLabel.text);
            Assert.IsFalse(root.ClassListContains(Loc.KhmerFontClass));

            Loc.LanguageOverride = "km";                     // language switch: the English source is remembered
            Loc.Apply(root);
            Assert.AreEqual("ផែនទីផ្កាយ", title.text);
            Assert.AreEqual("ពាក្យបន្ទាប់", button.text);
            Assert.IsTrue(root.ClassListContains(Loc.KhmerFontClass));

            Loc.LanguageOverride = "en";
            Loc.Apply(root);
            Assert.AreEqual("Star map", title.text);
            Assert.AreEqual("Next word", button.text);
            Assert.IsFalse(root.ClassListContains(Loc.KhmerFontClass));
        }

        [Test] public void ApplyKeepsTextsSetByCode()
        {
            var root = new VisualElement();
            var label = new Label("Star map");
            root.Add(label);
            Loc.LanguageOverride = "es";
            Loc.Apply(root);
            label.text = Loc.F("Word {0} of {1}", 2, 9);    // code changes the text after Apply
            Loc.Apply(root);
            Assert.AreEqual("Palabra 2 de 9", label.text);

            label.text = "Next word";                        // code puts a new English source in: it is picked up
            Loc.Apply(root);
            Assert.AreEqual("Siguiente palabra", label.text);
        }

        [Test] public void ApplyLeavesForeignUserDataAlone()
        {
            var root = new VisualElement();
            var label = new Label("Star map") { userData = 42 };
            root.Add(label);
            Loc.LanguageOverride = "fr";
            Loc.Apply(root);
            Assert.AreEqual("Star map", label.text);
            Assert.AreEqual(42, label.userData);
        }

        [Test] public void ShippedTableParsesAndCoversEveryLanguage()
        {
            Loc.Reload();                                      // real Resources/Loc/strings.json
            var asset = Resources.Load<TextAsset>(Loc.ResourcePath);
            Assert.IsNotNull(asset, "Assets/_Project/Resources/Loc/strings.json is missing");
            Assert.Greater(Loc.Count, 100);
            foreach (var lang in new[] { "fr", "es", "km" })
            {
                Loc.LanguageOverride = lang;
                Assert.AreNotEqual("Next word", Loc.T("Next word"), lang);
                Assert.AreNotEqual("Stargazer", Loc.Rank(1), lang);
            }
        }
    }
}
