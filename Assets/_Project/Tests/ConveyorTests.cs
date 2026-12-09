using System.Collections.Generic;
using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Production;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// Transport as numbers. A parcel lies on a whole slot and moves a whole slot at a time, so
    /// everything here is exact: either the piece reached the next section or it did not.
    /// </summary>
    [TestFixture]
    public class ConveyorTests
    {
        /// <summary>The world at the end of a belt, written down so a test can read it back.</summary>
        sealed class Ends : IBeltEnds
        {
            public Inventory Box;
            public float BoxX;
            public float BoxZ;

            public readonly List<string> Fallen = new List<string>();

            public Inventory Taking(float x, float z, float height)
            {
                if (Box == null) return null;

                float dx = x - BoxX;
                float dz = z - BoxZ;

                return dx * dx + dz * dz < 1f ? Box : null;
            }

            public void Falls(ItemKey key, int count, float x, float z, float height)
            {
                Fallen.Add(key.ItemId + " x" + count);
            }
        }

        static ContentDatabase Content()
        {
            var db = new ContentDatabase();

            db.Add(new WoodDef { Id = "spruce", Name = "Fichte", Hardness = 1f });
            db.Add(new ItemDef { Id = "billet", Name = "Abschnitt", StackSize = 8 });
            db.Add(new ItemDef { Id = "blank", Name = "Rohling", StackSize = 16 });

            db.Add(new RecipeDef
            {
                Id = "cut_blank",
                Seconds = 1f,
                MinLevel = AutomationLevel.Hand,
                Input = { new ItemAmount { Item = "billet", Count = 1 } },
                Output = { new ItemAmount { Item = "blank", Count = 2 } }
            });

            db.Add(new MachineDef
            {
                Id = "auto_saw", Name = "Vollautomat", Level = AutomationLevel.FullAuto,
                FootprintX = 1f, FootprintZ = 1f, InputSlots = 2, OutputSlots = 2,
                PriceCents = 1000, Recipes = { "cut_blank" }
            });

            // One slot per tick, so counting ticks is counting slots.
            db.Add(new BeltDef
            {
                Id = "motor_belt", Name = "Motorband", Level = AutomationLevel.FullAuto,
                PriceCents = 500, Length = 1.5f, Slots = 6, SlotThousandths = 1000, PowerKw = 0.4f
            });

            db.Add(new BeltDef
            {
                Id = "crank_belt", Name = "Kurbelband", Level = AutomationLevel.Jig,
                PriceCents = 300, Length = 1.5f, Slots = 6, SlotThousandths = 1000, NeedsCrank = true
            });

            db.Add(new BeltDef
            {
                Id = "chute", Name = "Rutsche", Level = AutomationLevel.Tool,
                PriceCents = 100, Length = 1.5f, Slots = 6, SlotThousandths = 1000, NeedsSlope = true
            });

            return db;
        }

        static Belt Lay(Conveyors belts, ContentDatabase content, Factory factory, string kind,
                        float x, float z, float yaw = 0f, float height = 0.9f)
        {
            string note;
            var belt = belts.Place(content, factory, kind, x, z, yaw, height, out note);
            Assert.IsNotNull(belt, "Nicht hingelegt: " + note);
            return belt;
        }

        static Factory Powered()
        {
            return new Factory { PowerSupply = 5f };
        }

        [Test]
        public void EinPaketWandertBisAnsEndeUndFaelltDannHerunter()
        {
            var content = Content();
            var factory = Powered();
            var belts = new Conveyors();
            var ends = new Ends();

            var belt = Lay(belts, content, factory, "motor_belt", 0f, 0f);
            Assert.AreEqual(0, belts.PutOn(content, belt, new ItemKey("blank", "spruce"), 3));
            Assert.AreEqual(0, belt.Load[0].Slot, "Es liegt nicht hinten");

            belts.Step(content, factory, ends, 1);
            Assert.AreEqual(1, belt.Load[0].Slot, "Es bewegt sich nicht");

            // Six slots, so after five more it is at the front, and the sixth tick drops it.
            belts.Step(content, factory, ends, 4);
            Assert.AreEqual(5, belt.Load[0].Slot);
            Assert.AreEqual(0, ends.Fallen.Count, "Zu früh heruntergefallen");

            belts.Step(content, factory, ends, 1);
            Assert.AreEqual(0, belt.Load.Count, "Es liegt immer noch oben");
            Assert.AreEqual(1, ends.Fallen.Count, "Nichts auf dem Boden");
            Assert.AreEqual("blank x3", ends.Fallen[0], "Nicht alles heruntergefallen");
        }

        [Test]
        public void ZweiAbschnitteGebenAneinanderWeiter()
        {
            var content = Content();
            var factory = Powered();
            var belts = new Conveyors();
            var ends = new Ends();

            // Carrying north, one behind the other: middles one and a half metres apart.
            var first = Lay(belts, content, factory, "motor_belt", 0f, 0f);
            var second = Lay(belts, content, factory, "motor_belt", 0f, 1.8f);

            belts.PutOn(content, first, new ItemKey("blank", "spruce"), 1);
            belts.Step(content, factory, ends, 6);

            Assert.AreEqual(0, first.Load.Count, "Der erste hält es fest");
            Assert.AreEqual(1, second.Load.Count, "Der zweite hat nichts bekommen");
            Assert.AreEqual(0, second.Load[0].Slot, "Es liegt nicht am Anfang des zweiten");
            Assert.AreEqual(0, ends.Fallen.Count, "Es ist heruntergefallen statt weitergegeben");
        }

        [Test]
        public void EinBandLiefertInDieKisteUndInDieMaschine()
        {
            var content = Content();
            var factory = Powered();
            var belts = new Conveyors();

            var ends = new Ends { Box = new Inventory(4, content), BoxX = 0f, BoxZ = 1.1f };

            var toBox = Lay(belts, content, factory, "motor_belt", 0f, 0f);
            belts.PutOn(content, toBox, new ItemKey("blank", "spruce"), 2);
            belts.Step(content, factory, ends, 6);

            Assert.AreEqual(2, ends.Box.CountOf(new ItemKey("blank", "spruce")), "Nichts in der Kiste");
            Assert.AreEqual(0, ends.Fallen.Count, "Daneben gefallen");

            // Now a machine at the end instead: the belt fills its input.
            string note;
            var machine = factory.Place(content, "auto_saw", 4f, 1.4f, 0f, out note);
            Assert.IsNotNull(machine, note);

            var toMachine = Lay(belts, content, factory, "motor_belt", 4f, 0f);
            belts.PutOn(content, toMachine, new ItemKey("billet", "spruce"), 2);
            belts.Step(content, factory, ends, 6);

            Assert.AreEqual(2, machine.Input.CountOf(new ItemKey("billet", "spruce")),
                            "Die Maschine hat nichts bekommen");
        }

        /// <summary>
        /// The whole point of a line: the saw puts its work on the belt by itself and the belt
        /// carries it off. Nobody stands anywhere.
        /// </summary>
        [Test]
        public void EinBandZiehtAusDerMaschineUndNiemandStehtDabei()
        {
            var content = Content();
            var factory = Powered();
            var belts = new Conveyors();
            var ends = new Ends { Box = new Inventory(4, content), BoxX = 0f, BoxZ = 1.9f };

            string note;
            var machine = factory.Place(content, "auto_saw", 0f, -1.4f, 0f, out note);
            Assert.IsNotNull(machine, note);

            machine.Input.Add(new ItemKey("billet", "spruce"), 2);

            var belt = Lay(belts, content, factory, "motor_belt", 0f, 0.4f);

            // One second a cut, six ticks a belt length: forty ticks carries both pieces through.
            for (int i = 0; i < 40; i++)
            {
                factory.Step(content, 1);
                belts.Step(content, factory, ends, 1);
            }

            Assert.AreEqual(0, machine.Output.TotalItems, "Die Ausgabekiste läuft über");
            Assert.AreEqual(4, ends.Box.CountOf(new ItemKey("blank", "spruce")),
                            "Die Rohlinge sind nicht in der Kiste angekommen");
        }

        [Test]
        public void DasKurbelbandLaeuftNurSolangeJemandKurbelt()
        {
            var content = Content();
            var factory = Powered();
            var belts = new Conveyors();
            var ends = new Ends();

            var belt = Lay(belts, content, factory, "crank_belt", 0f, 0f);
            belts.PutOn(content, belt, new ItemKey("blank", "spruce"), 1);

            belts.Step(content, factory, ends, 10);
            Assert.AreEqual(0, belt.Load[0].Slot, "Es läuft ohne Kurbel");
            Assert.AreEqual(BeltStop.NoCrank, belt.Stop);

            belt.Cranked = true;
            belts.Step(content, factory, ends, 3);
            Assert.AreEqual(3, belt.Load[0].Slot, "Gekurbelt und es rührt sich nicht");
        }

        /// <summary>A chute lives off the drop. Flat on flat it does nothing.</summary>
        [Test]
        public void DieRutscheBrauchtGefaelle()
        {
            var content = Content();
            var factory = Powered();
            var belts = new Conveyors();
            var ends = new Ends();

            var upper = Lay(belts, content, factory, "chute", 0f, 0f, 0f, 0.9f);
            var flat = Lay(belts, content, factory, "chute", 0f, 1.8f, 0f, 0.9f);

            belts.PutOn(content, upper, new ItemKey("blank", "spruce"), 1);

            belts.Step(content, factory, ends, 8);
            Assert.AreEqual(BeltStop.NoSlope, upper.Stop, "Sie rutscht ohne Gefälle");
            Assert.AreEqual(0, upper.Load[0].Slot, "Das Paket bewegt sich trotzdem");

            // The second one lower and it runs.
            flat.Height = 0.5f;
            belts.Step(content, factory, ends, 6);

            Assert.AreEqual(0, upper.Load.Count, "Es liegt immer noch oben");
            Assert.AreEqual(1, flat.Load.Count, "Unten ist nichts angekommen");
        }

        [Test]
        public void EinVollesBandStautsichStattZuVerlieren()
        {
            var content = Content();
            var factory = Powered();
            var belts = new Conveyors();
            var ends = new Ends { Box = new Inventory(1, content), BoxX = 0f, BoxZ = 1.1f };

            // One slot in the box, and something in it that nothing stacks onto.
            ends.Box.Add(new ItemKey("billet", "spruce"), 8);

            var belt = Lay(belts, content, factory, "motor_belt", 0f, 0f);
            belts.PutOn(content, belt, new ItemKey("blank", "spruce"), 1);

            belts.Step(content, factory, ends, 12);

            Assert.AreEqual(1, belt.Load.Count, "Das Paket ist verschwunden");
            Assert.AreEqual(5, belt.Load[0].Slot, "Es steht nicht vorne an");
            Assert.AreEqual(BeltStop.Blocked, belt.Stop);
            Assert.AreEqual(0, ends.Fallen.Count, "Vor einer vollen Kiste auf den Boden geworfen");
        }

        [Test]
        public void PaketeFahrenNichtDurcheinander()
        {
            var content = Content();
            var factory = Powered();
            var belts = new Conveyors();
            var ends = new Ends { Box = new Inventory(1, content), BoxX = 0f, BoxZ = 1.1f };
            ends.Box.Add(new ItemKey("billet", "spruce"), 8);

            var belt = Lay(belts, content, factory, "motor_belt", 0f, 0f);
            belts.PutOn(content, belt, new ItemKey("blank", "spruce"), 1);
            belts.Step(content, factory, ends, 1);
            belts.PutOn(content, belt, new ItemKey("billet", "spruce"), 1);

            belts.Step(content, factory, ends, 20);

            Assert.AreEqual(2, belt.Load.Count, "Ein Paket ist weg");
            Assert.AreEqual(5, belt.Load[0].Slot);
            Assert.AreEqual(4, belt.Load[1].Slot, "Sie liegen übereinander");
        }

        [Test]
        public void EinAbschnittLiegtNichtImAnderenUndNichtInDerMaschine()
        {
            var content = Content();
            var factory = Powered();
            var belts = new Conveyors();
            string note;

            Assert.IsNotNull(factory.Place(content, "auto_saw", 4f, 0f, 0f, out note), note);

            Lay(belts, content, factory, "motor_belt", 0f, 0f);

            Assert.IsNull(belts.Place(content, factory, "motor_belt", 0f, 0.5f, 0f, 0.9f, out note),
                          "Zwei Abschnitte im selben Fleck");
            Assert.IsNull(belts.Place(content, factory, "motor_belt", 4f, 0f, 0f, 0.9f, out note),
                          "Ein Abschnitt in der Maschine");

            // Half a metre higher they cross, one over the other.
            Assert.IsNotNull(belts.Place(content, factory, "motor_belt", 0f, 0f, 90f, 1.5f, out note), note);
        }

        [Test]
        public void EinBandKostetGeldUndKommtWiederWeg()
        {
            var content = Content();
            var company = new CompanyState(content, new Money(500));
            string note;

            var belt = company.TryBuyBelt(content.Belt("motor_belt"), 0f, 0f, 0f, 0.9f, out note);
            Assert.IsNotNull(belt, note);
            Assert.AreEqual(0L, company.Wallet.Balance.Cents);

            company.Conveyors.PutOn(content, belt, new ItemKey("blank", "spruce"), 1);
            Assert.IsFalse(company.ScrapBelt(belt, out note), "Weggeräumt mit Ware drauf");

            ItemKey key;
            int count;
            Assert.IsTrue(company.Conveyors.TakeOff(belt, out key, out count));
            Assert.AreEqual("blank", key.ItemId);
            Assert.AreEqual(1, count);

            Assert.IsTrue(company.ScrapBelt(belt, out note), note);
            Assert.AreEqual(250L, company.Wallet.Balance.Cents, "Die Hälfte kommt nicht zurück");
            Assert.AreEqual(0, company.Conveyors.Count);
        }

        [Test]
        public void DerTaktHaengtNichtAnDerBildrate()
        {
            var content = Content();
            var ends = new Ends();

            var once = new Conveyors();
            var piecewise = new Conveyors();
            var factoryA = Powered();
            var factoryB = Powered();

            var a = Lay(once, content, factoryA, "motor_belt", 0f, 0f);
            var b = Lay(piecewise, content, factoryB, "motor_belt", 0f, 0f);

            once.PutOn(content, a, new ItemKey("blank", "spruce"), 1);
            piecewise.PutOn(content, b, new ItemKey("blank", "spruce"), 1);

            once.Step(content, factoryA, ends, 4);
            for (int i = 0; i < 4; i++) piecewise.Step(content, factoryB, ends, 1);

            Assert.AreEqual(a.Load[0].Slot, b.Load[0].Slot, "Vier Takte sind nicht viermal einer");
            Assert.AreEqual(a.Carry, b.Carry);
        }
    }
}
