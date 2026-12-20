using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using WoodWorkshop.Core.Simulation;
using WoodWorkshop.Game;

namespace WoodWorkshop.PlayTests
{
    /// <summary>
    /// How big the works get, and whether the rest of the game keeps up with that size. A room
    /// that lies outside the walking grid looks right and is useless: the people walk to the
    /// edge of the grid and stand there.
    /// </summary>
    public sealed class WorksTests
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
        /// Every piece of floor the firm can ever buy has to lie inside the walking grid. This
        /// test is the reason the grid is four named numbers and not four numbers in a line.
        /// </summary>
        [UnityTest]
        public IEnumerator JederPlatzLiegtImLaufgitter()
        {
            yield return null;

            foreach (var place in WorldBuilder.Places)
            {
                var a = place.Area;
                string name = place.Needs ?? "Garage";

                Assert.GreaterOrEqual(a.x - a.z / 2f, Walk.WorksMinX, name + " liegt westlich vom Gitter");
                Assert.LessOrEqual(a.x + a.z / 2f, Walk.WorksMaxX, name + " liegt östlich vom Gitter");
                Assert.GreaterOrEqual(a.y - a.w / 2f, Walk.WorksMinZ, name + " liegt südlich vom Gitter");
                Assert.LessOrEqual(a.y + a.w / 2f, Walk.WorksMaxZ, name + " liegt nördlich vom Gitter");
            }
        }

        [UnityTest]
        public IEnumerator HalleDreiStehtUndHatEinDach()
        {
            yield return null;

            Build();
            yield return null;

            var room = GameObject.Find("Halle III");
            Assert.IsNotNull(room, "Halle III steht nicht");
            Assert.IsNotNull(room.transform.Find("Dach"), "Halle III hat kein Dach");
            Assert.IsNotNull(room.transform.Find("Wall south"), "Halle III steht nach Süden offen");

            var middle = WorldBuilder.HallThreeArea;
            Assert.IsFalse(WorldBuilder.InTheOpen(middle.x, middle.y),
                           "In Halle III regnet es");
            Assert.IsTrue(WorldBuilder.Shelters(middle.x, middle.y));
        }

        /// <summary>
        /// The size the design asks for: sixty to eighty machines. Five square metres a machine
        /// is one machine, the aisle beside it and a share of the crates.
        /// </summary>
        [UnityTest]
        public IEnumerator DieWerkstattTraegtSechzigMaschinen()
        {
            yield return null;

            Build();

            float floor = Indoors();
            int machines = (int)(floor / 5f);

            Assert.GreaterOrEqual(machines, 60,
                                  "Drinnen sind nur " + floor.ToString("0") + " m2, das sind " +
                                  machines + " Maschinen");
        }

        /// <summary>And the current to run them, which is the limit that bites first.</summary>
        [UnityTest]
        public IEnumerator DerStromTraegtSechzigMaschinen()
        {
            yield return null;

            Build();

            float draw = 0f;
            int powered = 0;
            foreach (var pair in Runtime.Content.Machines)
            {
                if (pair.Value.PowerKw <= 0f) continue;

                draw += pair.Value.PowerKw;
                powered++;
            }

            float average = draw / powered;
            int carried = (int)(Runtime.Company.PowerSupply / average);

            Assert.GreaterOrEqual(carried, 60,
                                  "Der Strom trägt nur " + carried + " Maschinen bei " +
                                  Runtime.Company.PowerSupply.ToString("0.0") + " kW");
        }

        /// <summary>Buys every room and every step of current, free of charge.</summary>
        void Build()
        {
            var company = Runtime.Company;

            foreach (var pair in Runtime.Content.Upgrades)
                if (pair.Value.Effect == "room" || pair.Value.Effect == "ground" ||
                    pair.Value.Effect == "power_kw" || pair.Key == "extraction")
                    company.UnlockedUpgrades.Add(pair.Key);

            company.Cheated = true;
            WorldBuilder.Fit(Runtime);
        }

        /// <summary>
        /// The floor under a roof, counted over a grid of ten centimetres, so two rooms that
        /// share a doorway are not counted twice.
        /// </summary>
        static float Indoors()
        {
            const float step = 0.1f;

            float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f;
            foreach (var place in WorldBuilder.Places)
            {
                if (place.Outside) continue;

                var a = place.Area;
                x0 = Mathf.Min(x0, a.x - a.z / 2f);
                x1 = Mathf.Max(x1, a.x + a.z / 2f);
                z0 = Mathf.Min(z0, a.y - a.w / 2f);
                z1 = Mathf.Max(z1, a.y + a.w / 2f);
            }

            int cells = 0;
            for (float x = x0 + step / 2f; x < x1; x += step)
                for (float z = z0 + step / 2f; z < z1; z += step)
                    if (!WorldBuilder.InTheOpen(x, z)) cells++;

            return cells * step * step;
        }
    }
}
