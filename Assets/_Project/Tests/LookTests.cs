using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Saves;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// What somebody looks like: that it survives the trip through a line of text, that broken
    /// text gives a person and not an exception, and that clothes only turn up once the firm
    /// has earned them.
    /// </summary>
    public sealed class LookTests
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
        public void EinAussehenUeberlebtDieLeitung()
        {
            var look = new Look
            {
                Build = 2, Skin = 3, Hair = 4, HairCut = 1, Beard = 2,
                Shirt = 5, Trousers = 1, Apron = "apron_leather", Hat = "cap_hard"
            };

            var back = Look.Unpack(look.Pack());

            Assert.AreEqual(2, back.Build);
            Assert.AreEqual(3, back.Skin);
            Assert.AreEqual(4, back.Hair);
            Assert.AreEqual(1, back.HairCut);
            Assert.AreEqual(2, back.Beard);
            Assert.AreEqual(5, back.Shirt);
            Assert.AreEqual(1, back.Trousers);
            Assert.AreEqual("apron_leather", back.Apron);
            Assert.AreEqual("cap_hard", back.Hat);
        }

        [Test]
        public void KaputterTextGibtEinenMenschen()
        {
            foreach (string bad in new[] { null, "", "x", "9,9", "1,2,3", "-4,-4,-4,-4,-4,-4,-4" })
            {
                var look = Look.Unpack(bad);

                Assert.IsNotNull(look.SkinHex, bad ?? "null");
                Assert.GreaterOrEqual(look.Build, 0);
                Assert.Less(look.Build, Look.Builds);
                Assert.GreaterOrEqual(look.Hair, 0);
                Assert.Less(look.Hair, Look.Hairs.Length);
            }
        }

        [Test]
        public void ZuGrosseZahlenLandenAmRand()
        {
            var look = Look.Unpack("99,99,99,99,99,99,99");

            Assert.AreEqual(Look.Builds - 1, look.Build);
            Assert.AreEqual(Look.Skins.Length - 1, look.Skin);
            Assert.AreEqual(Look.Cloths.Length - 1, look.Trousers);
        }

        [Test]
        public void JedeStaturHatMasse()
        {
            for (int i = 0; i < Look.Builds; i++)
            {
                var look = new Look { Build = i };

                Assert.Greater(look.Height, 0.8f);
                Assert.Less(look.Height, 1.2f);
                Assert.Greater(look.Width, 0.8f);
                Assert.Less(look.Width, 1.3f);
            }
        }

        [Test]
        public void OhneLeistungNurDasEinfache()
        {
            var aprons = Cosmetics.Open(_content, _company, "apron");

            Assert.AreEqual(1, aprons.Count, "am Anfang nur die Leinenschuerze");
            Assert.AreEqual("apron_canvas", aprons[0].Id);
        }

        [Test]
        public void DuebelOeffnenDieLederschuerze()
        {
            _company.DowelsSold = 500;

            var aprons = Cosmetics.Open(_content, _company, "apron");
            bool leather = false;
            for (int i = 0; i < aprons.Count; i++) if (aprons[i].Id == "apron_leather") leather = true;

            Assert.IsTrue(leather, "500 Duebel muessen reichen");
        }

        [Test]
        public void BaeumeOeffnenDenHelm()
        {
            Assert.IsFalse(Tragbar("cap_hard"), "ohne Baeume kein Helm");

            _company.TreesFelled = 40;

            Assert.IsTrue(Tragbar("cap_hard"), "vierzig Baeume muessen reichen");
        }

        [Test]
        public void WasFehltBleibtGezaehlt()
        {
            int open = Cosmetics.Open(_content, _company, "hat").Count;
            int shut = Cosmetics.Locked(_content, _company, "hat").Count;

            Assert.AreEqual(_content.Cosmetics.Count - Cosmetics.Open(_content, _company, "apron").Count -
                            Cosmetics.Locked(_content, _company, "apron").Count,
                            open + shut, "jede Kopfbedeckung ist entweder offen oder zu");
            Assert.Greater(shut, 0, "am Anfang fehlt noch etwas");
        }

        [Test]
        public void DasAussehenStehtImSpielstand()
        {
            var mate = _company.Crew.Add("76561198000000000", "Jonas");
            mate.Appearance = "1,2,3,1,0,4,5,apron_master,cap_straw";

            var data = SaveMapper.ToSave(_company);
            var again = SaveMapper.FromSave(data, _content);

            var found = again.Crew.Find("76561198000000000");

            Assert.IsNotNull(found);
            Assert.AreEqual("1,2,3,1,0,4,5,apron_master,cap_straw", found.Appearance);
        }

        [Test]
        public void EinAlterStandHatKeinAussehen()
        {
            var data = SaveMapper.ToSave(_company);
            foreach (var saved in data.Crew) saved.Appearance = null;

            var again = SaveMapper.FromSave(data, _content);

            foreach (var member in again.Crew.Members)
                Assert.AreEqual("", member.Appearance, "nichts darf null bleiben");
        }

        bool Tragbar(string id)
        {
            CosmeticDef def;
            Assert.IsTrue(_content.Cosmetics.TryGetValue(id, out def), id + " fehlt im Inhalt");
            return Cosmetics.Earned(def, _company);
        }
    }
}
