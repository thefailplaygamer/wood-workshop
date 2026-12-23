using NUnit.Framework;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Production;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// A machine standing in the yard. Slower, worn twice as fast, and barred from fine work
    /// until somebody puts a roof over it. The core never sees the yard itself, it only asks
    /// the question that the world answers.
    /// </summary>
    [TestFixture]
    public class OutsideTests
    {
        [SetUp]
        public void Clear()
        {
            Factory.Sheltered = null;
        }

        [TearDown]
        public void Forget()
        {
            // Static, so a test that leaves it set would put the next one out in the rain.
            Factory.Sheltered = null;
        }

        static ContentDatabase Content()
        {
            var db = new ContentDatabase();

            db.Add(new WoodDef { Id = "spruce", Name = "Fichte", Hardness = 1f });
            db.Add(new ItemDef { Id = "blank", Name = "Rohling", StackSize = 16, HasWood = true });
            db.Add(new ItemDef { Id = "dowel", Name = "Duebel", StackSize = 20, HasWood = true });

            db.Add(new RecipeDef
            {
                Id = "sand_dowel",
                Station = "sander",
                Seconds = 6f,
                MinLevel = AutomationLevel.Tool,
                Input = { new ItemAmount { Item = "blank", Count = 1 } },
                Output = { new ItemAmount { Item = "dowel", Count = 1, Grade = "Sanded" } }
            });

            db.Add(new RecipeDef
            {
                Id = "wax_dowel",
                Station = "bath",
                Seconds = 6f,
                MinLevel = AutomationLevel.Tool,
                Input = { new ItemAmount { Item = "dowel", Count = 1, Grade = "Sanded" } },
                Output = { new ItemAmount { Item = "dowel", Count = 1, Grade = "Waxed" } }
            });

            db.Add(new MachineDef
            {
                Id = "sander",
                Name = "Schleifer",
                Level = AutomationLevel.FullAuto,
                PriceCents = 5000,
                FootprintX = 1f,
                FootprintZ = 1f,
                InputSlots = 4,
                OutputSlots = 4,
                ServiceHours = 1f,
                Recipes = { "sand_dowel" }
            });

            db.Add(new MachineDef
            {
                Id = "bath",
                Name = "Wachsbad",
                Level = AutomationLevel.FullAuto,
                PriceCents = 9000,
                FootprintX = 1f,
                FootprintZ = 1f,
                InputSlots = 4,
                OutputSlots = 4,
                Recipes = { "wax_dowel" }
            });

            db.Add(new OutsideDef { Id = "open", Pace = 0.75f, Wear = 2f, TopGrade = Quality.Sanded });

            return db;
        }

        static Machine Put(Factory factory, ContentDatabase content, string kind, float x)
        {
            string note;
            var machine = factory.Place(content, kind, x, 0f, 0f, out note);
            Assert.IsNotNull(machine, kind + " steht nicht: " + note);
            return machine;
        }

        [Test]
        public void ImFreienDauertEinTaktLaenger()
        {
            var content = Content();
            var factory = new Factory();
            var machine = Put(factory, content, "sander", 0f);
            var recipe = content.Recipe("sand_dowel");

            Assert.AreEqual(60L, Factory.Length(content, recipe, "spruce", machine));

            machine.Rough = true;
            Assert.AreEqual(80L, Factory.Length(content, recipe, "spruce", machine),
                            "Ein Viertel langsamer sind nicht achtzig Takte");
        }

        [Test]
        public void ImFreienVerschleisstEsDoppelt()
        {
            var content = Content();
            var factory = new Factory();
            var machine = Put(factory, content, "sander", 0f);

            Assert.AreEqual(1L, machine.Toll(content));

            machine.Rough = true;
            Assert.AreEqual(2L, machine.Toll(content), "Draussen zaehlt ein Takt nicht doppelt");
        }

        [Test]
        public void OhneWeltIstAllesUnterDach()
        {
            var content = Content();
            var factory = new Factory();
            var machine = Put(factory, content, "sander", 0f);

            machine.Input.Add(new WoodWorkshop.Core.ItemKey("blank", "spruce"), 4);
            factory.Step(content, 1);

            Assert.IsFalse(machine.Rough, "Ohne gesetzte Frage steht die Maschine auf einmal draussen");
        }

        [Test]
        public void DieWeltSagtWoDasDachAufhoert()
        {
            var content = Content();
            var factory = new Factory();

            // Everything west of nought is under a roof, everything east of it is not.
            Factory.Sheltered = (x, z) => x < 0f;

            var inside = Put(factory, content, "sander", -4f);
            var outside = Put(factory, content, "sander", 4f);

            inside.Input.Add(new WoodWorkshop.Core.ItemKey("blank", "spruce"), 4);
            outside.Input.Add(new WoodWorkshop.Core.ItemKey("blank", "spruce"), 4);

            factory.Step(content, 1);

            Assert.IsFalse(inside.Rough, "Die Maschine in der Halle steht im Regen");
            Assert.IsTrue(outside.Rough, "Die Maschine im Hof steht trocken");
        }

        [Test]
        public void FeineArbeitWartetAufEinDach()
        {
            var content = Content();
            var factory = new Factory();

            Factory.Sheltered = (x, z) => false;

            var bath = Put(factory, content, "bath", 0f);
            bath.Input.Add(new WoodWorkshop.Core.ItemKey("dowel", "spruce", Quality.Sanded), 4);

            factory.Step(content, 1);

            Assert.AreEqual(MachineStop.Weather, bath.Stop, "Das Wachsbad laeuft im Freien");
            Assert.AreEqual(4, bath.Input.CountOf(new WoodWorkshop.Core.ItemKey("dowel", "spruce", Quality.Sanded)),
                            "Die Teile sind im Regen verbraucht worden");

            // A roof over the same machine, and the same cycle starts.
            Factory.Sheltered = (x, z) => true;
            factory.Moved();
            factory.Step(content, 1);

            Assert.AreEqual(MachineStop.Runs, bath.Stop, "Unter dem Dach laeuft es immer noch nicht");
        }

        [Test]
        public void GrobeArbeitGehtAuchDraussen()
        {
            var content = Content();
            var factory = new Factory();

            Factory.Sheltered = (x, z) => false;

            var sander = Put(factory, content, "sander", 0f);
            sander.Input.Add(new WoodWorkshop.Core.ItemKey("blank", "spruce"), 4);

            factory.Step(content, 1);

            Assert.AreEqual(MachineStop.Runs, sander.Stop, "Der Schleifer macht nichts Feines und steht trotzdem");
            Assert.IsTrue(sander.Rough);
        }
    }
}
