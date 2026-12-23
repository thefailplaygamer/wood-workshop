using System.Linq;
using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Production;
using WoodWorkshop.Core.Saves;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// Dowel sizes. A dowel is six to twenty millimetres thick and thirty to eighty long, the
    /// size is part of the item, and a machine makes the one it is changed over to. What is
    /// tested here is the whole of that: the ladder of what a machine may turn, the time it
    /// takes, the waste it leaves, and that a changeover costs what a changeover costs.
    /// </summary>
    public sealed class SizeTests
    {
        ContentDatabase _content;

        [SetUp]
        public void SetUp()
        {
            var result = ContentLoader.LoadDirectory(
                System.IO.Path.Combine(TestPaths.ProjectRoot, "Assets", "StreamingAssets", "content"));

            Assert.IsFalse(result.HasErrors, string.Join(" | ", result.Issues));
            _content = result.Database;
        }

        Machine Lathe(out Factory factory, string kind = "cnc_lathe")
        {
            factory = new Factory { PowerSupply = 9f };

            string note;
            var machine = factory.Place(_content, kind, 0f, 0f, 0f, out note);
            Assert.IsNotNull(machine, "Nicht hingestellt: " + note);
            return machine;
        }

        /// <summary>Six diameters and five lengths, and every one of them is a product.</summary>
        [Test]
        public void SechsDurchmesserUndFuenfLaengenStehenImInhalt()
        {
            Assert.AreEqual(30, _content.Sizes.Count, "Es sind nicht dreissig Groessen");

            var thick = _content.Sizes.Select(s => s.Diameter).Distinct().OrderBy(d => d).ToArray();
            var along = _content.Sizes.Select(s => s.Length).Distinct().OrderBy(l => l).ToArray();

            CollectionAssert.AreEqual(new[] { 6, 8, 10, 12, 16, 20 }, thick, "Andere Durchmesser");
            CollectionAssert.AreEqual(new[] { 30, 40, 50, 60, 80 }, along, "Andere Laengen");

            foreach (var size in _content.Sizes)
            {
                Assert.IsNotNull(_content.Sized("dowel", size.Id), "Kein Duebel in " + size.Id);
                Assert.IsNotNull(_content.Sized("bundle", size.Id), "Kein Buendel in " + size.Id);
            }
        }

        /// <summary>A thicker dowel is worth more than a thinner one of the same length.</summary>
        [Test]
        public void DickerUndLaengerIstMehrWert()
        {
            foreach (var size in _content.Sizes)
            {
                var dowel = _content.Sized("dowel", size.Id);
                var bundle = _content.Sized("bundle", size.Id);

                Assert.Greater(bundle.BaseValueCents, dowel.BaseValueCents * 50,
                               size.Id + ": das Buendel lohnt sich nicht");
            }

            var thin = _content.Sized("dowel", "6x40");
            var thick = _content.Sized("dowel", "20x40");
            var kurz = _content.Sized("dowel", "8x30");
            var lang = _content.Sized("dowel", "8x80");

            Assert.Greater(thick.BaseValueCents, thin.BaseValueCents, "Dicker bringt nicht mehr");
            Assert.Greater(lang.BaseValueCents, kurz.BaseValueCents, "Laenger bringt nicht mehr");
        }

        /// <summary>
        /// The four steps from handwork to full automation, in sizes: a hand lathe turns the
        /// thin ones, and the thick ones need a bank with a drive behind it.
        /// </summary>
        [Test]
        public void DieDickenGroessenBrauchenEineBankMitAntrieb()
        {
            var hand = _content.Machine("lathe_hand");
            var semi = _content.Machine("lathe_semi");
            var mill = _content.Machine("rod_mill");
            var cnc = _content.Machine("cnc_lathe");

            Assert.IsTrue(Factory.Allows(_content, hand, "6x30"), "Die Handbank dreht nichts Duennes");
            Assert.IsTrue(Factory.Allows(_content, hand, "12x80"), "Die Handbank dreht kein Mittelmass");
            Assert.IsFalse(Factory.Allows(_content, hand, "20x80"), "Die Handbank dreht zwanzig Millimeter");

            foreach (var def in new[] { semi, mill, cnc })
                Assert.IsTrue(Factory.Allows(_content, def, "20x80"), def.Id + " dreht nichts Dickes");
        }

        /// <summary>The machine makes the size it stands changed over to, not the one in the file.</summary>
        [Test]
        public void DieMaschineDrehtDasWoraufSieEingestelltIst()
        {
            Factory factory;
            var machine = Lathe(out factory);
            machine.SizeId = "12x60";
            machine.Input.Add(new ItemKey("blank", "beech"), 4 * _content.Size("12x60").Take);

            factory.Step(_content, 2000);

            Assert.AreEqual(4, machine.Output.CountOf(new ItemKey("dowel_12x60", "beech")),
                            "Keine vier Duebel in der eingestellten Groesse");
            Assert.AreEqual(0, machine.Output.CountOf(new ItemKey("dowel_8x40", "beech")),
                            "Es kam auch noch das Rezeptmass heraus");
        }

        /// <summary>A thick dowel takes longer than a thin one, out of the same blank.</summary>
        [Test]
        public void EineDickeGroesseDauertLaenger()
        {
            var recipe = _content.Recipe("mill_dowel");

            Factory factory;
            var thin = Lathe(out factory, "rod_mill");
            thin.SizeId = "6x30";

            var machine = new Machine { KindId = "rod_mill" };
            machine.SizeId = "20x80";

            long quick = Factory.Length(_content, recipe, "spruce", thin);
            long slow = Factory.Length(_content, recipe, "spruce", machine);

            // Per dowel. A run of the thin one makes several of them.
            Assert.Greater(slow, quick / _content.Size("6x30").Give * 4, "Zwanzig mal achtzig dauert kaum laenger als sechs mal dreissig");
        }

        /// <summary>
        /// A thin dowel leaves more of the blank behind than a thick one, which is what the
        /// waste line in a recipe is for.
        /// </summary>
        [Test]
        public void EineDuenneGroesseLaesstMehrSaegemehl()
        {
            Factory factory;
            var machine = Lathe(out factory, "rod_mill");
            machine.SizeId = "6x30";
            machine.Input.Add(new ItemKey("blank", "spruce"), 1);

            factory.Step(_content, 2000);
            int thin = machine.Output.CountOf(new ItemKey("sawdust"));

            Factory other;
            var fat = Lathe(out other, "rod_mill");
            fat.SizeId = "20x80";
            fat.Input.Add(new ItemKey("blank", "spruce"), _content.Size("20x80").Take);

            other.Step(_content, 4000);
            int thick = fat.Output.CountOf(new ItemKey("sawdust"));

            Assert.Greater(thin, thick, "Der duenne Duebel laesst nicht mehr liegen");
            Assert.AreEqual(1, fat.Output.CountOf(new ItemKey("dowel_20x80", "spruce")),
                            "Der dicke Duebel wurde gar nicht fertig");
        }

        /// <summary>Changing a machine over costs the setup time, the same as any other change.</summary>
        [Test]
        public void UmruestenKostetRuestzeit()
        {
            Factory factory;
            var machine = Lathe(out factory, "rod_mill");
            machine.Input.Add(new ItemKey("blank", "spruce"), 1);

            factory.Step(_content, 2000);
            Assert.AreEqual(1, machine.Output.CountOf(new ItemKey("dowel_8x40", "spruce")),
                            "Der erste Duebel kam nicht");

            // The same machine, another size, and the next blank waiting in the box.
            machine.SizeId = "10x50";
            machine.Input.Add(new ItemKey("blank", "spruce"), _content.Size("10x50").Take);

            factory.Step(_content, 1);
            Assert.AreEqual(MachineStop.Setup, machine.Stop, "Umruesten kostet nichts");

            factory.Step(_content, 2000);
            Assert.AreEqual(1, machine.Output.CountOf(new ItemKey("dowel_10x50", "spruce")),
                            "Nach dem Umruesten kam nichts");
        }

        /// <summary>A size on a machine survives being written down and read back.</summary>
        [Test]
        public void DieGroesseUeberlebtDenSpielstand()
        {
            var company = new CompanyState(_content, Money.Zero);

            string note;
            var machine = company.Factory.Place(_content, "rod_mill", 1f, 1f, 0f, out note);
            Assert.IsNotNull(machine, "Nicht hingestellt: " + note);

            machine.SizeId = "16x60";

            var read = SaveMapper.FromSave(SaveMapper.ToSave(company), _content);

            Assert.AreEqual(1, read.Factory.Count, "Die Maschine ist weg");
            Assert.AreEqual("16x60", read.Factory.At(0).SizeId, "Die Groesse ist weg");
        }
    }
}
