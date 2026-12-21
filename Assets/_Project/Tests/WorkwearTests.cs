using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// What the clothes are worth. An apron with pockets is kilos, a master's apron is pace,
    /// and nothing counts that the workshop has not earned, whatever stands in the look.
    /// </summary>
    [TestFixture]
    public class WorkwearTests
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

        static string Packed(string apron, string hat) =>
            "0,0,0,0,0,0,0," + apron + "," + hat;

        [Test]
        public void DieLeinenschuerzeTraegtMehr()
        {
            var me = _company.Crew.Me;
            float bare = _company.LimitFor(me);

            me.Appearance = Packed("apron_canvas", "");

            Assert.AreEqual(bare + 2f, _company.LimitFor(me), 0.001f,
                            "Die Taschen der Leinenschuerze zaehlen nicht");
        }

        [Test]
        public void WasNichtVerdientIstWirktNicht()
        {
            var me = _company.Crew.Me;
            me.Appearance = Packed("apron_master", "");

            Assert.AreEqual(1f, Workwear.Factor(_content, _company, me.Appearance, Workwear.Hand),
                            0.001f, "Eine Schuerze ohne Ruf darf nichts bringen");

            _company.Reputation = 40;

            Assert.Greater(Workwear.Factor(_content, _company, me.Appearance, Workwear.Hand), 1f,
                           "Mit dem Ruf muss sie wirken");
        }

        [Test]
        public void ZweiStueckeZaehlenZusammen()
        {
            _company.Reputation = 40;
            _company.DowelsSold = 5000;

            string both = Packed("apron_master", "cap_straw");

            float one = Workwear.Factor(_content, _company, Packed("apron_master", ""), Workwear.Hand);
            float two = Workwear.Factor(_content, _company, both, Workwear.Hand);

            Assert.Greater(two, one, "Hut und Schuerze zusammen muessen mehr sein als die Schuerze");
        }

        [Test]
        public void OhneKleidungBleibtAllesWieEsWar()
        {
            Assert.AreEqual(0f, Workwear.Kilos(_content, _company, ""), 0.001f);
            Assert.AreEqual(1f, Workwear.Factor(_content, _company, "", Workwear.Hand), 0.001f);
            Assert.AreEqual(1f, Workwear.Factor(_content, _company, null, Workwear.Fell), 0.001f);
        }

        [Test]
        public void JedeWirkungHatEinenSatz()
        {
            foreach (var pair in _content.Cosmetics)
            {
                var def = pair.Value;
                if (string.IsNullOrEmpty(def.Effect)) continue;

                Assert.IsNotEmpty(def.Says, def.Id + " sagt nicht, was es tut");
            }
        }

        [Test]
        public void DieVorlageLaesstWegWasFehlt()
        {
            var preset = _content.Preset("master");
            Assert.IsNotNull(preset, "Die Vorlage des Meisters fehlt");

            var look = Cosmetics.Of(_content, _company, preset);

            Assert.AreEqual("", look.Apron, "Die Meisterschuerze gehoert noch nicht hierher");
            Assert.AreEqual(3, look.Build, "Der Rest der Vorlage muss ankommen");
        }

        [Test]
        public void MitDemRufKommtDieVorlageGanzAn()
        {
            _company.Reputation = 40;

            var look = Cosmetics.Of(_content, _company, _content.Preset("master"));

            Assert.AreEqual("apron_master", look.Apron);
        }

        [Test]
        public void JedeVorlageNenntNurBekannteKleidung()
        {
            Assert.Greater(_content.Presets.Count, 0, "Es gibt keine Vorlagen");

            foreach (var pair in _content.Presets)
            {
                var look = Look.Unpack(pair.Value.Line);

                if (!string.IsNullOrEmpty(look.Apron))
                    Assert.IsNotNull(_content.Cosmetic(look.Apron),
                                     pair.Key + ": " + look.Apron + " gibt es nicht");

                if (!string.IsNullOrEmpty(look.Hat))
                    Assert.IsNotNull(_content.Cosmetic(look.Hat),
                                     pair.Key + ": " + look.Hat + " gibt es nicht");
            }
        }
    }
}
