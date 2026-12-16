using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using WoodWorkshop.Game;

namespace WoodWorkshop.PlayTests
{
    /// <summary>
    /// The yard. Which spots count as open sky, and what a canopy changes about them. The core
    /// works out the penalty, the world answers the question, and this is where the two meet.
    /// </summary>
    public sealed class YardTests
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

        [TearDown]
        public void Tidy()
        {
            if (Runtime != null && Runtime.Company != null) Runtime.Company.Roofs.Clear();
        }

        [UnityTest]
        public IEnumerator DieHalleIstUeberdachtUndDerHofNicht()
        {
            yield return null;

            Assert.IsTrue(WorldBuilder.Shelters(0f, 0f), "In der Halle regnet es");
            Assert.IsFalse(WorldBuilder.Shelters(0f, -5.5f), "Der Hof hat ein Dach");
        }

        [UnityTest]
        public IEnumerator EinVordachMachtDenHofTrocken()
        {
            yield return null;

            var spot = new Vector3(2f, 0f, -5.5f);
            Assert.IsFalse(WorldBuilder.Shelters(spot.x, spot.z), "Der Hof hat schon ein Dach");

            string note;
            var raised = Runtime.Company.Roofs.Put(Runtime.Content, "canopy_small",
                                                   spot.x, spot.z, 0f, out note);
            Assert.IsNotNull(raised, "Das Vordach steht nicht: " + note);

            Assert.IsTrue(WorldBuilder.Shelters(spot.x, spot.z), "Unter dem Vordach regnet es");
            Assert.IsFalse(WorldBuilder.Shelters(spot.x + 4f, spot.z),
                           "Vier Meter weiter deckt das Dach auch noch");
        }

        [UnityTest]
        public IEnumerator DasVordachWirdWirklichGebaut()
        {
            yield return null;

            string note;
            Runtime.Company.Roofs.Put(Runtime.Content, "canopy_small", 2f, -5.5f, 0f, out note);
            WorldBuilder.Fit(Runtime);

            yield return null;

            var all = GameObject.Find("Vordaecher");
            Assert.IsNotNull(all, "Im Hof steht kein Vordach");
            Assert.AreEqual(1, all.transform.childCount, "Da steht nicht genau ein Vordach");

            var one = all.transform.GetChild(0);
            Assert.IsNotNull(one.Find("Dach"), "Das Vordach hat kein Dach");
            Assert.AreEqual(2f, one.position.x, 0.001f);

            // Four posts, four feet, two purlins and the sheet.
            int posts = 0;
            foreach (Transform part in one)
                if (part.name == "Pfosten") posts++;

            Assert.AreEqual(4, posts, "Das Dach steht nicht auf vier Pfosten");
        }

        /// <summary>
        /// The roof in the world goes away again with the one in the data. A roof that stayed
        /// standing after it was taken down would keep a machine dry for nothing.
        /// </summary>
        [UnityTest]
        public IEnumerator EinAbgebautesVordachVerschwindetAuch()
        {
            yield return null;

            string note;
            var raised = Runtime.Company.Roofs.Put(Runtime.Content, "canopy_small",
                                                   2f, -5.5f, 0f, out note);
            WorldBuilder.Fit(Runtime);
            yield return null;

            Assert.IsNotNull(GameObject.Find("Vordaecher"), "Das Vordach wurde nicht gebaut");

            Runtime.Company.Roofs.Remove(raised);
            WorldBuilder.Fit(Runtime);
            yield return null;

            var left = GameObject.Find("Vordaecher");
            Assert.IsTrue(left == null || left.transform.childCount == 0,
                          "Das abgebaute Vordach steht noch im Hof");
        }
    }
}
