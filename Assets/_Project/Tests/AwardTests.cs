using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Progress;
using WoodWorkshop.Core.Saves;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// What the workshop has achieved. An award falls when the number is reached, it falls
    /// once, and it stays in the save, because an award says what happened and not what is.
    /// </summary>
    [TestFixture]
    public class AwardTests
    {
        ContentDatabase _content;
        CompanyState _company;

        [SetUp]
        public void SetUp()
        {
            var result = ContentLoader.LoadDirectory(
                System.IO.Path.Combine(TestPaths.ProjectRoot, "Assets", "StreamingAssets", "content"));

            Assert.IsFalse(result.HasErrors, string.Join(" | ", result.Issues));
            _content = result.Database;

            _company = new CompanyState(_content, Money.FromEuro(0));
        }

        [Test]
        public void DerErsteDuebelFaelltBeimErstenDuebel()
        {
            _company.Awards.Watch(_company, _content);
            Assert.IsFalse(_company.Awards.Has("first_dowel"), "Der Erfolg faellt ohne Duebel");

            _company.DowelsMade = 1;
            _company.Awards.Watch(_company, _content);

            Assert.IsTrue(_company.Awards.Has("first_dowel"), "Der erste Duebel zaehlt nicht");
            Assert.AreEqual("first_dowel", _company.Awards.Take(), "Niemand sagt es weiter");
            Assert.IsNull(_company.Awards.Take(), "Derselbe Erfolg wird zweimal gesagt");
        }

        [Test]
        public void EinErfolgFaelltNurEinmalUndBleibtLiegen()
        {
            _company.DowelsMade = 600;
            _company.Awards.Watch(_company, _content);

            int got = _company.Awards.Count;
            Assert.Greater(got, 1, "Sechshundert Duebel sind mehr als ein Erfolg");

            // Alles wieder verkauft, die Zahl faellt, der Erfolg bleibt.
            _company.DowelsMade = 0;
            _company.Awards.Watch(_company, _content);

            Assert.AreEqual(got, _company.Awards.Count, "Ein Erfolg geht wieder weg");
            Assert.IsTrue(_company.Awards.Has("dowels_500"));
        }

        [Test]
        public void VonHandUndVonDerMaschineBleibenGetrennt()
        {
            var key = new ItemKey("dowel_8x40", "spruce");

            _company.Made(null, key, 7, true);
            _company.Made(null, key, 13, false);

            Assert.AreEqual(20, Scores.Of(_company, Scores.Dowels));
            Assert.AreEqual(7, Scores.Of(_company, Scores.Hand));
            Assert.AreEqual(13, Scores.Of(_company, Scores.Machine), "Die Maschinen bekommen zu wenig");
        }

        [Test]
        public void JederErfolgNenntEineBekannteZahlUndEinZiel()
        {
            Assert.Greater(_content.Awards.Count, 10, "Es gibt kaum Erfolge");

            for (int i = 0; i < _content.Awards.Count; i++)
            {
                var def = _content.Awards[i];

                Assert.IsTrue(Scores.Known(def.Need), def.Id + " zaehlt " + def.Need);
                Assert.Greater(def.Amount, 0, def.Id + " hat kein Ziel");
                Assert.IsNotEmpty(def.Display, def.Id + " hat keinen Namen");
                Assert.IsNotEmpty(def.Says, def.Id + " hat keine Zeile");
            }
        }

        [Test]
        public void JedeZahlLaesstSichFragen()
        {
            for (int i = 0; i < Scores.All.Length; i++)
                Assert.AreEqual(0, Scores.Of(_company, Scores.All[i]),
                                Scores.All[i] + " faengt nicht bei null an");

            Assert.AreEqual(0, Scores.Of(_company, "gibtsnicht"), "Eine fremde Zahl wirft");
            Assert.IsFalse(Scores.Known("gibtsnicht"));
        }

        [Test]
        public void DieErfolgeUeberlebenDenSpielstand()
        {
            _company.DowelsMade = 12;
            _company.HandMade = 5;
            _company.Clock.ResetTo(4321);
            _company.Awards.Watch(_company, _content);

            Assert.IsTrue(_company.Awards.Has("first_dowel"));

            var back = SaveMapper.FromSave(SaveMapper.ToSave(_company), _content);

            Assert.IsTrue(back.Awards.Has("first_dowel"), "Der Erfolg ist im Spielstand geblieben");
            Assert.AreEqual(4321, back.Awards.When("first_dowel"), "Der Erfolg kennt seine Stunde nicht");
            Assert.AreEqual(5, back.HandMade, "Die Handarbeit ist verloren");
            Assert.IsNull(back.Awards.Take(), "Ein geladener Spielstand meldet alte Erfolge");
        }

        [Test]
        public void EinErfolgVomHostKommtNurFrischZurSprache()
        {
            _company.Clock.ResetTo(1000);

            _company.Awards.Arrive("first_dowel", 10, _company.Clock.Tick);
            Assert.IsTrue(_company.Awards.Has("first_dowel"));
            Assert.IsNull(_company.Awards.Take(), "Ein alter Erfolg wird dem Gast noch angesagt");

            _company.Awards.Arrive("trees_1", 990, _company.Clock.Tick);
            Assert.AreEqual("trees_1", _company.Awards.Take(), "Ein frischer Erfolg bleibt stumm");
        }

        [Test]
        public void DieRaeumeWerdenGezaehltUndDieGarageNicht()
        {
            Assert.AreEqual(0, Scores.Of(_company, Scores.Rooms));

            _company.UnlockedUpgrades.Add("annex");
            _company.UnlockedUpgrades.Add("barn");
            _company.UnlockedUpgrades.Add("quick_feet");

            Assert.AreEqual(2, Scores.Of(_company, Scores.Rooms), "Ein Paar Schuhe ist kein Raum");
        }

        [Test]
        public void EinAlterSpielstandSagtSeineErfolgeNichtAuf()
        {
            _company.DowelsMade = 600;
            _company.DowelsSold = 3;
            _company.TreesFelled = 2;

            // Ein Spielstand von vor den Erfolgen: die Zahlen stehen drin, die Liste ist leer.
            var data = SaveMapper.ToSave(_company);
            data.Awards.Clear();

            var back = SaveMapper.FromSave(data, _content);

            Assert.IsTrue(back.Awards.Has("dowels_500"), "Was erreicht ist, wird nicht nachgetragen");
            Assert.IsTrue(back.Awards.Has("first_sale"));
            Assert.IsNull(back.Awards.Take(), "Der Spielstand liest beim Laden seine Erfolge vor");

            back.TreesFelled = 200;
            back.Awards.Watch(back, _content);

            Assert.AreEqual("trees_200", back.Awards.Take(),
                            "Nach dem Laden faellt kein Erfolg mehr auf");
        }
    }
}
