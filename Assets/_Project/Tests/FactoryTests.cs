using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Production;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// The workshop as numbers. Machines are entries in a list that is stepped in one pass, and
    /// everything here runs without Unity, which is the whole point of putting it in the core.
    /// </summary>
    [TestFixture]
    public class FactoryTests
    {
        static ContentDatabase Content()
        {
            var db = new ContentDatabase();

            db.Add(new WoodDef { Id = "spruce", Name = "Fichte", Hardness = 1f });
            db.Add(new WoodDef { Id = "beech", Name = "Buche", Hardness = 2f });

            db.Add(new ItemDef { Id = "billet", Name = "Abschnitt", StackSize = 8, HasWood = true });
            db.Add(new ItemDef { Id = "blank", Name = "Rohling", StackSize = 16, HasWood = true });
            // Sawdust is the one thing here without a wood, the same as in the real content.
            db.Add(new ItemDef { Id = "sawdust", Name = "Spaene", StackSize = 20, HasWood = false,
                                 Extracted = true });

            db.Add(new RecipeDef
            {
                Id = "cut_blank",
                Station = "bench",
                Seconds = 2f,
                MinLevel = AutomationLevel.Hand,
                Input = { new ItemAmount { Item = "billet", Count = 1 } },
                Output = { new ItemAmount { Item = "blank", Count = 3 }, new ItemAmount { Item = "sawdust", Count = 1 } }
            });

            // Half automatic: runs while somebody stands next to it.
            db.Add(new MachineDef
            {
                Id = "jig_saw",
                Name = "Vorrichtung",
                Level = AutomationLevel.SemiAuto,
                FootprintX = 1f,
                FootprintZ = 1f,
                InputSlots = 2,
                OutputSlots = 2,
                Recipes = { "cut_blank" }
            });

            // Fully automatic, draws current and wears out after one hour.
            db.Add(new MachineDef
            {
                Id = "auto_saw",
                Name = "Vollautomat",
                Level = AutomationLevel.FullAuto,
                PowerKw = 2f,
                FootprintX = 2f,
                FootprintZ = 1f,
                InputSlots = 2,
                OutputSlots = 4,
                ServiceHours = 1f,
                PriceCents = 20000,
                Recipes = { "cut_blank" }
            });

            return db;
        }

        static Machine Put(Factory factory, ContentDatabase content, string kind,
                           float x = 0f, float z = 0f, float yaw = 0f)
        {
            string note;
            var machine = factory.Place(content, kind, x, z, yaw, out note);
            Assert.IsNotNull(machine, "Nicht hingestellt: " + note);
            return machine;
        }

        [Test]
        public void EinVollautomatProduziertOhneSpieler()
        {
            var content = Content();
            var factory = new Factory();

            var machine = Put(factory, content, "auto_saw");
            machine.Input.Add(new ItemKey("billet", "spruce"), 1);

            // Two seconds of spruce are twenty ticks. One short of it nothing is out yet.
            factory.Step(content, 19);
            Assert.AreEqual(0, machine.Output.TotalItems, "Zu frueh fertig");
            Assert.IsTrue(machine.Running, "Die Maschine laeuft nicht");

            factory.Step(content, 1);

            Assert.AreEqual(3, machine.Output.CountOf(new ItemKey("blank", "spruce")), "Keine Rohlinge");
            Assert.AreEqual(1, machine.Output.CountOf(new ItemKey("sawdust")), "Keine Spaene");
            Assert.AreEqual(0, machine.Input.TotalItems, "Der Abschnitt liegt noch drin");
        }

        /// <summary>The wood goes in and the same wood comes out, never a mixed dowel.</summary>
        [Test]
        public void DasHolzBleibtDasselbeUndHartesDauertLaenger()
        {
            var content = Content();
            var factory = new Factory();

            var machine = Put(factory, content, "auto_saw");
            machine.Input.Add(new ItemKey("billet", "beech"), 1);

            // Beech works twice as slow, so twenty ticks are not enough.
            factory.Step(content, 20);
            Assert.AreEqual(0, machine.Output.TotalItems, "Buche geht so schnell wie Fichte");

            factory.Step(content, 20);
            Assert.AreEqual(3, machine.Output.CountOf(new ItemKey("blank", "beech")), "Buche wird zu Fichte");
            Assert.AreEqual(0, machine.Output.CountOf(new ItemKey("blank", "spruce")));
        }

        [Test]
        public void DerHalbautomatBrauchtJemandenDaneben()
        {
            var content = Content();
            var factory = new Factory();

            var machine = Put(factory, content, "jig_saw");
            machine.Input.Add(new ItemKey("billet", "spruce"), 1);

            factory.Step(content, 30);
            Assert.AreEqual(0, machine.Output.TotalItems, "Laeuft ohne Spieler");
            Assert.AreEqual(MachineStop.NoHand, machine.Stop);

            machine.Attended = true;
            factory.Step(content, 20);
            Assert.AreEqual(3, machine.Output.CountOf(new ItemKey("blank", "spruce")), "Laeuft auch mit Spieler nicht");
        }

        /// <summary>
        /// Work that cannot be put down is not thrown away. The machine stands there holding
        /// the finished batch until somebody empties the box.
        /// </summary>
        [Test]
        public void EineVolleKisteHaeltDieMaschineAnStattZuVerlieren()
        {
            var content = Content();
            var factory = new Factory();

            var machine = Put(factory, content, "auto_saw");
            machine.Input.Add(new ItemKey("billet", "spruce"), 2);

            // Fill the output with other things, so nothing fits any more.
            for (int i = 0; i < machine.Output.SlotCount; i++)
                machine.Output.AddAt(i, new ItemKey("blank", "beech"), 16);

            factory.Step(content, 40);

            Assert.AreEqual(MachineStop.OutputFull, machine.Stop, "Die Maschine merkt die volle Kiste nicht");
            Assert.AreEqual(1, machine.Input.TotalItems, "Mehr als ein Abschnitt verbraucht");
            Assert.AreEqual(64, machine.Output.TotalItems, "In der vollen Kiste liegt mehr als vorher");

            // Room again, and the batch that was waiting comes out at once.
            machine.Output.Clear();
            factory.Step(content, 1);
            Assert.AreEqual(3, machine.Output.CountOf(new ItemKey("blank", "spruce")), "Die fertige Ladung ist weg");
        }

        /// <summary>
        /// A machine that stands around draws nothing. Only what actually runs is on the bill,
        /// and when the connection is too small it is the one later in the list that stops.
        /// </summary>
        [Test]
        public void StromReichtNichtFuerAlle()
        {
            var content = Content();
            var factory = new Factory { PowerSupply = 3.5f };

            var first = Put(factory, content, "auto_saw", 0f, 0f);
            var second = Put(factory, content, "auto_saw", 4f, 0f);

            first.Input.Add(new ItemKey("billet", "spruce"), 1);
            second.Input.Add(new ItemKey("billet", "spruce"), 1);

            factory.Step(content, 20);

            Assert.AreEqual(3, first.Output.CountOf(new ItemKey("blank", "spruce")), "Die erste laeuft nicht");
            Assert.AreEqual(0, second.Output.TotalItems, "Die zweite laeuft ohne Strom");
            Assert.AreEqual(MachineStop.NoPower, second.Stop);
            Assert.AreEqual(2f, factory.PowerUse, 0.001f, "Der Verbrauch stimmt nicht");

            // A machine with nothing to do draws nothing, so the first one gets work again
            // before the draw of two running machines can be counted.
            factory.PowerSupply = 5f;
            first.Input.Add(new ItemKey("billet", "spruce"), 1);
            second.Output.Clear();

            factory.Step(content, 20);

            Assert.AreEqual(3, second.Output.CountOf(new ItemKey("blank", "spruce")), "Die zweite laeuft immer noch nicht");
            Assert.AreEqual(4f, factory.PowerUse, 0.001f, "Zwei laufende Maschinen ziehen nicht vier Kilowatt");
        }

        /// <summary>
        /// Wear counts running time, not standing time. The hour is played out in pieces with
        /// somebody emptying the box, which is what an hour at a machine actually looks like.
        /// </summary>
        [Test]
        public void NachEinerLaufstundeWillSieWartung()
        {
            var content = Content();
            var factory = new Factory();
            var def = content.Machine("auto_saw");

            var machine = Put(factory, content, "auto_saw");
            Assert.AreEqual(0f, machine.Wear(def), 0.001f);

            // One hour of running is thirty six thousand ticks.
            // Five pieces of two seconds are a hundred ticks of work per round.
            for (int round = 0; round < 360; round++)
            {
                machine.Input.Add(new ItemKey("billet", "spruce"), 5);
                factory.Step(content, 100);
                machine.Output.Clear();
            }

            Assert.IsTrue(machine.WantsService(def),
                          "Sie laeuft ewig ohne Wartung, gelaufen " + machine.TicksRun + " Takte");

            // The tick that wore it out still counted as work. The next one does not.
            machine.Input.Add(new ItemKey("billet", "spruce"), 2);
            factory.Step(content, 100);

            Assert.AreEqual(MachineStop.Worn, machine.Stop);
            Assert.AreEqual(0, machine.Output.TotalItems, "Eine verschlissene Maschine produziert weiter");
            Assert.AreEqual(36000L, machine.TicksRun, "Sie hat weitergelaufen");

            machine.Service();
            Assert.AreEqual(0f, machine.Wear(def), 0.001f, "Die Wartung setzt nichts zurueck");

            factory.Step(content, 20);
            Assert.Greater(machine.Output.TotalItems, 0, "Nach der Wartung laeuft sie nicht wieder");
        }

        [Test]
        public void ZweiMaschinenStehenNichtImSelbenFleck()
        {
            var content = Content();
            var factory = new Factory();
            string note;

            Put(factory, content, "auto_saw", 0f, 0f);

            Assert.IsNull(factory.Place(content, "jig_saw", 0.5f, 0f, 0f, out note), "Sie stehen uebereinander");
            Assert.IsNotNull(note, "Keine Begruendung");

            // Just past the footprint, two by one, so x needs one and a half metres.
            Assert.IsNotNull(factory.Place(content, "jig_saw", 1.5f, 0f, 0f, out note), note);

            // Turned a quarter, the long side points the other way.
            Assert.IsNotNull(factory.Place(content, "auto_saw", 0f, 2f, 90f, out note), note);
            Assert.IsNull(factory.Place(content, "jig_saw", 0f, 2.4f, 0f, out note), "Die gedrehte Flaeche zaehlt nicht");
        }

        [Test]
        public void EineMaschineLaesstSichWiederWegnehmen()
        {
            var content = Content();
            var factory = new Factory();

            var machine = Put(factory, content, "auto_saw");
            Assert.AreEqual(1, factory.Count);

            Assert.IsNotNull(factory.Nearest(0.4f, 0f, 1f), "Sie wird nicht gefunden");
            Assert.IsNull(factory.Nearest(9f, 9f, 1f), "Sie wird aus neun Metern gefunden");

            Assert.IsTrue(factory.Remove(machine));
            Assert.AreEqual(0, factory.Count);
            Assert.IsFalse(factory.Remove(machine), "Zweimal weggenommen");
        }

        /// <summary>
        /// The workbench is not a machine, but a machine cannot stand in it either. The world
        /// says where its furniture is every time it is built.
        /// </summary>
        [Test]
        public void EinMoebelstueckBlockiertDenPlatz()
        {
            var content = Content();
            var factory = new Factory();
            string note;

            factory.Reserve(0f, 0f, 2f, 1f);

            Assert.IsNull(factory.Place(content, "jig_saw", 0f, 0f, 0f, out note), "Steht in der Werkbank");
            Assert.IsNotNull(factory.Place(content, "jig_saw", 2f, 0f, 0f, out note), note);

            factory.ClearReserved();
            Assert.IsNotNull(factory.Place(content, "jig_saw", 0f, 0f, 0f, out note), note);
        }

        [Test]
        public void DieLieferungSuchtSichEinenFreienFleck()
        {
            var content = Content();
            var factory = new Factory();

            Put(factory, content, "auto_saw", 0f, 0f);

            float x, z;
            Assert.IsTrue(factory.FreeSpotNear(content, "jig_saw", 0f, 0f, 0f, out x, out z),
                          "Kein Platz im ganzen Hof");

            Assert.IsTrue(factory.Free(content, "jig_saw", x, z, 0f, null), "Der Platz ist nicht frei");
            Assert.IsTrue(x != 0f || z != 0f, "Die Lieferung landet in der anderen Maschine");

            // The same wish gives the same spot, otherwise two computers disagree.
            float againX, againZ;
            factory.FreeSpotNear(content, "jig_saw", 0f, 0f, 0f, out againX, out againZ);
            Assert.AreEqual(x, againX, 0.001f);
            Assert.AreEqual(z, againZ, 0.001f);
        }

        [Test]
        public void EineMaschineKostetGeldUndKommtInDenHof()
        {
            var content = Content();
            var company = new CompanyState(content, new Money(19999));
            string note;

            Assert.IsNull(company.TryBuyMachine(content.Machine("auto_saw"), 0f, 0f, 0f, out note),
                          "Gekauft ohne Geld");
            Assert.AreEqual(19999L, company.Wallet.Balance.Cents, "Geld ist weg");
            Assert.IsNotNull(note);

            company.Wallet.Earn(new Money(20001));

            var first = company.TryBuyMachine(content.Machine("auto_saw"), 0f, 0f, 0f, out note);
            Assert.IsNotNull(first, note);
            Assert.AreEqual(20000L, company.Wallet.Balance.Cents, "Der Preis stimmt nicht");
            Assert.AreEqual(1, company.Factory.Count);

            // The same machine twice, because a machine is a thing and not an unlock.
            var second = company.TryBuyMachine(content.Machine("auto_saw"), 0f, 0f, 0f, out note);
            Assert.IsNotNull(second, note);
            Assert.AreEqual(2, company.Factory.Count);
            Assert.IsTrue(second.X != first.X || second.Z != first.Z, "Beide stehen im selben Fleck");
        }

        [Test]
        public void WegstellenGibtDieHaelfteZurueckUndNichtsGehtVerloren()
        {
            var content = Content();
            var company = new CompanyState(content, new Money(20000));
            string note;

            var machine = company.TryBuyMachine(content.Machine("auto_saw"), 0f, 0f, 0f, out note);
            Assert.IsNotNull(machine, note);

            machine.Input.Add(new ItemKey("billet", "spruce"), 1);

            Assert.IsFalse(company.Scrap(machine, out note), "Weggestellt mit Holz drin");
            Assert.AreEqual(1, company.Factory.Count, "Die Maschine ist trotzdem weg");
            Assert.IsNotNull(note);

            machine.Input.Clear();

            Assert.IsTrue(company.Scrap(machine, out note), note);
            Assert.AreEqual(0, company.Factory.Count);
            Assert.AreEqual(10000L, company.Wallet.Balance.Cents, "Die Haelfte kommt nicht zurueck");
        }

        [Test]
        public void DerStromkastenGehoertZurFirmaUndNichtZurMaschine()
        {
            var content = Content();
            content.Add(new UpgradeDef
            {
                Id = "power_box", Kind = "tool", Name = "Stromkasten",
                PriceCents = 100, Effect = "power_kw", Value = 2f
            });

            var company = new CompanyState(content, new Money(100));

            Assert.AreEqual(Factory.BaseSupply, company.PowerSupply, 0.001f);

            Assert.IsTrue(company.TryBuyUpgrade(content.Upgrade("power_box")));
            Assert.AreEqual(Factory.BaseSupply * 2f, company.PowerSupply, 0.001f,
                            "Der Kasten bringt nichts");
        }

        [Test]
        public void DerTaktHaengtNichtAnDerBildrate()
        {
            var content = Content();

            var once = new Factory();
            var piecewise = new Factory();

            var a = Put(once, content, "auto_saw");
            var b = Put(piecewise, content, "auto_saw");

            a.Input.Add(new ItemKey("billet", "spruce"), 20);
            b.Input.Add(new ItemKey("billet", "spruce"), 20);

            once.Step(content, 300);
            for (int i = 0; i < 300; i++) piecewise.Step(content, 1);

            Assert.AreEqual(a.Output.TotalItems, b.Output.TotalItems, "Ein Durchlauf gibt etwas anderes als dreihundert");
            Assert.AreEqual(a.Progress, b.Progress);
            Assert.AreEqual(a.TicksRun, b.TicksRun);
        }

        /// <summary>
        /// With the extraction the sawdust never takes a slot in the machine. Without it the
        /// machine fills up with it, and that is the reason to buy the thing.
        /// </summary>
        [Test]
        public void DieAbsaugungZiehtDieSpaeneAusDerMaschine()
        {
            var content = Content();
            var factory = new Factory();
            var box = new Inventory(4, content);

            var machine = Put(factory, content, "auto_saw");
            machine.Input.Add(new ItemKey("billet", "spruce"), 4);
            factory.Dust = box;

            factory.Step(content, 100);

            Assert.AreEqual(0, machine.Output.CountOf(new ItemKey("sawdust")),
                            "Spaene liegen noch in der Maschine");
            Assert.Greater(box.CountOf(new ItemKey("sawdust")), 0, "In der Kiste liegt nichts");
            Assert.AreEqual(4, box.CountOf(new ItemKey("sawdust")), "Nicht jeder Durchgang wurde abgesaugt");
        }

        [Test]
        public void OhneAbsaugungBleibenDieSpaeneLiegen()
        {
            var content = Content();
            var factory = new Factory();

            var machine = Put(factory, content, "auto_saw");
            machine.Input.Add(new ItemKey("billet", "spruce"), 4);

            factory.Step(content, 100);

            Assert.Greater(machine.Output.CountOf(new ItemKey("sawdust")), 0,
                           "Die Spaene verschwinden von allein");
        }

        /// <summary>
        /// A full box is a stop and not a hole in the floor. The machine waits with the batch
        /// instead of pressing the sawdust into nowhere.
        /// </summary>
        [Test]
        public void EineVolleKisteHaeltDieMaschineAn()
        {
            var content = Content();
            var factory = new Factory();
            var box = new Inventory(1, content);

            // One slot, twenty of them fit in it, and then it is full.
            box.Add(new ItemKey("sawdust"), 20);

            var machine = Put(factory, content, "auto_saw");
            machine.Input.Add(new ItemKey("billet", "spruce"), 1);
            factory.Dust = box;

            factory.Step(content, 60);

            Assert.AreEqual(20, box.CountOf(new ItemKey("sawdust")), "Es ging mehr in die volle Kiste");
            Assert.AreEqual(1, machine.Output.CountOf(new ItemKey("sawdust")),
                            "Die Spaene sind verloren gegangen");
            Assert.AreEqual(3, machine.Output.CountOf(new ItemKey("blank", "spruce")),
                            "Der Durchgang ist nicht fertig geworden");
        }
        /// <summary>
        /// A machine hands its goods out at the front and takes them in at the back, whichever
        /// way it has been turned. The marks are where a belt ties on, so they have to be a
        /// quarter turn apart from the body and not from the box it takes up on the floor.
        /// </summary>
        [Test]
        public void AuswurfVorneUndEinwurfHintenBeiJederDrehung()
        {
            var content = Content();
            var def = content.Machine("auto_saw");

            Assert.IsNotNull(def, "Die Maschine fehlt im Inhalt");

            float[] turns = { 0f, 90f, 180f, 270f };

            foreach (var yaw in turns)
            {
                var machine = new Machine { KindId = "auto_saw", X = 2f, Z = -1f, Yaw = yaw };

                float dx, dz;
                machine.Facing(out dx, out dz);

                float ox, oz, ix, iz;
                machine.Outlet(def, out ox, out oz);
                machine.Inlet(def, out ix, out iz);

                float away = def.FootprintZ / 2f + 0.25f;

                Assert.AreEqual(machine.X + dx * away, ox, 0.001f, "Der Auswurf liegt falsch");
                Assert.AreEqual(machine.Z + dz * away, oz, 0.001f, "Der Auswurf liegt falsch");
                Assert.AreEqual(machine.X - dx * away, ix, 0.001f, "Der Einwurf liegt falsch");
                Assert.AreEqual(machine.Z - dz * away, iz, 0.001f, "Der Einwurf liegt falsch");

                // Far enough apart that no line can tie onto both by mistake.
                float gap = (ox - ix) * (ox - ix) + (oz - iz) * (oz - iz);
                Assert.Greater(gap, Machine.AtThePort * Machine.AtThePort,
                               "Auswurf und Einwurf liegen zu nah beieinander");
            }
        }

    }
}
