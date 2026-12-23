using System.Linq;
using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Production;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// Packing, the last step before the ramp. Fifty dowels are a bundle, ten bundles a carton,
    /// twenty cartons a pallet, and the point of all three is the same: the trade counts pieces,
    /// so a works that packs lays less in front of it and gets a better price for it.
    /// </summary>
    public sealed class PackingTests
    {
        /// <summary>The four steps of the packing bench, from a pair of hands to the palletiser.</summary>
        static readonly string[] Ladder = { "bundle_by_hand", "scale_bundle", "bundle_dowels", "carton_bundles" };

        ContentDatabase _content;

        [SetUp]
        public void SetUp()
        {
            var result = ContentLoader.LoadDirectory(
                System.IO.Path.Combine(TestPaths.ProjectRoot, "Assets", "StreamingAssets", "content"));

            Assert.IsFalse(result.HasErrors, string.Join(" | ", result.Issues));
            _content = result.Database;
        }

        /// <summary>Four steps, and each one asks less of a person than the one before it.</summary>
        [Test]
        public void VierStufenVonHandBisZurPalette()
        {
            var level = AutomationLevel.Hand;

            foreach (string id in Ladder)
            {
                var recipe = _content.Recipe(id);
                Assert.IsNotNull(recipe, id + " fehlt in recipes.json");
                Assert.GreaterOrEqual((int)recipe.MinLevel, (int)level, id + " steht in der Leiter falsch");
                level = recipe.MinLevel;
            }

            Assert.AreEqual(AutomationLevel.Hand, _content.Recipe("bundle_by_hand").MinLevel,
                            "Von Hand buendeln geht nicht");
            Assert.AreEqual(AutomationLevel.FullAuto, _content.Recipe("pallet_cartons").MinLevel,
                            "Die Palette braucht keine Vollautomatik");
        }

        /// <summary>
        /// Fifty dowels, ten bundles, twenty cartons. A pallet is ten thousand dowels, and that
        /// is the number the whole endgame is measured against.
        /// </summary>
        [Test]
        public void EinePaletteSindZehntausendDuebel()
        {
            Assert.AreEqual(50, _content.Recipe("bundle_dowels").Input[0].Count, "Kein Fuenfzigerbuendel");
            Assert.AreEqual(10, _content.Recipe("carton_bundles").Input[0].Count, "Kein Zehnerkarton");
            Assert.AreEqual(20, _content.Recipe("pallet_cartons").Input[0].Count, "Keine Zwanzigerpalette");

            Assert.AreEqual(10000, 50 * 10 * 20, "Die Rechnung geht nicht auf");
        }

        /// <summary>Every step of packing is worth more than the loose goods that went into it.</summary>
        [Test]
        public void JedeVerpackungBringtMehrAlsIhrInhalt()
        {
            foreach (var size in _content.Sizes)
            {
                var dowel = _content.Sized("dowel", size.Id);
                var bundle = _content.Sized("bundle", size.Id);
                var carton = _content.Sized("carton", size.Id);
                var pallet = _content.Sized("pallet", size.Id);

                Assert.IsNotNull(carton, "Kein Karton in " + size.Id);
                Assert.IsNotNull(pallet, "Keine Palette in " + size.Id);

                Assert.Greater(bundle.BaseValueCents, dowel.BaseValueCents * 50, size.Id + ": Buendel");
                Assert.Greater(carton.BaseValueCents, bundle.BaseValueCents * 10, size.Id + ": Karton");
                Assert.Greater(pallet.BaseValueCents, carton.BaseValueCents * 20, size.Id + ": Palette");
            }
        }

        /// <summary>
        /// The reason to pack at all: the trade counts pieces. A works that lays down pallets
        /// instead of dowels keeps the price up where loose goods would have hit the floor.
        /// </summary>
        [Test]
        public void VerpacktDruecktDenMarktGenauso()
        {
            Assert.AreEqual(1, _content.DowelsIn("dowel_8x40"));
            Assert.AreEqual(50, _content.DowelsIn("bundle_10x40"));
            Assert.AreEqual(500, _content.DowelsIn("carton_8x40"));
            Assert.AreEqual(10000, _content.DowelsIn("pallet_20x80"));
            Assert.AreEqual(0, _content.DowelsIn("firewood"));

            var loose = new CompanyState(_content, Money.Zero);
            var packed = new CompanyState(_content, Money.Zero);

            loose.Sold(new ItemKey("dowel_8x40", "spruce"), 10000);
            packed.Sold(new ItemKey("pallet_8x40", "spruce"), 1);

            Assert.AreEqual(loose.Market.Glut("dowel_8x40"), packed.Market.Glut("dowel_8x40"),
                            "Eine Palette ist dem Markt etwas anderes als ihr Inhalt");
            Assert.AreEqual(loose.DowelsSold, packed.DowelsSold, "Verpackte Ware zaehlt nicht zum Ziel");

            // And it presses on everything of that size, however it is tied up.
            Assert.AreEqual(packed.Market.Glut("bundle_8x40", _content),
                            packed.Market.Glut("dowel_8x40", _content));
            Assert.AreEqual(0, packed.Market.Glut("dowel_10x40", _content), "Eine andere Groesse leidet mit");
        }

        /// <summary>The press packs the size it is changed over to, and nothing else.</summary>
        [Test]
        public void DiePresseVerpacktDieEingestellteGroesse()
        {
            var factory = new Factory { PowerSupply = 9f };

            string note;
            var press = factory.Place(_content, "carton_press", 0f, 0f, 0f, out note);
            Assert.IsNotNull(press, "Nicht hingestellt: " + note);

            press.SizeId = "16x60";
            press.Input.Add(new ItemKey("bundle_16x60", "oak", Quality.Waxed), 10);

            // Twelve seconds of changeover and twenty of work, both stretched by the size and
            // by the hardness of oak.
            factory.Step(_content, 2000);

            Assert.AreEqual(1, press.Output.CountOf(new ItemKey("carton_16x60", "oak", Quality.Waxed)),
                            "Kein Karton in der eingestellten Groesse");
            Assert.AreEqual(0, press.Input.TotalItems, "Die Buendel liegen noch da");
        }

        /// <summary>
        /// A pallet is too heavy for anybody to carry, which is what belts are for. If this ever
        /// turns out otherwise, the palletiser has become a hand station.
        /// </summary>
        [Test]
        public void EinePaletteTraegtNiemandMitDenHaenden()
        {
            var company = new CompanyState(_content, Money.Zero);
            var pallet = _content.Sized("pallet", "8x40");

            Assert.IsTrue(pallet.Heavy, "Die Palette gilt als leicht");
            Assert.Greater(pallet.Weight, company.CarryLimit * 4f,
                           "Eine Palette passt beinahe in den Rucksack");
        }

        /// <summary>The board may ask for cartons and pallets, and only once the firm is known.</summary>
        [Test]
        public void DerAuftragFuerEinePaletteKommtSpaet()
        {
            var carton = _content.OrderKinds["carton_lot"];
            var pallet = _content.OrderKinds["pallet_order"];

            Assert.IsTrue(carton.AnySize && pallet.AnySize, "Die Verpackung kennt keine Groessen");
            Assert.Greater(pallet.MinReputation, carton.MinReputation,
                           "Die Palette kommt nicht nach dem Karton");

            foreach (var kind in _content.OrderKinds.Values.Where(k => k.Id != "pallet_order"))
                Assert.GreaterOrEqual(pallet.MinReputation, kind.MinReputation,
                                      "Die Palette ist nicht der letzte Auftrag");
        }
    }
}
