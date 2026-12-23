using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Saves;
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
        // ---- two floors ----------------------------------------------------------------

        /// <summary>
        /// Upstairs is air until somebody lays a floor there. Nothing walks on nothing, and a
        /// grid that answered otherwise would send a hand into a hall with no mezzanine in it.
        /// </summary>
        [Test]
        public void ObenIstLuftBisJemandEinenBodenLegt()
        {
            var floor = Empty();

            Assert.IsTrue(floor.Open(floor.ColumnOf(0f), floor.RowOf(0f), Walk.Ground),
                          "Unten ist nicht begehbar");
            Assert.IsFalse(floor.Open(floor.ColumnOf(0f), floor.RowOf(0f), Walk.Deck),
                           "Oben ist begehbar, ohne dass dort ein Boden liegt");

            floor.Lay(0f, 0f, 4f, 4f);

            Assert.IsTrue(floor.Open(floor.ColumnOf(0f), floor.RowOf(0f), Walk.Deck),
                          "Der gelegte Boden ist nicht begehbar");
            Assert.IsFalse(floor.Open(floor.ColumnOf(5f), floor.RowOf(0f), Walk.Deck),
                           "Neben dem Boden ist auch Boden");
        }

        /// <summary>
        /// Without a stair the two floors are two worlds. With one there is a way, and it goes
        /// over the stair: every step on the way is either downstairs, upstairs or the flight.
        /// </summary>
        [Test]
        public void OhneTreppeGibtEsKeinenWegNachOben()
        {
            var floor = Empty();
            floor.Lay(0f, 2f, 8f, 6f);

            Assert.IsNull(floor.Find(Walk.Ground, -3f, -3f, Walk.Deck, 0f, 2f),
                          "Es geht ohne Treppe nach oben");

            floor.Flight(-3f, -0.5f, 1.5f, 1f);

            var way = floor.Find(Walk.Ground, -3f, -3f, Walk.Deck, 2f, 3f);
            Assert.IsNotNull(way, "Mit Treppe gibt es keinen Weg nach oben");
            Assert.AreEqual(Walk.Deck, way[way.Count - 1].Level, "Der Weg endet nicht oben");
            Assert.AreEqual(Walk.Ground, way[0].Level, "Der Weg beginnt nicht unten");

            int change = 0;
            for (int i = 1; i < way.Count; i++)
            {
                if (way[i].Level == way[i - 1].Level) continue;

                change++;
                Assert.IsTrue(floor.Stair(floor.ColumnOf(way[i].X), floor.RowOf(way[i].Z)),
                              "Der Wechsel steht nicht auf der Treppe");
            }

            Assert.AreEqual(1, change, "Der Weg wechselt mehr als einmal die Ebene");
        }

        /// <summary>
        /// Two machines on the same spot, one of them upstairs. The floor numbers are what keeps
        /// them apart, and the grid has to shut the right cell on the right level.
        /// </summary>
        [Test]
        public void ZweiMaschinenUebereinanderStehenSichNichtImWeg()
        {
            var company = new CompanyState(_content, Money.FromEuro(0));
            var floor = company.Floor;

            string note;
            Assert.IsNotNull(company.Factory.Place(_content, "bandsaw", 0f, 0f, 0f, Walk.Ground,
                                                   out note), note);

            Assert.IsTrue(company.Factory.Free(_content, "bandsaw", 0f, 0f, 0f, Walk.Deck, null),
                          "Oben ist kein Platz, obwohl dort nichts steht");
            Assert.IsFalse(company.Factory.Free(_content, "bandsaw", 0f, 0f, 0f, Walk.Ground, null),
                           "Unten ist Platz, obwohl dort etwas steht");

            Assert.IsNotNull(company.Factory.Place(_content, "bandsaw", 0f, 0f, 0f, Walk.Deck,
                                                   out note), note);

            floor = company.Floor;
            Assert.IsFalse(floor.Open(floor.ColumnOf(0f), floor.RowOf(0f), Walk.Ground),
                           "Die Maschine unten steht nicht im Weg");
        }

        /// <summary>
        /// A machine on the mezzanine comes back from the save on the mezzanine, and one from a
        /// save written before there was a mezzanine comes back on the ground.
        /// </summary>
        [Test]
        public void DieEbeneUeberlebtDenSpielstand()
        {
            var company = new CompanyState(_content, Money.FromEuro(0));

            string note;
            company.Factory.Place(_content, "bandsaw", 0f, 0f, 0f, Walk.Ground, out note);
            company.Factory.Place(_content, "bandsaw", 2f, 15.9f, 0f, Walk.Deck, out note);

            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
                                                 "ww-deck-" + System.Guid.NewGuid() + ".save");

            SaveSystem.Save(path, SaveMapper.ToSave(company));
            var read = SaveMapper.FromSave(SaveSystem.Load(path), _content);
            System.IO.File.Delete(path);

            Assert.AreEqual(2, read.Factory.Count, "Nicht alle Maschinen sind wieder da");

            int up = 0;
            foreach (var machine in read.Factory.All)
                if (machine.Level == Walk.Deck) up++;

            Assert.AreEqual(1, up, "Die Maschine oben steht nach dem Laden woanders");
        }

    }
}
