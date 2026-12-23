using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using WoodWorkshop.Core.Content;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// What the firm buys over a whole game, read as one ladder. The act the game is built
    /// around is the last one, and it lasts exactly as long as the top of this ladder is dear.
    /// A works with a full line earns two and a half thousand euro an hour, so anything the
    /// endgame is supposed to stretch over has to be worth tens of thousands.
    /// </summary>
    public sealed class LadderTests
    {
        /// <summary>The effects that cost money once and change the works for good.</summary>
        static readonly string[] Lasting = { "room", "ground", "power_kw", "deck", "light" };

        ContentDatabase _content;

        [SetUp]
        public void SetUp()
        {
            var result = ContentLoader.LoadDirectory(
                System.IO.Path.Combine(TestPaths.ProjectRoot, "Assets", "StreamingAssets", "content"));

            Assert.IsFalse(result.HasErrors, string.Join(" | ", result.Issues));
            _content = result.Database;
        }

        List<UpgradeDef> Ladder()
        {
            var rungs = _content.Upgrades.Values
                                .Where(u => Lasting.Contains(u.Effect))
                                .OrderBy(u => u.PriceCents)
                                .ToList();

            Assert.Greater(rungs.Count, 10, "Die Leiter hat kaum Sprossen");
            return rungs;
        }

        /// <summary>
        /// The last three rungs cost more than everything below them put together. That is what
        /// keeps act four from being over in an afternoon.
        /// </summary>
        [Test]
        public void DasObereEndeKostetMehrAlsDerGanzeRestDerLeiter()
        {
            var rungs = Ladder();

            long top = rungs.Skip(rungs.Count - 3).Sum(u => u.PriceCents);
            long rest = rungs.Take(rungs.Count - 3).Sum(u => u.PriceCents);

            Assert.Greater(top, rest,
                           "Die letzten drei Stufen kosten " + (top / 100) + " Euro, der Rest " +
                           (rest / 100) + ". So ist der letzte Akt vorbei, bevor er anfaengt.");
        }

        /// <summary>
        /// No rung costs less than the one below it, and none more than three times as much.
        /// A step that is cheaper than its predecessor is a mistake in the content, and a step
        /// that multiplies by more than three is a wall nobody climbs.
        /// </summary>
        [Test]
        public void JedeSprosseKostetMehrAlsDieDarunterUndHoechstensDasDreifache()
        {
            var rungs = Ladder();

            for (int i = 1; i < rungs.Count; i++)
            {
                long below = rungs[i - 1].PriceCents;
                long here = rungs[i].PriceCents;

                Assert.GreaterOrEqual(here, below, rungs[i].Id + " ist billiger als " + rungs[i - 1].Id);
                Assert.LessOrEqual(here, below * 3,
                                   rungs[i].Id + " kostet mehr als das Dreifache von " + rungs[i - 1].Id);
            }
        }

        /// <summary>
        /// Packing is the dearest end of the hall. The trade counts pieces, so the machines
        /// that make one piece out of fifty, five hundred or ten thousand dowels are worth
        /// more than anything that only turns or sands, and they go up in that order.
        /// </summary>
        [Test]
        public void DieVerpackungIstDasTeuersteEndeDerHalle()
        {
            var packing = new[] { "bundler", "carton_press", "palletizer" };
            long before = 0;

            foreach (string id in packing)
            {
                var def = _content.Machine(id);
                Assert.IsNotNull(def, id + " fehlt in machines.json");
                Assert.Greater(def.PriceCents, before, id + " kostet nicht mehr als die Stufe davor");
                before = def.PriceCents;
            }

            long cheapest = _content.Machine("bundler").PriceCents;

            foreach (var machine in _content.Machines.Values)
            {
                if (packing.Contains(machine.Id)) continue;

                // The two saws in the mill are a building of their own, not a place in the hall.
                if (machine.FootprintX >= 2.5f) continue;

                Assert.Less(machine.PriceCents, cheapest,
                            machine.Id + " kostet mehr als die Buendelmaschine");
            }
        }
    }
}
