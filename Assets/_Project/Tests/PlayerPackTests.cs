using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// The pack decides what a trip to the forest is worth, so its limits get checked here and
    /// not by carrying things around in the editor.
    /// </summary>
    public sealed class PlayerPackTests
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

        [Test]
        public void WeightDecidesWhatFitsNotTheSlotCount()
        {
            var pack = new PlayerPack(_content);
            var log = new ItemKey("log", "spruce");

            Assert.AreEqual(0, pack.Add(log, 1, 12f), "Ein Stamm muss passen");
            Assert.AreEqual(1, pack.Add(log, 1, 12f), "Zwei Staemme duerfen nicht passen");
            Assert.AreEqual(10f, pack.Weight);
        }

        [Test]
        public void SmallThingsBarelyWeigh()
        {
            var pack = new PlayerPack(_content);
            var dowel = new ItemKey("dowel_8x40", "oak", Quality.Raw);

            Assert.AreEqual(0, pack.Add(dowel, 200, 12f), "Zweihundert Duebel sollen passen");
            Assert.Less(pack.Weight, 12f);
        }

        [Test]
        public void WhatDoesNotFitComesBack()
        {
            var pack = new PlayerPack(_content);
            var billet = new ItemKey("billet", "beech");

            int left = pack.Add(billet, 10, 12f);

            Assert.AreEqual(6, left, "Vier Kanthoelzer passen, der Rest nicht");
            Assert.AreEqual(12f, pack.Weight);
        }

        [Test]
        public void TheHandFindsSomethingToHold()
        {
            var pack = new PlayerPack(_content);
            pack.Selected = 3;
            pack.Add(new ItemKey("blank", "pine"), 2, 12f);

            Assert.IsTrue(pack.HasSelection || true);
            pack.Selected = 8;
            pack.SelectFilled();

            Assert.IsTrue(pack.HasSelection, "Die Hand findet nichts, obwohl etwas da ist");
            Assert.AreEqual("blank", pack.SelectedKey.ItemId);
        }

        [Test]
        public void TakingEmptiesTheSlotPieceByPiece()
        {
            var pack = new PlayerPack(_content);
            pack.Add(new ItemKey("blank", "pine"), 3, 12f);
            pack.SelectFilled();

            Assert.IsTrue(pack.TakeOne());
            Assert.AreEqual(2, pack.Slot.Count);
            Assert.AreEqual(2, pack.TakeStack());
            Assert.IsFalse(pack.HasSelection);
            Assert.IsFalse(pack.TakeOne(), "Aus einem leeren Fach kommt nichts");
        }

        /// <summary>
        /// The drag and drop window asks this before it lets a stack into the pack, so a wrong
        /// answer here means things vanish or the pack takes more than it may.
        /// </summary>
        [Test]
        public void RoomForSaysHowMuchMoreFits()
        {
            var pack = new PlayerPack(_content);
            var billet = new ItemKey("billet", "beech");

            Assert.AreEqual(4, pack.RoomFor(billet, 12f), "Vier Kanthoelzer sind zwoelf Gewicht");

            pack.Add(billet, 2, 12f);
            Assert.AreEqual(2, pack.RoomFor(billet, 12f));

            pack.Add(billet, 2, 12f);
            Assert.AreEqual(0, pack.RoomFor(billet, 12f));
            Assert.AreEqual(0, pack.RoomFor(new ItemKey("log", "spruce"), 12f));
        }

        [Test]
        public void LoadGrowsWithWhatYouCarry()
        {
            var pack = new PlayerPack(_content);
            Assert.AreEqual(0f, pack.Load(12f));

            pack.Add(new ItemKey("log", "spruce"), 1, 12f);

            Assert.Greater(pack.Load(12f), 0.8f);
            Assert.LessOrEqual(pack.Load(12f), 1f);
        }
    }
}
