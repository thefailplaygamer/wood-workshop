using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Production;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// The turning step, from the bench to the machine that wants nobody. Everything here runs
    /// against the real content, because what matters is the ladder in the files.
    /// </summary>
    public sealed class TurningTests
    {
        static readonly string[] Ladder = { "lathe_hand", "lathe_semi", "rod_mill", "cnc_lathe" };

        ContentDatabase _content;

        [SetUp]
        public void SetUp()
        {
            var result = ContentLoader.LoadDirectory(
                System.IO.Path.Combine(TestPaths.ProjectRoot, "Assets", "StreamingAssets", "content"));

            Assert.IsFalse(result.HasErrors, string.Join(" | ", result.Issues));
            _content = result.Database;
        }

        /// <summary>
        /// Four stations turn a blank into a dowel, and each one asks less of a person than the
        /// one before it. Without the last two the works has a hand bottleneck that no money
        /// can open.
        /// </summary>
        [Test]
        public void VierStufenVonHandBisVollautomatik()
        {
            var level = AutomationLevel.Hand;
            long price = -1;

            foreach (string id in Ladder)
            {
                var def = _content.Machine(id);
                Assert.IsNotNull(def, id + " fehlt in machines.json");
                Assert.AreEqual(1, def.Recipes.Count, id + " hat nicht genau ein Rezept");

                var recipe = _content.Recipe(def.Recipes[0]);
                Assert.IsNotNull(recipe, def.Recipes[0] + " fehlt in recipes.json");
                Assert.AreEqual("blank", recipe.Input[0].Item, id + " dreht keinen Rohling");
                Assert.AreEqual("dowel_8x40", recipe.Output[0].Item, id + " macht keinen Duebel");

                Assert.GreaterOrEqual((int)def.Level, (int)level, id + " steht in der Leiter falsch");
                Assert.Greater(def.PriceCents, price, id + " kostet nicht mehr als die Stufe davor");

                level = def.Level;
                price = def.PriceCents;
            }

            Assert.AreEqual(AutomationLevel.FullAuto, _content.Machine("cnc_lathe").Level,
                            "Oben steht keine Vollautomatik");
        }

        /// <summary>Every step is faster per dowel than the one below it, or it is not a step.</summary>
        [Test]
        public void JedeStufeDrehtSchnellerAlsDieDarunter()
        {
            float before = float.MaxValue;

            foreach (string id in Ladder)
            {
                var def = _content.Machine(id);
                var recipe = _content.Recipe(def.Recipes[0]);
                float each = recipe.Seconds / recipe.Output[0].Count;

                Assert.Less(each, before, id + " dreht nicht schneller als die Stufe davor");
                before = each;
            }
        }

        /// <summary>The whole point of the top of the ladder: nobody stands there.</summary>
        [Test]
        public void DerAutomatDrehtOhneJemandenDaneben()
        {
            var factory = new Factory { PowerSupply = 6f };
            string note;
            var machine = factory.Place(_content, "cnc_lathe", 0f, 0f, 0f, out note);
            Assert.IsNotNull(machine, "Nicht hingestellt: " + note);

            machine.Input.Add(new ItemKey("blank", "spruce"), 4);

            // Twenty seconds of changeover, then ten seconds of turning, at ten ticks a second.
            factory.Step(_content, 299);
            Assert.AreEqual(0, machine.Output.TotalItems, "Zu frueh fertig");
            Assert.IsTrue(machine.Running, "Der Automat laeuft nicht von allein");

            factory.Step(_content, 1);

            Assert.AreEqual(4, machine.Output.CountOf(new ItemKey("dowel_8x40", "spruce")),
                            "Keine vier Duebel");
            Assert.AreEqual(0, machine.Input.TotalItems, "Die Rohlinge liegen noch drin");
        }

        /// <summary>
        /// The step below it still needs somebody, otherwise the ladder would have no rungs
        /// left to climb.
        /// </summary>
        [Test]
        public void DerHalbautomatStehtOhneHand()
        {
            var factory = new Factory { PowerSupply = 6f };
            string note;
            var machine = factory.Place(_content, "lathe_semi", 0f, 0f, 0f, out note);
            Assert.IsNotNull(machine, "Nicht hingestellt: " + note);

            machine.Input.Add(new ItemKey("blank", "spruce"), 1);

            factory.Step(_content, 60);
            Assert.AreEqual(0, machine.Output.TotalItems, "Laeuft ohne jemanden");
            Assert.AreEqual(MachineStop.NoHand, machine.Stop, "Der Grund steht falsch da");

            machine.Attended = true;
            factory.Step(_content, 100);

            Assert.AreEqual(1, machine.Output.CountOf(new ItemKey("dowel_8x40", "spruce")),
                            "Laeuft auch mit jemandem nicht");
        }

        /// <summary>
        /// A works that turns on machines sells far more than a pair of hands ever could, and
        /// the trade has to still answer with a falling price at that rate instead of sitting
        /// on its floor from the first hour.
        /// </summary>
        [Test]
        public void DerMarktAntwortetNochBeiWerkstempo()
        {
            var company = new CompanyState(_content, Money.Zero);
            var market = company.Market;

            // What one rod mill makes in an hour, sold within the same hour.
            market.Took("dowel_8x40", 1200);

            float factor = market.Factor("dowel_8x40", company.Clock, _content);

            Assert.Greater(factor, _content.Market.Floor,
                           "Der Preis liegt schon bei Werkstempo auf dem Boden");
            Assert.Less(factor, Market.Mood("dowel_8x40", 0, _content.Market),
                        "Die Menge drueckt den Preis gar nicht");
        }
    }
}
