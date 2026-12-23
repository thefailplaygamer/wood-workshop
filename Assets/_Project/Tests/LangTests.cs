using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// The tables themselves. A missing word is not a crash, it is a sentence in the wrong
    /// language, and that is exactly the kind of thing a test catches and a playthrough does
    /// not.
    /// </summary>
    [TestFixture]
    public class LangTests
    {
        static string Folder =>
            Path.Combine(TestPaths.ProjectRoot, "Assets", "StreamingAssets", "content");

        [TearDown]
        public void After() => Lang.Clear();

        [Test]
        public void EnglischIstDieGrundlageUndLiegtDa()
        {
            var words = ContentLoader.LoadLanguage(Folder, Lang.Base);

            Assert.Greater(words.Count, 100, "Die englische Tabelle ist zu kurz");
            Assert.IsTrue(words.ContainsKey("menu.start"), "Der Startknopf hat kein Wort");
        }

        /// <summary>
        /// Every language carries every key. A half translated table shows English in the
        /// middle of a German sentence, and that is the kind of gap you see at once.
        /// </summary>
        [Test]
        public void JedeSpracheKenntJedesWort()
        {
            var ground = ContentLoader.LoadLanguage(Folder, Lang.Base);

            foreach (string code in ContentLoader.Languages(Folder))
            {
                if (code == Lang.Base) continue;

                var words = ContentLoader.LoadLanguage(Folder, code);
                var missing = new List<string>();
                var extra = new List<string>();

                foreach (var pair in ground)
                    if (!words.ContainsKey(pair.Key)) missing.Add(pair.Key);

                foreach (var pair in words)
                    if (!ground.ContainsKey(pair.Key)) extra.Add(pair.Key);

                Assert.IsEmpty(missing, code + " fehlen Worte: " + string.Join(", ", missing));
                Assert.IsEmpty(extra, code + " hat Worte, die es nicht gibt: " +
                                      string.Join(", ", extra));
            }
        }

        /// <summary>
        /// The holes have to match. A German sentence with one hole and an English one with two
        /// would swallow a number, and nobody would notice until somebody reads it.
        /// </summary>
        [Test]
        public void DieLueckenPassenZusammen()
        {
            var ground = ContentLoader.LoadLanguage(Folder, Lang.Base);

            foreach (string code in ContentLoader.Languages(Folder))
            {
                if (code == Lang.Base) continue;

                var words = ContentLoader.LoadLanguage(Folder, code);

                foreach (var pair in ground)
                {
                    string other;
                    if (!words.TryGetValue(pair.Key, out other)) continue;

                    Assert.AreEqual(Holes(pair.Value), Holes(other),
                                    code + " hat andere Luecken bei " + pair.Key);
                }
            }
        }

        static int Holes(string text)
        {
            int most = -1;

            for (int i = 0; i + 2 < text.Length; i++)
            {
                if (text[i] != '{') continue;

                int digit = text[i + 1] - '0';
                if (digit < 0 || digit > 9 || text[i + 2] != '}') continue;

                if (digit > most) most = digit;
            }

            return most + 1;
        }

        [Test]
        public void EinFehlendesWortZeigtEnglischUndNichtLeere()
        {
            Lang.Lay(new Dictionary<string, string> { { "a", "English" }, { "b", "Second" } });
            Lang.Use("de", new Dictionary<string, string> { { "a", "Deutsch" } });

            Assert.AreEqual("Deutsch", Lang.T("a"));
            Assert.AreEqual("Second", Lang.T("b"), "Das fehlende Wort kommt nicht auf Englisch");
            Assert.AreEqual("c", Lang.T("c"), "Ein Wort, das es nirgends gibt, soll sich zeigen");
            Assert.AreEqual("de", Lang.Current);
        }

        [Test]
        public void LueckenWerdenGefuelltUndEineKaputteZeileWirftNicht()
        {
            Lang.Lay(new Dictionary<string, string>
            {
                { "x", "{0} of {1}" },
                { "broken", "{0} and {" }
            });
            Lang.Use(Lang.Base, null);

            Assert.AreEqual("3 of 7", Lang.T("x", 3, 7));
            Assert.AreEqual("{0} and {", Lang.T("broken", 1), "Eine kaputte Zeile nimmt das Spiel mit");
        }

        /// <summary>A name from the content data wins over an English table entry.</summary>
        [Test]
        public void DerInhaltBringtSeinenNamenMit()
        {
            Lang.Lay(new Dictionary<string, string> { { "item.thing", "Thing" } });
            Lang.Use(Lang.Base, null);

            Assert.AreEqual("Written", Lang.Of("item.thing", "Written"));
            Assert.AreEqual("Thing", Lang.Of("item.thing", null));

            Lang.Use("de", new Dictionary<string, string> { { "item.thing", "Ding" } });
            Assert.AreEqual("Ding", Lang.Of("item.thing", "Written"),
                            "Die Uebersetzung muss den JSON-Namen schlagen");
        }

        /// <summary>
        /// The English name of a thing stands in its content file and in the table. In English
        /// the file wins, so a text that is only changed in the table changes nothing.
        /// </summary>
        [Test]
        public void InhaltUndTabelleSagenDasselbe()
        {
            var content = ContentLoader.LoadDirectory(Folder).Database;
            var english = ContentLoader.LoadLanguage(Folder, "en");
            var apart = new List<string>();

            void Same(string key, string written)
            {
                string word;
                if (string.IsNullOrEmpty(written) || !english.TryGetValue(key, out word)) return;
                if (word != written) apart.Add(key);
            }

            foreach (var pair in content.Items) Same("item." + pair.Key, pair.Value.Name);

            foreach (var pair in content.Machines)
            {
                Same("machine." + pair.Key, pair.Value.Name);
                Same("machine." + pair.Key + ".note", pair.Value.Note);
            }

            foreach (var pair in content.Belts)
            {
                Same("belt." + pair.Key, pair.Value.Name);
                Same("belt." + pair.Key + ".note", pair.Value.Note);
            }

            foreach (var pair in content.Upgrades)
            {
                Same("upgrade." + pair.Key, pair.Value.Name);
                Same("upgrade." + pair.Key + ".note", pair.Value.Note);
            }

            Assert.IsEmpty(apart, "Datei und Tabelle gehen auseinander: " + string.Join(", ", apart));
        }

        /// <summary>
        /// Everything the content data carries a name for has one in the tables too, because a
        /// German workshop selling an English "Squared timber" would be the gap you see first.
        /// </summary>
        [Test]
        public void JederInhaltHatEinWort()
        {
            var content = ContentLoader.LoadDirectory(Folder).Database;
            var german = ContentLoader.LoadLanguage(Folder, "de");

            var missing = new List<string>();

            foreach (var pair in content.Woods)
            {
                if (!german.ContainsKey("wood." + pair.Key)) missing.Add("wood." + pair.Key);
                if (!german.ContainsKey("wood." + pair.Key + ".prefix"))
                    missing.Add("wood." + pair.Key + ".prefix");
            }

            foreach (var pair in content.Items)
                if (!german.ContainsKey("item." + pair.Key)) missing.Add("item." + pair.Key);

            foreach (var pair in content.Machines)
                if (!german.ContainsKey("machine." + pair.Key)) missing.Add("machine." + pair.Key);

            foreach (var pair in content.Belts)
            {
                if (!german.ContainsKey("belt." + pair.Key)) missing.Add("belt." + pair.Key);
                if (!german.ContainsKey("belt." + pair.Key + ".note"))
                    missing.Add("belt." + pair.Key + ".note");
            }

            foreach (var pair in content.Upgrades)
            {
                if (!german.ContainsKey("upgrade." + pair.Key)) missing.Add("upgrade." + pair.Key);
                if (!german.ContainsKey("upgrade." + pair.Key + ".note"))
                    missing.Add("upgrade." + pair.Key + ".note");
            }

            Assert.IsEmpty(missing, "Ohne deutsches Wort: " + string.Join(", ", missing));
        }
    }
}
