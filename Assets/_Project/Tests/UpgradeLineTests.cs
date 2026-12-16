using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Production;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// The three lines a single machine is upgraded along. What matters here is that the steps
    /// stay on the machine they were bought for, that the numbers come out of content, and that
    /// nine steps cost more than two more machines would.
    /// </summary>
    [TestFixture]
    public class UpgradeLineTests
    {
        static ContentDatabase Content()
        {
            var db = new ContentDatabase();

            db.Add(new WoodDef { Id = "spruce", Name = "Fichte", Hardness = 1f });
            db.Add(new ItemDef { Id = "billet", Name = "Abschnitt", StackSize = 8, HasWood = true });
            db.Add(new ItemDef { Id = "blank", Name = "Rohling", StackSize = 16, HasWood = true });

            db.Add(new RecipeDef
            {
                Id = "cut_blank",
                Station = "saw",
                Seconds = 10f,
                MinLevel = AutomationLevel.Tool,
                Input = { new ItemAmount { Item = "billet", Count = 1 } },
                Output = { new ItemAmount { Item = "blank", Count = 3 } }
            });

            db.Add(new MachineDef
            {
                Id = "saw",
                Name = "Saege",
                Level = AutomationLevel.FullAuto,
                PriceCents = 10000,
                FootprintX = 1f,
                FootprintZ = 1f,
                InputSlots = 2,
                OutputSlots = 2,
                SetupSeconds = 10f,
                Recipes = { "cut_blank" }
            });

            db.Add(new MachineDef
            {
                Id = "sawhorse",
                Name = "Saegebock",
                Level = AutomationLevel.Hand,
                PriceCents = 0,
                FootprintX = 1f,
                FootprintZ = 1f,
                Recipes = { "cut_blank" }
            });

            db.Add(new MachineLineDef { Id = "drive", Name = "Drive", Steps = 3, PerStep = 0.15f, PriceShare = 0.22f, PriceRise = 1.7f });
            db.Add(new MachineLineDef { Id = "guide", Name = "Guide", Steps = 3, PerStep = 0.20f, PriceShare = 0.18f, PriceRise = 1.7f });
            db.Add(new MachineLineDef { Id = "store", Name = "Storage", Steps = 3, PerStep = 2f, PriceShare = 0.14f, PriceRise = 1.6f });

            return db;
        }

        static Machine Saw(ContentDatabase content)
        {
            string note;
            var factory = new Factory();
            var machine = factory.Place(content, "saw", 0f, 0f, 0f, out note);
            Assert.IsNotNull(machine, "Die Saege steht nicht: " + note);
            return machine;
        }

        [Test]
        public void HandarbeitWirdNichtAufgeruestet()
        {
            var content = Content();

            Assert.IsFalse(Upgrades.Takes(content.Machine("sawhorse")), "Der Saegebock laesst sich aufruesten");
            Assert.IsTrue(Upgrades.Takes(content.Machine("saw")), "Die Saege laesst sich nicht aufruesten");

            string note;
            var factory = new Factory();
            var horse = factory.Place(content, "sawhorse", 0f, 0f, 0f, out note);
            Assert.AreEqual(0, Upgrades.Price(content, content.Machine("sawhorse"), horse, Upgrades.Drive),
                            "Der Saegebock hat einen Preis fuer den Antrieb");
        }

        [Test]
        public void DerAntriebVerkuerztDenTakt()
        {
            var content = Content();
            var machine = Saw(content);
            var recipe = content.Recipe("cut_blank");

            long plain = Factory.Length(content, recipe, "spruce", machine);
            Assert.AreEqual(100L, plain, "Zehn Sekunden sind nicht hundert Takte");

            machine.Drive = 3;
            long quick = Factory.Length(content, recipe, "spruce", machine);

            // Drei Stufen zu fuenfzehn Prozent sind der Faktor 1,45.
            Assert.AreEqual(69L, quick, "Der Antrieb bringt nicht, was er verspricht");
            Assert.Less(quick, plain);
        }

        [Test]
        public void DieFuehrungVerkuerztDasUmruesten()
        {
            var content = Content();
            var machine = Saw(content);

            Assert.AreEqual(1f, Upgrades.Guided(content, machine), 0.0001f);

            machine.Guide = 3;
            Assert.AreEqual(0.4f, Upgrades.Guided(content, machine), 0.0001f,
                            "Drei Stufen Fuehrung lassen nicht vierzig Prozent uebrig");
        }

        [Test]
        public void DasLagerGibtFaecherDazu()
        {
            var content = Content();
            var machine = Saw(content);
            var def = content.Machine("saw");

            Assert.AreEqual(2, Upgrades.Slots(content, def, machine, false));
            Assert.AreEqual(2, Upgrades.Slots(content, def, machine, true));

            machine.Store = 3;
            Assert.AreEqual(8, Upgrades.Slots(content, def, machine, false), "Drei Stufen Lager geben nicht sechs Faecher dazu");

            Upgrades.Fit(content, def, machine);
            Assert.AreEqual(8, machine.Input.SlotCount, "Die Kiste ist nicht mitgewachsen");
            Assert.AreEqual(8, machine.Output.SlotCount, "Der Auswurf ist nicht mitgewachsen");
        }

        [Test]
        public void JedeStufeKostetMehrAlsDieVorige()
        {
            var content = Content();
            var machine = Saw(content);
            var def = content.Machine("saw");

            long first = Upgrades.Price(content, def, machine, Upgrades.Drive);
            machine.Drive = 1;
            long second = Upgrades.Price(content, def, machine, Upgrades.Drive);
            machine.Drive = 2;
            long third = Upgrades.Price(content, def, machine, Upgrades.Drive);
            machine.Drive = 3;
            long none = Upgrades.Price(content, def, machine, Upgrades.Drive);

            Assert.AreEqual(2200L, first);
            Assert.Greater(second, first);
            Assert.Greater(third, second);
            Assert.AreEqual(0L, none, "Nach der letzten Stufe gibt es noch etwas zu kaufen");
        }

        [Test]
        public void NeunStufenKostenMehrAlsZweiMaschinen()
        {
            var content = Content();
            var machine = Saw(content);
            var def = content.Machine("saw");

            long sum = 0;
            foreach (var line in Upgrades.Lines)
            {
                for (int step = 0; step < Upgrades.Top(content, line); step++)
                {
                    long price = Upgrades.Price(content, def, machine, line);
                    Assert.Greater(price, 0L, "Keine Stufe mehr in " + line);
                    sum += price;

                    if (line == Upgrades.Drive) machine.Drive++;
                    else if (line == Upgrades.Guide) machine.Guide++;
                    else machine.Store++;
                }
            }

            Assert.Greater(sum, def.PriceCents * 2,
                           "Alles aufruesten ist billiger als zwei Maschinen dazuzustellen");
        }

        [Test]
        public void GekauftWirdNurMitGeld()
        {
            var content = Content();
            var machine = Saw(content);
            var company = new CompanyState(content, new Money(1000));

            string note;
            Assert.IsFalse(company.Raise(machine, Upgrades.Drive, out note), "Gekauft ohne Geld");
            Assert.AreEqual("line.poor", note);
            Assert.AreEqual(0, machine.Drive);

            company.Wallet.Earn(new Money(10000));
            Assert.IsTrue(company.Raise(machine, Upgrades.Drive, out note), "Mit Geld geht es trotzdem nicht: " + note);
            Assert.AreEqual(1, machine.Drive);
            Assert.AreEqual(8800L, company.Wallet.Balance.Cents, "Der Preis stimmt nicht");
        }

        [Test]
        public void DieStufenHaengenAnDerEinenMaschine()
        {
            var content = Content();
            string note;
            var factory = new Factory();

            var one = factory.Place(content, "saw", 0f, 0f, 0f, out note);
            var two = factory.Place(content, "saw", 4f, 0f, 0f, out note);
            Assert.IsNotNull(two, "Die zweite Saege steht nicht: " + note);

            one.Drive = 3;

            Assert.AreEqual(3, Upgrades.StepOf(one, Upgrades.Drive));
            Assert.AreEqual(0, Upgrades.StepOf(two, Upgrades.Drive), "Die zweite Saege hat mit aufgeruestet");
        }
    }
}
