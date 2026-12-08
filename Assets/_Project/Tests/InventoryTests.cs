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
    }
}
