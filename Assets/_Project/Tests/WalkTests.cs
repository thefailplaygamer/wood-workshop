using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Simulation;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// The floor as something that can be walked. A way has to go around the machines, it has
    /// to be the same way twice, and a spot that is walled in has to be admitted as such.
    /// </summary>
    public sealed class WalkTests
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

        static Walk Empty() => new Walk(-6f, -6f, 6f, 6f);

        [Test]
        public void UeberLeerenBodenGehtEsGerade()
        {
            var floor = Empty();
            var way = floor.Find(-4f, 0f, 4f, 0f);

            Assert.IsNotNull(way, "Kein Weg ueber leeren Boden");
            Assert.AreEqual(4f, way[way.Count - 1].X, 0.01f, "Der Weg endet nicht am Ziel");
            Assert.AreEqual(0f, way[way.Count - 1].Z, 0.01f);

            // Straight across, so about one step per cell and not a step more.
            Assert.LessOrEqual(way.Count, (int)(8f / Walk.Cell) + 2, "Der Weg ist ein Umweg");
        }

        /// <summary>A wall across the room is walked around, not through.</summary>
        [Test]
        public void EineWandWirdUmlaufen()
        {
            var floor = Empty();

            // A wall from the south edge up to one metre short of the north edge.
            floor.Block(0f, -1.5f, 0.4f, 9f);

            var way = floor.Find(-3f, 0f, 3f, 0f);
            Assert.IsNotNull(way, "Kein Weg um die Wand");

            foreach (var step in way)
                Assert.IsTrue(floor.Open(floor.ColumnOf(step.X), floor.RowOf(step.Z)) ||
                              step.X > 2.9f,
                              "Der Weg geht durch die Wand bei " + step.X + "/" + step.Z);

            bool north = false;
            foreach (var step in way) if (step.Z > 2.5f) north = true;

            Assert.IsTrue(north, "Der Weg geht nicht oben herum");
            Assert.Greater(way.Count, (int)(6f / Walk.Cell), "Der Umweg kostet nichts");
        }

        [Test]
        public void EinEingemauerterPlatzHatKeinenWeg()
        {
            var floor = Empty();

            // A box around the target, with nothing left open.
            floor.Block(3f, 1.2f, 3f, 0.4f);
            floor.Block(3f, -1.2f, 3f, 0.4f);
            floor.Block(1.6f, 0f, 0.4f, 3f);
            floor.Block(4.4f, 0f, 0.4f, 3f);

            Assert.IsNull(floor.Find(-4f, 0f, 3f, 0f), "Es gibt einen Weg in einen geschlossenen Raum");
        }

        /// <summary>
        /// Twice the same question gives twice the same way. A path that came out differently
        /// on the host and on a guest would move people around by itself.
        /// </summary>
        [Test]
        public void ZweimalDerselbeWeg()
        {
            var one = Empty();
            var two = Empty();

            one.Block(0f, 0f, 2f, 2f);
            two.Block(0f, 0f, 2f, 2f);

            var left = one.Find(-4f, -4f, 4f, 4f);
            var right = two.Find(-4f, -4f, 4f, 4f);

            Assert.IsNotNull(left);
            Assert.AreEqual(left.Count, right.Count, "Zwei Wege sind verschieden lang");

            for (int i = 0; i < left.Count; i++)
            {
                Assert.AreEqual(left[i].X, right[i].X, 0.0001f, "Schritt " + i + " geht anders");
                Assert.AreEqual(left[i].Z, right[i].Z, 0.0001f);
            }
        }

        /// <summary>A spot inside a machine is not a place to stand. The place is beside it.</summary>
        [Test]
        public void EinPlatzInEinerMaschineIstDaneben()
        {
            var floor = Empty();
            floor.Block(0f, 0f, 1.6f, 1.2f);

            float x, z;
            Assert.IsTrue(floor.Spot(0f, 0f, out x, out z), "Es gibt keinen Platz an der Maschine");
            Assert.IsTrue(floor.Open(floor.ColumnOf(x), floor.RowOf(z)), "Der Platz liegt in der Maschine");

            float away = (float)System.Math.Sqrt(x * x + z * z);
            Assert.Less(away, 2.5f, "Der Platz ist weit weg von der Maschine");
        }

        /// <summary>
        /// The real workshop with a real machine in it: the grid comes out of the factory, and
        /// it changes when a machine is put down.
        /// </summary>
        [Test]
        public void DerBodenKenntDieMaschinen()
        {
            var company = new CompanyState(_content, Money.FromEuro(0));

            var floor = company.Floor;
            Assert.IsTrue(floor.Open(floor.ColumnOf(0f), floor.RowOf(0f)), "Die leere Halle ist versperrt");

            string note;
            Assert.IsNotNull(company.Factory.Place(_content, "bandsaw", 0f, 0f, 0f, out note), note);

            Assert.IsFalse(company.Floor.Open(company.Floor.ColumnOf(0f), company.Floor.RowOf(0f)),
                           "Die Maschine steht nicht im Weg");

            while (company.Factory.Count > 0) company.Factory.Remove(company.Factory.At(0));

            Assert.IsTrue(company.Floor.Open(company.Floor.ColumnOf(0f), company.Floor.RowOf(0f)),
                          "Die abgebaute Maschine steht noch im Weg");
        }
    }
}
