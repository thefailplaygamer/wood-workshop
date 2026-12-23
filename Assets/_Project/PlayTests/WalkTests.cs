using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using WoodWorkshop.Game;

namespace WoodWorkshop.PlayTests
{
    /// <summary>
    /// The ways across the floor. A wall is built in the world and the grid is counted in the
    /// core, so these two only agree as long as somebody checks: a hand that walks through
    /// plaster is the kind of thing nobody notices in a garage and everybody notices in a hall.
    /// </summary>
    public sealed class WalkTests
    {
        GameRuntime Runtime => GameRuntime.Instance;

        [UnitySetUp]
        public IEnumerator Prepare()
        {
            yield return null;
            yield return null;

            GameFlow.Begin();
            Assert.IsNotNull(Runtime, "Kein GameRuntime, das Spiel startet nicht");
            Runtime.Persistence = false;

            yield return null;
        }

        /// <summary>
        /// The south wall of the garage, with the door in the middle of it. Two metres of
        /// doorway stay a way through, the plaster beside it does not.
        /// </summary>
        [UnityTest]
        public IEnumerator DieWandIstKeinWeg()
        {
            yield return null;

            var floor = Runtime.Company.Floor;

            Assert.IsFalse(floor.Open(floor.ColumnOf(2.1f), floor.RowOf(-3.1f)),
                           "Die Suedwand der Garage ist begehbar");
            Assert.IsFalse(floor.Open(floor.ColumnOf(-2.1f), floor.RowOf(-3.1f)),
                           "Die Suedwand der Garage ist begehbar");
            Assert.IsTrue(floor.Open(floor.ColumnOf(0f), floor.RowOf(-3.1f)),
                          "Die Tuer der Garage ist zugemauert");
        }

        /// <summary>
        /// The workbench is not a machine and not a way through either. The world says where
        /// the furniture stands, and the grid takes it from there.
        /// </summary>
        [UnityTest]
        public IEnumerator DieWerkbankIstKeinWeg()
        {
            yield return null;

            var floor = Runtime.Company.Floor;

            Assert.IsFalse(floor.Open(floor.ColumnOf(0f), floor.RowOf(2.4f)),
                           "Die Werkbank ist begehbar");
            Assert.IsFalse(floor.Open(floor.ColumnOf(4.4f), floor.RowOf(-5.8f)),
                           "Der Verkaufsstand ist begehbar");
        }

        /// <summary>
        /// From the garage into the yard there is one way out, and it goes through the door.
        /// Every step that lies in the wall's own metre has to be inside the opening.
        /// </summary>
        [UnityTest]
        public IEnumerator DerWegInDenHofGehtDurchDieTuer()
        {
            yield return null;

            var way = Runtime.Company.Floor.Find(2.3f, 1.4f, 2.4f, -4.6f);

            Assert.IsNotNull(way, "Aus der Garage fuehrt kein Weg in den Hof");
            Assert.Greater(way.Count, 4, "Der Weg in den Hof ist kuerzer als die Garage lang ist");

            bool through = false;

            for (int i = 0; i < way.Count; i++)
            {
                var step = way[i];
                if (step.Z > -2.8f || step.Z < -3.4f) continue;

                through = true;
                Assert.Less(Mathf.Abs(step.X), 1.1f,
                            "Der Weg geht bei " + step.X + " durch die Wand statt durch die Tuer");
            }

            Assert.IsTrue(through, "Der Weg kommt an der Wand gar nicht vorbei");

            var last = way[way.Count - 1];
            Assert.AreEqual(2.4f, last.X, 0.3f, "Der Weg endet woanders");
            Assert.AreEqual(-4.6f, last.Z, 0.3f, "Der Weg endet woanders");
        }

        /// <summary>
        /// The steel is bought and the third hall grows a floor: the deck is in the world, it is
        /// in the walking grid, and there is a way from the hall door up onto it.
        /// </summary>
        [UnityTest]
        public IEnumerator DerZwischenbodenIstBegehbar()
        {
            yield return null;

            var company = Runtime.Company;
            company.Cheated = true;

            company.UnlockedUpgrades.Add(WorldBuilder.Annex);
            company.UnlockedUpgrades.Add(WorldBuilder.BarnRoom);
            company.UnlockedUpgrades.Add(WorldBuilder.BigHall);
            company.UnlockedUpgrades.Add(WorldBuilder.HallThree);
            company.UnlockedUpgrades.Add(Core.Production.Upgrades.Deck);

            WorldBuilder.Fit(Runtime);
            company.Factory.Moved();

            yield return null;
            yield return null;

            var hall = Bootstrap.WorldRoot.Find("Halle III");
            Assert.IsNotNull(hall, "Halle III steht nicht");
            Assert.IsNotNull(hall.Find(WorldBuilder.DeckNode), "Der Zwischenboden fehlt in der Welt");

            var floor = company.Floor;

            Assert.IsTrue(floor.Open(floor.ColumnOf(2f), floor.RowOf(WorldBuilder.DeckArea.y),
                                     Core.Simulation.Walk.Deck),
                          "Auf dem Zwischenboden laeuft niemand");

            // The hole the stair comes up through has no floor in it.
            Assert.IsFalse(floor.Open(floor.ColumnOf(WorldBuilder.WellArea.x),
                                      floor.RowOf(WorldBuilder.WellArea.y),
                                      Core.Simulation.Walk.Deck),
                           "Ueber der Treppe liegt Boden");

            var way = floor.Find(Core.Simulation.Walk.Ground, 0f, 10f,
                                 Core.Simulation.Walk.Deck, 4f, WorldBuilder.DeckArea.y);

            Assert.IsNotNull(way, "Von der Hallentuer kommt niemand nach oben");
            Assert.AreEqual(Core.Simulation.Walk.Deck, way[way.Count - 1].Level,
                            "Der Weg endet nicht oben");
        }

        /// <summary>
        /// A machine on the mezzanine stands on the mezzanine, in the world as well as in the
        /// data. Two metres nine up, and not in the floor below it.
        /// </summary>
        [UnityTest]
        public IEnumerator EineMaschineAufDemBodenStehtOben()
        {
            yield return null;

            var company = Runtime.Company;
            company.Cheated = true;

            company.UnlockedUpgrades.Add(WorldBuilder.Annex);
            company.UnlockedUpgrades.Add(WorldBuilder.BarnRoom);
            company.UnlockedUpgrades.Add(WorldBuilder.BigHall);
            company.UnlockedUpgrades.Add(WorldBuilder.HallThree);
            company.UnlockedUpgrades.Add(Core.Production.Upgrades.Deck);

            WorldBuilder.Fit(Runtime);

            string note;
            var machine = company.Factory.Place(Runtime.Content, "bandsaw", 2f,
                                                WorldBuilder.DeckArea.y, 0f,
                                                Core.Simulation.Walk.Deck, out note);

            Assert.IsNotNull(machine, note);
            company.Factory.Moved();

            yield return null;
            yield return null;
            yield return null;

            var bodies = Object.FindObjectsByType<MachineThing>(FindObjectsSortMode.None);

            MachineThing found = null;
            for (int i = 0; i < bodies.Length; i++)
                if (ReferenceEquals(bodies[i].Data, machine)) found = bodies[i];

            Assert.IsNotNull(found, "Die Maschine hat keinen Koerper");
            Assert.AreEqual(WorldBuilder.DeckTop, found.transform.position.y, 0.05f,
                            "Die Maschine steht nicht auf dem Zwischenboden");
        }

        /// <summary>
        /// The lift in the world: a mast as tall as the mezzanine is high, and a basket that
        /// rides up with the parcel. Built from the same definition as every other section, so
        /// this is the one place that says the lift looks like a lift and not like a belt.
        /// </summary>
        [UnityTest]
        public IEnumerator DerAufzugStehtAlsSchachtInDerHalle()
        {
            yield return null;

            var company = Runtime.Company;
            company.Cheated = true;

            company.UnlockedUpgrades.Add(WorldBuilder.Annex);
            company.UnlockedUpgrades.Add(WorldBuilder.BarnRoom);
            company.UnlockedUpgrades.Add(WorldBuilder.BigHall);
            company.UnlockedUpgrades.Add(WorldBuilder.HallThree);
            company.UnlockedUpgrades.Add(Core.Production.Upgrades.Deck);

            WorldBuilder.Fit(Runtime);

            float edge = WorldBuilder.DeckArea.y - WorldBuilder.DeckArea.w / 2f;

            string note;
            var hoist = company.Conveyors.Place(Runtime.Content, company.Factory, "lift",
                                                -2f, edge - 0.55f, 0f, 0.9f,
                                                Core.Simulation.Walk.Ground, out note);
            Assert.IsNotNull(hoist, note);

            company.Factory.Moved();

            yield return null;
            yield return null;
            yield return null;

            var bodies = Object.FindObjectsByType<BeltThing>(FindObjectsSortMode.None);

            BeltThing found = null;
            for (int i = 0; i < bodies.Length; i++)
                if (ReferenceEquals(bodies[i].Data, hoist)) found = bodies[i];

            Assert.IsNotNull(found, "Der Aufzug hat keinen Koerper");

            var mast = found.transform.Find("Mast -1");
            Assert.IsNotNull(mast, "Der Aufzug hat keinen Mast");
            Assert.AreEqual(WorldBuilder.DeckTop, mast.localScale.y, 0.05f,
                            "Der Mast reicht nicht bis zum Zwischenboden");

            Assert.IsNotNull(found.transform.Find("Korb"), "Der Aufzug hat keinen Korb");
        }

        /// <summary>
        /// The sawmill is a building of its own, and a building nobody can walk into is a
        /// picture. The way goes out of the third hall, across the covered strip and in through
        /// the gate, and the people have to find it without being told where it is.
        /// </summary>
        [UnityTest]
        public IEnumerator DasSaegewerkIstVomWerkAusBegehbar()
        {
            yield return null;

            var company = Runtime.Company;
            company.Cheated = true;

            company.UnlockedUpgrades.Add(WorldBuilder.Annex);
            company.UnlockedUpgrades.Add(WorldBuilder.BarnRoom);
            company.UnlockedUpgrades.Add(WorldBuilder.BigHall);
            company.UnlockedUpgrades.Add(WorldBuilder.HallThree);
            company.UnlockedUpgrades.Add(WorldBuilder.GroundEast);
            company.UnlockedUpgrades.Add(WorldBuilder.Sawmill);

            WorldBuilder.Fit(Runtime);
            company.Factory.Moved();

            yield return null;
            yield return null;

            Assert.IsNotNull(Bootstrap.WorldRoot.Find("Saegewerk"), "Das Saegewerk steht nicht");
            Assert.IsNotNull(Bootstrap.WorldRoot.Find("Weg zum Saegewerk"), "Der Weg fehlt");

            var floor = company.Floor;
            var mill = WorldBuilder.MillArea;

            var way = floor.Find(0f, WorldBuilder.HallThreeArea.y, mill.x, mill.y);

            Assert.IsNotNull(way, "Aus der Halle kommt niemand ins Saegewerk");

            // A frame saw is four metres by six, and if that does not fit the room is for show.
            string note;
            var saw = company.Factory.Place(Runtime.Content, "gang_saw", mill.x, mill.y, 0f, out note);
            Assert.IsNotNull(saw, "Das Gatter passt nicht hinein: " + note);
        }

        /// <summary>
        /// The steel builds the third hall again from scratch, and the sawmill's way in is a
        /// hole in one of its walls. Bought in the other order, the works would end with a
        /// building nobody can reach.
        /// </summary>
        [UnityTest]
        public IEnumerator DerStahlMauertDenWegInsSaegewerkNichtZu()
        {
            yield return null;

            var company = Runtime.Company;
            company.Cheated = true;

            company.UnlockedUpgrades.Add(WorldBuilder.Annex);
            company.UnlockedUpgrades.Add(WorldBuilder.BarnRoom);
            company.UnlockedUpgrades.Add(WorldBuilder.BigHall);
            company.UnlockedUpgrades.Add(WorldBuilder.HallThree);
            company.UnlockedUpgrades.Add(WorldBuilder.GroundEast);
            company.UnlockedUpgrades.Add(WorldBuilder.Sawmill);

            WorldBuilder.Fit(Runtime);
            yield return null;

            // And now the steel, which pulls the hall down and puts it up twice as tall.
            company.UnlockedUpgrades.Add(Core.Production.Upgrades.Deck);
            WorldBuilder.Fit(Runtime);
            company.Factory.Moved();

            yield return null;
            yield return null;

            var floor = company.Floor;
            var mill = WorldBuilder.MillArea;

            Assert.IsNotNull(floor.Find(0f, WorldBuilder.HallThreeArea.y, mill.x, mill.y),
                             "Nach dem Stahlbau ist das Saegewerk abgeschnitten");
        }
    }
}
