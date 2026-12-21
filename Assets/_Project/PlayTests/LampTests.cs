using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using WoodWorkshop.Game;

namespace WoodWorkshop.PlayTests
{
    /// <summary>
    /// Light at the workstation. Which spots are bright enough to work at, what a lamp changes
    /// about them, and what the wiring does to the whole works.
    /// </summary>
    public sealed class LampTests
    {
        GameRuntime Runtime => GameRuntime.Instance;

        /// <summary>
        /// The west end of the second hall. No lamp a room brings with it reaches that far, so
        /// the spot is dark whether or not the hall has been bought.
        /// </summary>
        static readonly Vector2 Corner = new Vector2(-14.5f, 0f);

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

        [TearDown]
        public void Tidy()
        {
            if (Runtime == null || Runtime.Company == null) return;

            Runtime.Company.Lights.Clear();
            Runtime.Company.UnlockedUpgrades.Remove(WorldBuilder.HallLights);

            // The wiring builds lamps that would stay and light the next test.
            var wired = GameObject.Find("Hallenbeleuchtung");
            if (wired != null) Object.DestroyImmediate(wired);

            WorldBuilder.Fit(Runtime);
        }

        [UnityTest]
        public IEnumerator DieGarageIstHellUndDieWeiteEckeNicht()
        {
            yield return null;

            Assert.IsTrue(WorldBuilder.Lamplit(0f, 0f), "In der Garage sieht niemand etwas");
            Assert.IsTrue(WorldBuilder.Lamplit(0f, -5.5f), "Im Hof ist es dunkel, obwohl die Sonne scheint");
            Assert.IsFalse(WorldBuilder.Lamplit(Corner.x, Corner.y),
                           "Das Ende der zweiten Halle ist schon hell");
        }

        [UnityTest]
        public IEnumerator EineLampeMachtDieEckeHell()
        {
            yield return null;

            string note;
            var lamp = Runtime.Company.Lights.Put(Runtime.Content, "lamp_work",
                                                 Corner.x, Corner.y, out note);
            Assert.IsNotNull(lamp, "Die Lampe steht nicht: " + note);

            Assert.IsTrue(WorldBuilder.Lamplit(Corner.x, Corner.y), "Unter der Lampe ist es dunkel");

            // The lamp alone, because six metres further on there may be daylight or a room
            // lamp, and the question here is how far this lamp reaches.
            Assert.IsFalse(Runtime.Company.Lights.Lights(Runtime.Content, Corner.x + 6f, Corner.y),
                           "Sechs Meter weiter leuchtet die Arbeitslampe auch noch");
        }

        [UnityTest]
        public IEnumerator DieLampeWirdWirklichGebaut()
        {
            yield return null;

            string note;
            Runtime.Company.Lights.Put(Runtime.Content, "lamp_work", Corner.x, Corner.y, out note);
            WorldBuilder.Fit(Runtime);

            yield return null;

            var all = GameObject.Find("Lampen");
            Assert.IsNotNull(all, "Es steht keine Lampe in der Werkstatt");
            Assert.AreEqual(1, all.transform.childCount, "Da steht nicht genau eine Lampe");

            var one = all.transform.GetChild(0);
            Assert.IsNotNull(one.Find("Mast"), "Die Lampe hat keinen Mast");
            Assert.IsNotNull(one.Find("Light"), "Die Lampe leuchtet nicht");
            Assert.AreEqual(Corner.x, one.position.x, 0.001f);
        }

        /// <summary>
        /// The wiring is the last step of this ladder: every room gets lamps, and after that
        /// nobody has to aim a work lamp at a corner again.
        /// </summary>
        [UnityTest]
        public IEnumerator DieVerkabelungMachtJedenRaumHell()
        {
            yield return null;

            var company = Runtime.Company;
            foreach (var pair in Runtime.Content.Upgrades)
                if (pair.Value.Effect == "room" || pair.Value.Effect == "ground")
                    company.UnlockedUpgrades.Add(pair.Key);

            company.UnlockedUpgrades.Add(WorldBuilder.HallLights);
            WorldBuilder.Fit(Runtime);

            yield return null;

            Assert.IsNotNull(GameObject.Find("Hallenbeleuchtung"), "Es wurde nichts verkabelt");

            for (int i = 0; i < WorldBuilder.Places.Length; i++)
            {
                var place = WorldBuilder.Places[i];
                if (place.Outside) continue;

                var area = place.Area;

                foreach (var ex in new[] { -1f, 1f })
                    foreach (var ez in new[] { -1f, 1f })
                    {
                        float x = area.x + (area.z / 2f - 0.3f) * ex;
                        float z = area.y + (area.w / 2f - 0.3f) * ez;

                        Assert.IsTrue(WorldBuilder.Lamplit(x, z),
                                      "Dunkle Ecke bei " + x.ToString("0.0") + " / " + z.ToString("0.0"));
                    }
            }
        }
    }
}
