using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;

namespace WoodWorkshop.Tests
{
    public class InventoryTests
    {
        static ContentDatabase Content()
        {
            var db = new ContentDatabase();
            db.Add(new ItemDef { Id = "dowel", Name = "Duebel", StackSize = 100 });
            db.Add(new ItemDef { Id = "log", Name = "Stamm", StackSize = 1, Heavy = true });
            db.Add(new WoodDef { Id = "beech", Name = "Buche", NamePrefix = "Buchen" });
            return db;
        }

        [Test]
        public void StacksUpToTheLimitAndThenUsesTheNextSlot()
        {
            var inventory = new Inventory(2, Content());
            var key = new ItemKey("dowel", "beech");

            Assert.AreEqual(0, inventory.Add(key, 150));
            Assert.AreEqual(150, inventory.CountOf(key));
            Assert.AreEqual(100, inventory.Slot(0).Count);
            Assert.AreEqual(50, inventory.Slot(1).Count);
        }

        /// <summary>
        /// Shift and a click has to name the slot it moves to, because that is what the host
        /// is told about the move. A part filled stack comes before an empty slot, or a
        /// hundred dowels would lie in a hundred slots.
        /// </summary>
        [Test]
        public void NamesTheSlotThatWouldTakeIt()
        {
            var inventory = new Inventory(3, Content());
            var key = new ItemKey("dowel", "beech");

            Assert.AreEqual(0, inventory.RoomAt(key), "Der leere Kasten nimmt nichts an");

            inventory.AddAt(1, key, 40);
            Assert.AreEqual(1, inventory.RoomAt(key), "Der angefangene Stapel kommt nicht zuerst");

            inventory.AddAt(1, key, 60);
            Assert.AreEqual(0, inventory.RoomAt(key), "Der volle Stapel wird weiter angeboten");

            var other = new ItemKey("log", "beech");
            inventory.AddAt(0, other, 1);
            inventory.AddAt(2, other, 1);

            Assert.AreEqual(-1, inventory.RoomAt(key), "Der volle Kasten nimmt immer noch an");
            Assert.AreEqual(-1, inventory.RoomAt(ItemKey.None), "Nichts ist auch etwas");
        }

        [Test]
        public void ReturnsWhatDoesNotFit()
        {
            var inventory = new Inventory(1, Content());
            Assert.AreEqual(20, inventory.Add(new ItemKey("dowel"), 120));
        }

        [Test]
        public void WoodAndQualityMakeDifferentStacks()
        {
            var inventory = new Inventory(4, Content());
            inventory.Add(new ItemKey("dowel", "beech"), 10);
            inventory.Add(new ItemKey("dowel", "beech", Quality.Sanded), 10);
            inventory.Add(new ItemKey("dowel"), 10);

            Assert.AreEqual(10, inventory.CountOf(new ItemKey("dowel", "beech")));
            Assert.AreEqual(10, inventory.CountOf(new ItemKey("dowel", "beech", Quality.Sanded)));
            Assert.AreEqual(30, inventory.TotalItems);
        }

        [Test]
        public void RemoveTakesFromSeveralSlotsOrNothingAtAll()
        {
            var inventory = new Inventory(3, Content());
            var key = new ItemKey("dowel");
            inventory.Add(key, 250);

            Assert.IsFalse(inventory.Remove(key, 300));
            Assert.AreEqual(250, inventory.CountOf(key));
            Assert.IsTrue(inventory.Remove(key, 180));
            Assert.AreEqual(70, inventory.CountOf(key));
        }

        /// <summary>
        /// Dragging means a named slot, not the next free one. If this is wrong, things land
        /// somewhere else than where the player dropped them.
        /// </summary>
        [Test]
        public void ThingsGoIntoTheSlotTheyWereDroppedOn()
        {
            var inventory = new Inventory(4, Content());
            var key = new ItemKey("dowel", "beech");

            Assert.AreEqual(0, inventory.AddAt(2, key, 40));

            Assert.IsTrue(inventory.Slot(0).IsEmpty);
            Assert.IsTrue(inventory.Slot(1).IsEmpty);
            Assert.AreEqual(40, inventory.Slot(2).Count);
        }

        [Test]
        public void ASlotTakesOnlyItsOwnKindAndOnlyUpToAStack()
        {
            var inventory = new Inventory(3, Content());
            var dowel = new ItemKey("dowel", "beech");
            var log = new ItemKey("log", "beech");

            inventory.AddAt(0, dowel, 90);

            Assert.AreEqual(10, inventory.AddAt(0, dowel, 20), "Der Stapel laeuft ueber die Grenze");
            Assert.AreEqual(100, inventory.Slot(0).Count);
            Assert.AreEqual(1, inventory.AddAt(0, log, 1), "Ein Stamm passt in den Duebelstapel");
            Assert.AreEqual(1, inventory.AddAt(9, dowel, 1), "Ein Fach ausserhalb nimmt etwas an");
        }

        [Test]
        public void TakingFromOneSlotLeavesTheOthersAlone()
        {
            var inventory = new Inventory(3, Content());
            var key = new ItemKey("dowel", "beech");
            inventory.AddAt(0, key, 10);
            inventory.AddAt(1, key, 10);

            Assert.AreEqual(4, inventory.RemoveAt(0, 4));
            Assert.AreEqual(6, inventory.Slot(0).Count);
            Assert.AreEqual(10, inventory.Slot(1).Count);

            Assert.AreEqual(6, inventory.RemoveAt(0, 99), "Mehr nehmen als da ist muss gehen");
            Assert.IsTrue(inventory.Slot(0).IsEmpty);
            Assert.AreEqual(0, inventory.RemoveAt(0, 1));
        }

        [Test]
        public void TwoSlotsTradePlaces()
        {
            var inventory = new Inventory(3, Content());
            inventory.AddAt(0, new ItemKey("dowel", "beech"), 5);
            inventory.AddAt(2, new ItemKey("log", "beech"), 1);

            inventory.Swap(0, 2);

            Assert.AreEqual("log", inventory.Slot(0).Key.ItemId);
            Assert.AreEqual("dowel", inventory.Slot(2).Key.ItemId);

            inventory.Swap(0, 0);
            inventory.Swap(0, 7);
            Assert.AreEqual("log", inventory.Slot(0).Key.ItemId, "Ein Tausch ins Nichts raeumt das Fach ab");
        }

        /// <summary>
        /// Room is asked before anything is handed over, so half a batch never lands anywhere.
        /// Part filled stacks count, empty slots count, somebody else's stack does not.
        /// </summary>
        [Test]
        public void DerPlatzWirdVorherGezaehlt()
        {
            var content = Content();
            var box = new Inventory(3, content);
            var dowel = new ItemKey("dowel");

            Assert.AreEqual(300, box.RoomFor(dowel), "Drei leere Faecher fassen nicht drei Stapel");

            box.Add(dowel, 5);
            Assert.AreEqual(295, box.RoomFor(dowel));

            box.Add(new ItemKey("log", "beech"), 1);
            Assert.AreEqual(195, box.RoomFor(dowel), "Das besetzte Fach wird mitgezaehlt");

            box.Add(dowel, 195);
            Assert.AreEqual(0, box.RoomFor(dowel), "Die volle Kiste hat noch Platz");
        }

        /// <summary>A shelf makes room and leaves what lies there where it lies.</summary>
        [Test]
        public void EinRegalMachtPlatzUndRaeumtNichtsWeg()
        {
            var content = Content();
            var box = new Inventory(2, content);
            var dowel = new ItemKey("dowel");

            box.Add(dowel, 200);
            Assert.AreEqual(0, box.RoomFor(dowel));

            box.Grow(4);
            Assert.AreEqual(4, box.SlotCount);
            Assert.AreEqual(200, box.CountOf(dowel), "Die Duebel sind beim Umbau verschwunden");
            Assert.AreEqual(200, box.RoomFor(dowel));

            // Smaller is not a thing. Shrinking would have to throw something away.
            box.Grow(1);
            Assert.AreEqual(4, box.SlotCount, "Die Kiste ist geschrumpft");
        }
    }
}
