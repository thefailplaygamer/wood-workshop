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
            Assert.IsFalse(floor.Open(floor.ColumnOf(0f), floor.RowOf(-5.6f)),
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
    }
}
