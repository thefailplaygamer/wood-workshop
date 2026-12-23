using System.Collections.Generic;
using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Production;
using WoodWorkshop.Core.Simulation;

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

            public Inventory Giving(float x, float z, float height) => Taking(x, z, height);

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

            db.Add(new BeltDef
            {
                Id = "lift", Name = "Aufzug", Level = AutomationLevel.FullAuto,
                PriceCents = 900, Length = 0.7f, Width = 0.7f, Slots = 4,
                SlotThousandths = 1000, PowerKw = 1.1f, Lifts = true
            });

            db.Add(new BeltDef
            {
                Id = "merger", Name = "Merger", Level = AutomationLevel.FullAuto,
                PriceCents = 400, Length = 0.8f, Slots = 3, SlotThousandths = 1000,
                Junction = Junction.Merge
            });

            db.Add(new BeltDef
            {
                Id = "splitter", Name = "Splitter", Level = AutomationLevel.FullAuto,
                PriceCents = 400, Length = 0.8f, Slots = 3, SlotThousandths = 1000,
                Junction = Junction.Split
            });

            db.Add(new BeltDef
            {
                Id = "sorter", Name = "Sorter", Level = AutomationLevel.FullAuto,
                PriceCents = 400, Length = 0.8f, Slots = 3, SlotThousandths = 1000,
                Junction = Junction.Sort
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
        public void OhneSchalterNimmtSichEinBandNichtsAusDerKiste()
        {
            var content = Content();
            var factory = Powered();
            var belts = new Conveyors();

            var box = new Inventory(6, content);
            box.Add(new ItemKey("blank", "spruce"), 20);

            // The section starts at the box: carrying north, its back end is at z of the box.
            var belt = Lay(belts, content, factory, "motor_belt", 0f, 0.75f);
            var ends = new Ends { Box = box, BoxX = 0f, BoxZ = 0f };

            belts.Step(content, factory, ends, 4);

            Assert.AreEqual(0, belt.Load.Count, "Es hat sich etwas genommen, ohne gefragt zu sein");
            Assert.AreEqual(20, box.TotalItems, "Die Kiste ist leerer geworden");
        }

        [Test]
        public void MitSchalterZapftEinBandDieKisteAn()
        {
            var content = Content();
            var factory = Powered();
            var belts = new Conveyors();

            var box = new Inventory(6, content);
            box.Add(new ItemKey("blank", "spruce"), 20);

            var belt = Lay(belts, content, factory, "motor_belt", 0f, 0.75f);
            belt.Tap = true;

            var ends = new Ends { Box = box, BoxX = 0f, BoxZ = 0f };

            belts.Step(content, factory, ends, 1);

            Assert.AreEqual(1, belt.Load.Count, "Nichts aufgelegt");
            Assert.AreEqual("blank", belt.Load[0].Key.ItemId);

            // A stack at a time, which for a blank is sixteen.
            Assert.AreEqual(16, belt.Load[0].Count, "Nicht ein Stapel");
            Assert.AreEqual(4, box.TotalItems, "Aus der Kiste ist das Falsche verschwunden");
        }

        [Test]
        public void EineStreckeStehtInEinerReiheUndKostetJedenAbschnitt()
        {
            var content = Content();
            var company = new CompanyState(content, new Money(2000));

            var def = content.Belt("motor_belt");

            string note;
            int placed = company.TryBuyBeltRun(def, 0f, 0f, 0f, 6f, 0.9f, out note);

            // Four sections of one and a half metres fit in six, and four fit in the purse.
            Assert.AreEqual(4, placed, "Nicht die ganze Strecke: " + note);
            Assert.AreEqual(4, company.Conveyors.Count);
            Assert.AreEqual(0, company.Wallet.Balance.Cents, "Falsch abgerechnet");

            float last = -1f;
            foreach (var belt in company.Conveyors.All)
            {
                Assert.AreEqual(0f, belt.X, 0.01f, "Die Reihe hat einen Knick");
                Assert.AreEqual(0f, belt.Yaw, 0.01f, "Ein Abschnitt liegt quer");
                Assert.Greater(belt.Z, last, "Die Abschnitte stehen nicht hintereinander");
                last = belt.Z;
            }
        }

        /// <summary>
        /// A line out of a box has to pull on its own. Looking for the switch with a wrench
        /// first was the oldest thing wrong with transport, and only the first section may
        /// pull: the rest take what the one in front hands them.
        /// </summary>
        [Test]
        public void NurDerErsteAbschnittZapftDasLagerAn()
        {
            var content = Content();
            var company = new CompanyState(content, new Money(2000));

            string note;
            int placed = company.TryBuyBeltRun(content.Belt("motor_belt"), 0f, 0f, 0f, 6f, 0.9f,
                                               true, out note);

            Assert.AreEqual(4, placed, "Nicht die ganze Strecke: " + note);

            int taps = 0;
            foreach (var belt in company.Conveyors.All) if (belt.Tap) taps++;

            Assert.AreEqual(1, taps, "Nicht genau ein Abschnitt zapft an");
            Assert.IsTrue(company.Conveyors.At(0).Tap, "Der falsche Abschnitt zapft an");
        }

        [Test]
        public void EineStreckeHoertAufWennDasGeldAusgeht()
        {
            var content = Content();
            var company = new CompanyState(content, new Money(1100));

            string note;
            int placed = company.TryBuyBeltRun(content.Belt("motor_belt"), 0f, 0f, 0f, 9f, 0.9f,
                                               out note);

            Assert.AreEqual(2, placed, "Mehr gestellt als bezahlt");
            Assert.AreEqual(100, company.Wallet.Balance.Cents);
            Assert.IsNotNull(note, "Kein Wort darueber, warum Schluss war");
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

        /// <summary>
        /// A switch sends the pieces to both lines in turn. One line only would be a section
        /// with an extra price tag.
        /// </summary>
        [Test]
        public void DieWeicheSchicktAbwechselndNachLinksUndRechts()
        {
            var content = Content();
            var factory = Powered();
            var belts = new Conveyors();
            var ends = new Ends();

            // The switch carries north, one line goes on north, the other east.
            var switcher = Lay(belts, content, factory, "splitter", 0f, 0f);
            var ahead = Lay(belts, content, factory, "motor_belt", 0f, 1.4f);
            var aside = Lay(belts, content, factory, "motor_belt", 1.2f, 0.65f, 90f);

            int straight = 0;
            int sideways = 0;

            // Four pieces, one at a time, both lines kept clear so nothing jams.
            for (int round = 0; round < 4; round++)
            {
                Assert.AreEqual(0, belts.PutOn(content, switcher, new ItemKey("blank", "spruce"), 1));
                belts.Step(content, factory, ends, 4);

                straight += ahead.Load.Count;
                sideways += aside.Load.Count;

                ahead.Load.Clear();
                aside.Load.Clear();
            }

            Assert.AreEqual(2, straight, "Nicht die Hälfte nach vorne");
            Assert.AreEqual(2, sideways, "Nicht die Hälfte zur Seite");
        }

        /// <summary>Two lines into one, and nothing of either is lost.</summary>
        [Test]
        public void DieZusammenfuehrungNimmtVonBeidenSeiten()
        {
            var content = Content();
            var factory = Powered();
            var belts = new Conveyors();
            var ends = new Ends { Box = new Inventory(8, content), BoxX = 0f, BoxZ = 1.3f };

            var merger = Lay(belts, content, factory, "merger", 0f, 0f);
            var left = Lay(belts, content, factory, "motor_belt", -1.2f, -0.4f, 90f);
            var right = Lay(belts, content, factory, "motor_belt", 0f, -1.4f);

            belts.PutOn(content, left, new ItemKey("blank", "spruce"), 1);
            belts.PutOn(content, right, new ItemKey("billet", "spruce"), 1);

            belts.Step(content, factory, ends, 20);

            Assert.AreEqual(1, ends.Box.CountOf(new ItemKey("blank", "spruce")),
                            "Von links ist nichts angekommen");
            Assert.AreEqual(1, ends.Box.CountOf(new ItemKey("billet", "spruce")),
                            "Von rechts ist nichts angekommen");
            Assert.AreEqual(0, ends.Fallen.Count, "Etwas ist heruntergefallen");
        }

        /// <summary>
        /// Both feeds hand over in the same tick. A plain section only takes at its back, so
        /// one of the two would have to wait, and that is the whole reason a merger exists.
        /// </summary>
        [Test]
        public void ZweiLinienGebenImSelbenTaktAb()
        {
            var content = Content();
            var factory = Powered();
            var belts = new Conveyors();
            var ends = new Ends();

            var merger = Lay(belts, content, factory, "merger", 0f, 0f);
            var left = Lay(belts, content, factory, "motor_belt", -1.2f, -0.4f, 90f);
            var right = Lay(belts, content, factory, "motor_belt", 0f, -1.4f);

            // Both pieces at the front of their section, so both hand over next tick.
            left.Load.Add(new Ride { Key = new ItemKey("blank", "spruce"), Count = 1, Slot = 5 });
            right.Load.Add(new Ride { Key = new ItemKey("billet", "spruce"), Count = 1, Slot = 5 });

            belts.Step(content, factory, ends, 1);

            Assert.AreEqual(2, merger.Load.Count, "Einer musste warten");
            Assert.AreEqual(0, left.Load.Count);
            Assert.AreEqual(0, right.Load.Count);
        }

        /// <summary>
        /// The sorter reads what rides past: what is set goes straight on, the rest to the
        /// side. Nothing is thrown away, and a full line makes a jam and not a loss.
        /// </summary>
        [Test]
        public void DerSortiererSchicktDasEingestellteGeradeaus()
        {
            var content = Content();
            var factory = Powered();
            var belts = new Conveyors();
            var ends = new Ends();

            var sorter = Lay(belts, content, factory, "sorter", 0f, 0f);
            var ahead = Lay(belts, content, factory, "motor_belt", 0f, 1.4f);
            var aside = Lay(belts, content, factory, "motor_belt", 1.2f, 0.65f, 90f);

            sorter.Wanted = "blank";

            belts.PutOn(content, sorter, new ItemKey("blank", "spruce"), 1);
            belts.Step(content, factory, ends, 3);

            Assert.AreEqual(1, ahead.Load.Count, "Das Eingestellte fährt nicht gerade weiter");
            Assert.AreEqual(0, aside.Load.Count);

            ahead.Load.Clear();

            belts.PutOn(content, sorter, new ItemKey("billet", "spruce"), 1);
            belts.Step(content, factory, ends, 3);

            Assert.AreEqual(0, ahead.Load.Count, "Der Rest fährt trotzdem gerade weiter");
            Assert.AreEqual(1, aside.Load.Count, "Der Rest geht nicht zur Seite");
        }

        /// <summary>
        /// A sorter with nobody telling it anything behaves like a section. Guessing would be
        /// worse than carrying on.
        /// </summary>
        [Test]
        public void EinSortiererOhneEinstellungSchicktAllesZurSeite()
        {
            var content = Content();
            var factory = Powered();
            var belts = new Conveyors();
            var ends = new Ends();

            var sorter = Lay(belts, content, factory, "sorter", 0f, 0f);
            var aside = Lay(belts, content, factory, "motor_belt", 1.2f, 0.65f, 90f);

            belts.PutOn(content, sorter, new ItemKey("blank", "spruce"), 1);
            belts.Step(content, factory, ends, 3);

            Assert.AreEqual(1, aside.Load.Count, "Ohne Einstellung bleibt alles liegen");
            Assert.AreEqual(0, ends.Fallen.Count, "Ohne Einstellung geht etwas verloren");
        }

        /// <summary>
        /// What is set waits for its own line. Sending it to the side would mean a sorter in
        /// front of a jam quietly sorts wrong.
        /// </summary>
        [Test]
        public void DasEingestellteWartetAufSeineLinie()
        {
            var content = Content();
            var factory = Powered();
            var belts = new Conveyors();
            var ends = new Ends();

            var sorter = Lay(belts, content, factory, "sorter", 0f, 0f);
            var ahead = Lay(belts, content, factory, "motor_belt", 0f, 1.4f);
            var aside = Lay(belts, content, factory, "motor_belt", 1.2f, 0.65f, 90f);

            sorter.Wanted = "blank";

            // A full crate at the end of the line ahead, and the line full to the back. Now it
            // really stands still, instead of making room again next tick.
            ends.Box = new Inventory(1, content);
            ends.BoxX = 0f;
            ends.BoxZ = 2.45f;
            ends.Box.Add(new ItemKey("billet", "spruce"), 8);

            for (int slot = 0; slot < 6; slot++)
                ahead.Load.Add(new Ride
                {
                    Key = new ItemKey("blank", "spruce"), Count = 1, Slot = 5 - slot
                });

            belts.PutOn(content, sorter, new ItemKey("blank", "spruce"), 1);
            belts.Step(content, factory, ends, 4);

            Assert.AreEqual(6, ahead.Load.Count, "Die Linie davor ist doch nicht verstopft");
            Assert.AreEqual(1, sorter.Load.Count, "Es ist trotzdem losgefahren");
            Assert.AreEqual(0, aside.Load.Count, "Falsch sortiert, nur weil vorne etwas stand");
            Assert.AreEqual(BeltStop.Blocked, sorter.Stop);
        }

        // ---- the lift ------------------------------------------------------------------

        /// <summary>
        /// Two sections one above the other are two lines. A parcel that found its way from the
        /// ground floor onto the mezzanine without a lift would make the whole floor pointless.
        /// </summary>
        [Test]
        public void ZweiEbenenSindZweiStrecken()
        {
            var content = Content();
            var factory = Powered();
            var belts = new Conveyors();

            var below = Lay(belts, content, factory, "motor_belt", 0f, 0f);

            string note;
            var above = belts.Place(content, factory, "motor_belt", 0f, 1.5f, 0f, 3.8f,
                                    Walk.Deck, out note);
            Assert.IsNotNull(above, note);

            below.Load.Add(new Ride { Key = new ItemKey("blank", "spruce"), Count = 4, Slot = 5 });

            belts.Step(content, factory, null, 2);

            Assert.AreEqual(0, above.Pieces, "Oben liegt etwas, das nie hochgefahren ist");
        }

        /// <summary>
        /// With a lift between them the parcel goes up: onto the lift, up the shaft, and over
        /// onto the section on the mezzanine.
        /// </summary>
        [Test]
        public void DerAufzugBringtDasPaketNachOben()
        {
            var content = Content();
            var factory = Powered();
            var belts = new Conveyors();

            // Ground: a belt carrying north, the lift at its end.
            var below = Lay(belts, content, factory, "motor_belt", 0f, 0f);
            var hoist = Lay(belts, content, factory, "lift", 0f, 1.1f);

            string note;
            var above = belts.Place(content, factory, "motor_belt", 0f, 2.2f, 0f, 3.8f,
                                    Walk.Deck, out note);
            Assert.IsNotNull(above, note);

            below.Load.Add(new Ride { Key = new ItemKey("blank", "spruce"), Count = 4, Slot = 5 });

            belts.Step(content, factory, null, 1);
            Assert.AreEqual(4, hoist.Pieces, "Das Paket ist nicht auf den Aufzug gekommen");
            Assert.AreEqual(0, below.Pieces, "Das Paket liegt noch unten");

            // Four slots at one slot a tick, then over the top.
            belts.Step(content, factory, null, 5);

            Assert.AreEqual(4, above.Pieces, "Oben ist nichts angekommen");
            Assert.AreEqual(0, hoist.Pieces, "Das Paket steht noch im Aufzug");
        }

        /// <summary>
        /// A lift with nothing above it hands over to nobody. It fills up and stops, which is
        /// what every blocked section does, and it does not throw the parcel off the top.
        /// </summary>
        [Test]
        public void EinAufzugInsNichtsStautSich()
        {
            var content = Content();
            var factory = Powered();
            var belts = new Conveyors();

            var hoist = Lay(belts, content, factory, "lift", 0f, 0f);
            hoist.Load.Add(new Ride { Key = new ItemKey("blank", "spruce"), Count = 4, Slot = 3 });

            var ends = new Ends();
            belts.Step(content, factory, ends, 3);

            Assert.AreEqual(4, hoist.Pieces, "Das Paket ist aus dem Aufzug verschwunden");
            Assert.AreEqual(BeltStop.Blocked, hoist.Stop, "Der Aufzug meldet sich nicht als gestaut");
        }

        /// <summary>
        /// The lift feeds a machine standing on the mezzanine, and not the one under it. Which
        /// floor a machine is on decides who hands it anything.
        /// </summary>
        [Test]
        public void DerAufzugFuettertDieMaschineOben()
        {
            var content = Content();
            var factory = Powered();
            var belts = new Conveyors();

            string note;
            var below = factory.Place(content, "auto_saw", 0f, 2.05f, 0f, Walk.Ground, out note);
            Assert.IsNotNull(below, note);

            var above = factory.Place(content, "auto_saw", 0f, 2.05f, 0f, Walk.Deck, out note);
            Assert.IsNotNull(above, note);

            var hoist = Lay(belts, content, factory, "lift", 0f, 1.1f);
            hoist.Load.Add(new Ride { Key = new ItemKey("billet", "spruce"), Count = 2, Slot = 3 });

            belts.Step(content, factory, null, 2);

            Assert.AreEqual(2, above.Input.CountOf(new ItemKey("billet", "spruce")),
                            "Die Maschine oben hat nichts bekommen");
            Assert.AreEqual(0, below.Input.CountOf(new ItemKey("billet", "spruce")),
                            "Die Maschine unten hat etwas bekommen");
        }
    }
}
