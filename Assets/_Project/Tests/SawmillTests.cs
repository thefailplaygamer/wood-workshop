using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Production;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// The sawmill, which is the last room the firm buys and the only one that is a building of
    /// its own. What it holds are the two machines that take a log apart properly, and the point
    /// of them is not speed but yield: the same tree gives more.
    /// </summary>
    public sealed class SawmillTests
    {
        /// <summary>Every station that cuts a log into squares, in the order it is bought.</summary>
        static readonly string[] Ladder = { "sawhorse", "bandsaw", "log_bandsaw", "gang_saw" };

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
        /// Each step gets more out of the same log than the one before it. A forest that grows
        /// back slowly is the real ceiling of a big works, so this is what the sawmill is for.
        /// </summary>
        [Test]
        public void JedeStufeHoltMehrAusDemselbenStamm()
        {
            double before = 0.0;

            foreach (string id in Ladder)
            {
                var def = _content.Machine(id);
                Assert.IsNotNull(def, id + " fehlt in machines.json");

                var recipe = _content.Recipe(def.Recipes[0]);
                Assert.IsNotNull(recipe, def.Recipes[0] + " fehlt in recipes.json");
                Assert.AreEqual("log", recipe.Input[0].Item, id + " trennt keinen Stamm auf");

                double logs = recipe.Input[0].Count;
                double billets = 0.0;
                foreach (var made in recipe.Output)
                    if (made.Item == "billet") billets = made.Count;

                double each = billets / logs;
                Assert.Greater(each, before, id + " holt nicht mehr aus dem Stamm als die Stufe davor");
                before = each;
            }

            Assert.AreEqual(6.0, before, 0.001, "Oben steht nicht das Gatter");
        }

        /// <summary>The big saws are quicker per square as well, or nobody would move the line.</summary>
        [Test]
        public void DieGrossenSaegenSindAuchSchneller()
        {
            float before = float.MaxValue;

            foreach (string id in new[] { "bandsaw", "log_bandsaw", "gang_saw" })
            {
                var def = _content.Machine(id);
                var recipe = _content.Recipe(def.Recipes[0]);

                float billets = 0f;
                foreach (var made in recipe.Output)
                    if (made.Item == "billet") billets = made.Count;

                float each = recipe.Seconds / billets;
                Assert.Less(each, before, id + " saegt nicht schneller als die Stufe davor");
                before = each;
            }
        }

        /// <summary>
        /// The sawmill is the end of the room ladder, so it waits for the steel and for the
        /// ground beside the hall, and it costs more than any room before it.
        /// </summary>
        [Test]
        public void DasSaegewerkStehtAmEndeDerLeiter()
        {
            var mill = _content.Upgrade("sawmill");
            Assert.IsNotNull(mill, "sawmill fehlt in upgrades.json");

            Assert.Contains(Upgrades.Deck, mill.Requires, "Das Saegewerk wartet nicht auf den Stahlbau");
            Assert.Contains("ground_east", mill.Requires, "Das Saegewerk wartet nicht auf den Grund");

            foreach (var pair in _content.Upgrades)
            {
                if (pair.Key == "sawmill") continue;
                Assert.Less(pair.Value.PriceCents, mill.PriceCents,
                            pair.Key + " kostet mehr als das Saegewerk");
            }
        }

        /// <summary>
        /// Four logs in, twenty four squares out, and nobody standing there. One log at a time:
        /// a frame that waited for four of the same wood stood still on a mixed line.
        /// </summary>
        [Test]
        public void DasGatterSaegtVierStaemmeInZwanzigSekunden()
        {
            var factory = new Factory { PowerSupply = 8f };
            string note;
            var machine = factory.Place(_content, "gang_saw", 0f, 0f, 0f, out note);
            Assert.IsNotNull(machine, "Nicht hingestellt: " + note);

            machine.Input.Add(new ItemKey("log", "spruce"), 4);

            // Twenty five seconds of changeover and twenty of sawing, at ten ticks a second.
            factory.Step(_content, 299);
            Assert.AreEqual(0, machine.Output.TotalItems, "Zu frueh fertig");
            Assert.IsTrue(machine.Running, "Das Gatter laeuft nicht von allein");

            factory.Step(_content, 160);

            Assert.AreEqual(24, machine.Output.CountOf(new ItemKey("billet", "spruce")),
                            "Keine vierundzwanzig Kanthoelzer");
            Assert.AreEqual(0, machine.Input.TotalItems, "Es liegen noch Staemme drin");
        }
    }
}
