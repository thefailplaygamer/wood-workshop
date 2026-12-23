using System.IO;
using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Saves;

namespace WoodWorkshop.Tests
{
    public class SaveTests
    {
        static ContentDatabase Content()
        {
            var db = new ContentDatabase();
            db.Add(new ItemDef { Id = "dowel", Name = "Duebel", StackSize = 200 });
            db.Add(new WoodDef { Id = "oak", Name = "Eiche", NamePrefix = "Eichen", ValueFactor = 3.4f });
            return db;
        }

        string _path;

        [SetUp]
        public void SetUp() => _path = Path.Combine(Path.GetTempPath(), "ww_test_" + Path.GetRandomFileName() + ".save");

        [TearDown]
        public void TearDown()
        {
            foreach (var suffix in new[] { "", ".bak1", ".bak2", ".bak3", ".tmp" })
                if (File.Exists(_path + suffix)) File.Delete(_path + suffix);
        }

        [Test]
        public void SurvivesWritingAndReading()
        {
            var content = Content();
            var company = new CompanyState(content, Money.FromEuro(1234.56));
            company.Store.Add(new ItemKey("dowel", "oak", Quality.Waxed), 300);
            company.DowelsSold = 42;
            company.Cheated = true;
            company.Clock.AdvanceSeconds(600.0);

            SaveSystem.Save(_path, SaveMapper.ToSave(company));
            var back = SaveMapper.FromSave(SaveSystem.Load(_path), content);

            Assert.AreEqual(123456, back.Wallet.Balance.Cents);
            Assert.AreEqual(300, back.Store.CountOf(new ItemKey("dowel", "oak", Quality.Waxed)));
            Assert.AreEqual(42, back.DowelsSold);
            Assert.AreEqual(6000, back.Clock.Tick);
            Assert.IsTrue(back.Cheated);
        }

        [Test]
        public void KeepsBackupsOfTheLastSaves()
        {
            var content = Content();
            var company = new CompanyState(content, Money.FromEuro(10));

            SaveSystem.Save(_path, SaveMapper.ToSave(company));
            SaveSystem.Save(_path, SaveMapper.ToSave(company));
            SaveSystem.Save(_path, SaveMapper.ToSave(company));

            Assert.IsTrue(File.Exists(_path));
            Assert.IsTrue(File.Exists(_path + ".bak1"));
            Assert.IsTrue(File.Exists(_path + ".bak2"));
        }

        /// <summary>
        /// A machine that loses power while the game is writing leaves a file nobody can read.
        /// Opening it has to fall back to the newest backup and say so.
        /// </summary>
        [Test]
        public void EinKaputterStandFaelltAufDieSicherung()
        {
            var content = Content();
            var company = new CompanyState(content, Money.FromEuro(123));
            company.CompanyName = "Vorher";

            // Twice, so there is a backup next to the file.
            SaveSystem.Save(_path, SaveMapper.ToSave(company));
            company.CompanyName = "Nachher";
            SaveSystem.Save(_path, SaveMapper.ToSave(company));

            Assert.IsTrue(File.Exists(_path + ".bak1"), "ohne Sicherung kein Test");

            // Half a file, which is what a power cut leaves behind.
            File.WriteAllBytes(_path, new byte[] { 0x1f, 0x8b, 0x08, 0x00, 0x00 });

            var notes = new System.Collections.Generic.List<string>();
            var data = SaveSystem.Open(_path, notes);

            Assert.IsNotNull(data, "die Sicherung wurde nicht genommen");
            Assert.AreEqual("Vorher", data.CompanyName);

            bool said = false;
            foreach (string note in notes) if (note.Contains("kaputt")) said = true;
            Assert.IsTrue(said, "der Spieler erfaehrt nichts davon");
        }

        /// <summary>Nothing there at all is not a broken save, it is a new workshop.</summary>
        [Test]
        public void KeinStandIstKeinFehler()
        {
            Assert.IsNull(SaveSystem.Open(_path + ".gibtesnicht"));
        }

        /// <summary>
        /// A save from before the guide existed must not start telling a workshop with a
        /// running line to go and buy an axe.
        /// </summary>
        [Test]
        public void EineLaufendeWerkstattWirdNichtMehrGefuehrt()
        {
            WriteRaw(_path,
                "{\"SchemaVersion\":17,\"CompanyName\":\"Laeuft\",\"MoneyCents\":4200," +
                "\"WorldSeed\":1,\"Landings\":[]," +
                "\"Machines\":[{\"Id\":\"m1\",\"Kind\":\"bandsaw\",\"X\":0.0,\"Z\":2.0,\"Yaw\":0.0}]," +
                "\"Belts\":[{\"Id\":\"b1\",\"Kind\":\"belt_short\",\"X\":-2.0,\"Z\":0.0,\"Yaw\":0.0}]}");

            var data = SaveSystem.Load(_path, new System.Collections.Generic.List<string>());

            Assert.AreEqual(SaveSystem.CurrentSchemaVersion, data.SchemaVersion);
            Assert.AreEqual((int)FirstDay.Step.Done, data.GuideStep, "die Fuehrung muss still sein");
            Assert.IsFalse(data.GuideOff);
        }

        /// <summary>
        /// A workshop from before the upgrade lines stands in its garage with nothing added to
        /// any machine. Not a single step comes for free out of a migration.
        /// </summary>
        [Test]
        public void EineAlteMaschineIstNichtAufgeruestet()
        {
            WriteRaw(_path,
                "{\"SchemaVersion\":19,\"CompanyName\":\"Garage\",\"MoneyCents\":500," +
                "\"WorldSeed\":1,\"Landings\":[],\"GuideStep\":7,\"GuideOff\":false," +
                "\"Machines\":[{\"Kind\":\"bandsaw\",\"X\":0.0,\"Z\":2.0,\"Yaw\":0.0}]," +
                "\"Belts\":[]}");

            var data = SaveSystem.Load(_path, new System.Collections.Generic.List<string>());

            Assert.AreEqual(SaveSystem.CurrentSchemaVersion, data.SchemaVersion);
            Assert.AreEqual(1, data.Machines.Count);
            Assert.AreEqual(0, data.Machines[0].Drive, "Der Antrieb kommt geschenkt aus der Migration");
            Assert.AreEqual(0, data.Machines[0].Guide, "Die Fuehrung kommt geschenkt aus der Migration");
            Assert.AreEqual(0, data.Machines[0].Store, "Das Lager kommt geschenkt aus der Migration");
            Assert.AreEqual(0, data.Canopies.Count, "Im Hof steht ein Vordach, das nie gebaut wurde");
        }

        /// <summary>
        /// Nobody had a tap before there were taps, so no old line starts helping itself to
        /// the store.
        /// </summary>
        [Test]
        public void EinAltesBandZapftNichtsAn()
        {
            WriteRaw(_path,
                "{\"SchemaVersion\":18,\"CompanyName\":\"Alt\",\"MoneyCents\":0," +
                "\"WorldSeed\":1,\"Landings\":[],\"GuideStep\":7,\"GuideOff\":false," +
                "\"Machines\":[]," +
                "\"Belts\":[{\"Id\":\"b1\",\"Kind\":\"belt_short\",\"X\":-2.0,\"Z\":0.0,\"Yaw\":0.0}]}");

            var data = SaveSystem.Load(_path, new System.Collections.Generic.List<string>());

            Assert.AreEqual(SaveSystem.CurrentSchemaVersion, data.SchemaVersion);
            Assert.AreEqual(1, data.Belts.Count);
            Assert.IsFalse(data.Belts[0].Tap, "Das alte Band zapft auf einmal die Kiste an");
        }

        /// <summary>
        /// A save from the same version that has nothing yet starts at the beginning, because
        /// somebody who bought nothing has also learned nothing.
        /// </summary>
        [Test]
        public void EineLeereWerkstattWirdGefuehrt()
        {
            WriteRaw(_path,
                "{\"SchemaVersion\":17,\"CompanyName\":\"Leer\",\"MoneyCents\":0," +
                "\"WorldSeed\":1,\"Landings\":[],\"Machines\":[],\"Belts\":[]}");

            var data = SaveSystem.Load(_path, new System.Collections.Generic.List<string>());

            Assert.AreEqual(0, data.GuideStep);
        }

        /// <summary>
        /// The frame became a store of its own. Logs an old save has in the box stay there.
        /// </summary>
        [Test]
        public void DerHolzstapelIstLeerUndDieKisteBleibtWieSieWar()
        {
            WriteRaw(_path,
                "{\"SchemaVersion\":25,\"CompanyName\":\"Stapel\",\"MoneyCents\":100," +
                "\"Store\":[{\"Item\":\"log\",\"Wood\":\"spruce\",\"Count\":1}," +
                "{\"Item\":\"log\",\"Wood\":\"spruce\",\"Count\":1}]}");

            var data = SaveSystem.Load(_path);
            Assert.AreEqual(2, data.Store.Count, "Aus der Kiste ist etwas verschwunden");
            Assert.AreEqual(0, data.Pile.Count, "Auf dem Stapel liegt etwas, das niemand hingelegt hat");
        }

        /// <summary>
        /// The hand lathe wrote a two for its plain dowel, the machines a nought. After loading
        /// there is only the nought, wherever the dowel lay, and the finer grades are untouched.
        /// </summary>
        [Test]
        public void DerAlteHandgedrehteDuebelWirdEinSchlichter()
        {
            const string Stack = "{\"Item\":\"dowel_8x40\",\"Wood\":\"spruce\",\"Quality\":2,\"Count\":4}";

            WriteRaw(_path,
                "{\"SchemaVersion\":26,\"CompanyName\":\"Zwei\",\"MoneyCents\":100," +
                "\"Store\":[" + Stack + "," +
                "{\"Item\":\"dowel_8x40\",\"Wood\":\"spruce\",\"Quality\":0,\"Count\":2}," +
                "{\"Item\":\"dowel_8x40\",\"Wood\":\"spruce\",\"Quality\":1,\"Count\":2}," +
                "{\"Item\":\"dowel_8x40\",\"Wood\":\"spruce\",\"Quality\":5,\"Count\":2}]," +
                "\"Stand\":[" + Stack + "],\"Ramp\":[" + Stack + "]," +
                "\"Crew\":[{\"Id\":\"a\",\"Backpack\":[" + Stack + "]}]," +
                "\"Machines\":[{\"Id\":2,\"Kind\":\"belt_sander\",\"Grade\":2,\"SetGrade\":2,\"Input\":[" + Stack + "]}]," +
                "\"Belts\":[{\"Id\":2,\"Load\":[{\"Item\":\"dowel_8x40\",\"Quality\":2}]}]," +
                "\"Hands\":[{\"Id\":\"h\",\"Grade\":2}],\"Orders\":[{\"Id\":\"o\",\"Grade\":2,\"Count\":2}]," +
                "\"Ground\":[{\"Item\":\"dowel_8x40\",\"Quality\":2}]," +
                "\"Trays\":[{\"Items\":[" + Stack + "]}]}");

            var data = SaveSystem.Load(_path);

            Assert.AreEqual(SaveSystem.CurrentSchemaVersion, data.SchemaVersion);
            Assert.AreEqual(0, data.Store[0].Quality, "Die Kiste");
            Assert.AreEqual(1, data.Store[2].Quality, "Der Ausschuss ist keiner mehr");
            Assert.AreEqual(5, data.Store[3].Quality, "Der Gewachste ist keiner mehr");
            Assert.AreEqual(0, data.Stand[0].Quality, "Der Stand");
            Assert.AreEqual(0, data.Ramp[0].Quality, "Die Rampe");
            Assert.AreEqual(0, data.Crew[0].Backpack[0].Quality, "Der Rucksack");
            Assert.AreEqual(0, data.Machines[0].Grade, "Der Durchgang");
            Assert.AreEqual(0, data.Machines[0].SetGrade, "Die Einstellung");
            Assert.AreEqual(0, data.Machines[0].Input[0].Quality, "Die Maschine");
            Assert.AreEqual(0, data.Belts[0].Load[0].Quality, "Das Band");
            Assert.AreEqual(0, data.Hands[0].Grade, "Der Lehrling");
            Assert.AreEqual(0, data.Orders[0].Grade, "Der Auftrag");
            Assert.AreEqual(0, data.Ground[0].Quality, "Der Boden");
            Assert.AreEqual(0, data.Trays[0].Items[0].Quality, "Die Ablage");

            // Only the grade changes. A count that happens to be two stays what it is.
            Assert.AreEqual(2, data.Store[1].Count);

            var content = ContentLoader.LoadDirectory(System.IO.Path.Combine(
                TestPaths.ProjectRoot, "Assets", "StreamingAssets", "content")).Database;
            var company = SaveMapper.FromSave(data, content);

            Assert.AreEqual(6, company.Store.CountOf(new ItemKey("dowel_8x40", "spruce")),
                            "Alte und neue Duebel stapeln sich nicht");
        }

        [Test]
        public void DerHolzstapelNimmtNurStaemmeUndUeberstehtDasSpeichern()
        {
            var result = ContentLoader.LoadDirectory(System.IO.Path.Combine(
                TestPaths.ProjectRoot, "Assets", "StreamingAssets", "content"));
            var company = new CompanyState(result.Database, Money.FromEuro(1));

            Assert.AreEqual(3, company.Pile.Add(new ItemKey("blank", "spruce"), 3));
            Assert.AreEqual(1, company.Pile.AddAt(0, new ItemKey("blank", "spruce"), 1));
            Assert.AreEqual(-1, company.Pile.RoomAt(new ItemKey("blank", "spruce")));
            Assert.AreEqual(0, company.Pile.Add(new ItemKey("log", "oak"), 3));
            Assert.AreEqual(0, company.Store.TotalItems, "Der Stapel greift in die Kiste");

            var again = SaveMapper.FromSave(SaveMapper.ToSave(company), result.Database);

            Assert.AreEqual(3, again.Pile.CountOf(new ItemKey("log", "oak")), "Der Stapel ist nach dem Laden leer");
        }

        /// <summary>
        /// A save written before the player had a pack has to keep working. Everything it owned
        /// stays in the store, the hands start empty.
        /// </summary>
        [Test]
        public void LiftsAVersionOneSaveToTheCurrentFormat()
        {
            WriteRaw(_path,
                "{\"SchemaVersion\":1,\"CompanyName\":\"Alte Firma\",\"MoneyCents\":4200," +
                "\"Store\":[{\"Item\":\"log\",\"Wood\":\"oak\",\"Quality\":0,\"Count\":3}]}");

            var notes = new System.Collections.Generic.List<string>();
            var data = SaveSystem.Load(_path, notes);

            Assert.AreEqual(SaveSystem.CurrentSchemaVersion, data.SchemaVersion);
            Assert.AreEqual("Alte Firma", data.CompanyName);
            Assert.AreEqual(4200, data.MoneyCents);
            Assert.AreEqual(1, data.Store.Count, "Das Lager ist verloren gegangen");
            Assert.AreEqual(0, data.Backpack.Count, "Der Rucksack soll leer anfangen");
            Assert.AreEqual(0, data.Stand.Count);
            Assert.Greater(notes.Count, 0, "Die Migration meldet sich nicht");

            var content = Content();
            content.Add(new ItemDef { Id = "log", Name = "Stamm", StackSize = 1, Weight = 10f });

            var company = SaveMapper.FromSave(data, content);
            Assert.AreEqual(3, company.Store.TotalItems);
            Assert.AreEqual(0f, company.Pack.Weight);
        }

        /// <summary>
        /// A section that was set to tap the store is still set to it after a load. Switching
        /// every tap off on the way through the file would empty nothing and surprise everybody.
        /// </summary>
        [Test]
        public void DerAnzapfUeberlebtDasSpeichern()
        {
            var content = Content();
            content.Add(new BeltDef
            {
                Id = "motor_belt", Name = "Motorband", Level = AutomationLevel.FullAuto,
                PriceCents = 500, Length = 1.5f, Slots = 6, SlotThousandths = 1000
            });

            var company = new CompanyState(content, new Money(0));

            string note;
            var belt = company.Conveyors.Place(content, company.Factory, "motor_belt", 0f, 0f, 0f,
                                               0.9f, out note);
            Assert.IsNotNull(belt, note);
            belt.Tap = true;

            var back = SaveMapper.FromSave(SaveMapper.ToSave(company), content);

            Assert.AreEqual(1, back.Conveyors.Count, "Der Abschnitt ist nicht mitgekommen");
            Assert.IsTrue(back.Conveyors.At(0).Tap, "Der Anzapf ist beim Laden ausgegangen");
        }

        /// <summary>
        /// Machines stand where they were put down, with what was in them and how far the
        /// running cycle got. A layout that loads differently than it was left is worse than no
        /// layout at all.
        /// </summary>
        [Test]
        public void MaschinenStehenNachDemLadenWiederDa()
        {
            var content = Content();
            content.Add(new ItemDef { Id = "billet", Name = "Abschnitt", StackSize = 8 });
            content.Add(new WoodDef { Id = "beech", Name = "Buche" });
            content.Add(new MachineDef
            {
                Id = "auto_saw",
                Name = "Vollautomat",
                Level = AutomationLevel.FullAuto,
                InputSlots = 2,
                OutputSlots = 3
            });

            var company = new CompanyState(content, new Money(0));

            string note;
            var machine = company.Factory.Place(content, "auto_saw", 1.5f, -2.25f, 90f, out note);
            Assert.IsNotNull(machine, note);

            machine.Input.Add(new ItemKey("billet", "beech"), 4);
            machine.RecipeId = "cut_blank";
            machine.WoodId = "beech";
            machine.Progress = 7;
            machine.Needed = 20;
            machine.TicksRun = 1234;

            var back = SaveMapper.FromSave(SaveMapper.ToSave(company), content);

            Assert.AreEqual(1, back.Factory.Count, "Die Maschine ist nicht mitgekommen");

            var loaded = back.Factory.At(0);
            Assert.AreEqual("auto_saw", loaded.KindId);
            Assert.AreEqual(1.5f, loaded.X, 0.001f);
            Assert.AreEqual(-2.25f, loaded.Z, 0.001f);
            Assert.AreEqual(90f, loaded.Yaw, 0.001f);
            Assert.AreEqual("cut_blank", loaded.RecipeId, "Der laufende Takt ist weg");
            Assert.AreEqual("beech", loaded.WoodId, "Das Holz im Werkstueck ist weg");
            Assert.AreEqual(7L, loaded.Progress);
            Assert.AreEqual(20L, loaded.Needed);
            Assert.AreEqual(1234L, loaded.TicksRun, "Der Verschleiss ist weg");
            Assert.AreEqual(4, loaded.Input.CountOf(new ItemKey("billet", "beech")), "Die Kiste ist leer");
            Assert.AreEqual(2, loaded.Input.SlotCount, "Die Faecher kommen nicht aus den Daten");
            Assert.AreEqual(3, loaded.Output.SlotCount);
        }

        /// <summary>
        /// A blunt axe stays blunt over a save. Coming back sharp would make the grindstone a
        /// thing nobody ever needs.
        /// </summary>
        [Test]
        public void EineStumpfeAxtBleibtStumpf()
        {
            var content = Content();
            content.Add(new ItemDef { Id = "axe", Name = "Axe", Tool = "fell_speed",
                                      ToolValue = 1.35f, BluntPerUse = 0.01f });

            var company = new CompanyState(content, new Money(0));
            company.SetEdge("axe", 0.42f);

            var back = SaveMapper.FromSave(SaveMapper.ToSave(company), content);

            Assert.AreEqual(0.42f, back.Edge("axe"), 0.001f, "Der Schliff ist weg");
            Assert.AreEqual(1f, back.Edge("chisel"), 0.001f,
                            "Ein Werkzeug ohne Eintrag ist nicht neu und scharf");
        }

        /// <summary>
        /// The roofs in the yard come back where they stood, and the grid they snapped onto is
        /// kept, or a machine that was dry before the save would stand in the rain after it.
        /// </summary>
        [Test]
        public void DieVordaecherStehenNachDemLadenNochDa()
        {
            var content = Content();
            content.Add(new WoodWorkshop.Core.Content.CanopyDef
            {
                Id = "canopy_small", Name = "Klein", SizeX = 3f, SizeZ = 3f, PriceCents = 2200
            });

            var company = new CompanyState(content, new Money(100000));

            string note;
            Assert.IsNotNull(company.Roof("canopy_small", 4.2f, -6.1f, 0f, out note), note);
            Assert.IsNotNull(company.Roof("canopy_small", 7.0f, -6.0f, 0f, out note), note);

            var back = SaveMapper.FromSave(SaveMapper.ToSave(company), content);

            Assert.AreEqual(2, back.Roofs.Count, "Die Daecher sind weg");
            Assert.AreEqual(4f, back.Roofs.At(0).X, 0.001f, "Das Dach ist verrutscht");
            Assert.AreEqual(-6f, back.Roofs.At(0).Z, 0.001f);
            Assert.IsTrue(back.Roofs.Covers(content, 4f, -6f), "Unter dem Dach regnet es wieder");
        }

        /// <summary>
        /// A section of transport lies where it lay, at the height it lay, with its parcels on
        /// their slots. Height above all: a chute that comes back flat would stop working.
        /// </summary>
        [Test]
        public void TransportLiegtNachDemLadenWiederDa()
        {
            var content = Content();
            content.Add(new ItemDef { Id = "billet", Name = "Abschnitt", StackSize = 8 });
            content.Add(new WoodDef { Id = "beech", Name = "Buche" });
            content.Add(new BeltDef
            {
                Id = "chute", Name = "Rutsche", Length = 1.5f, Slots = 6, SlotThousandths = 300,
                NeedsSlope = true, PriceCents = 900
            });

            var company = new CompanyState(content, new Money(0));

            string note;
            var belt = company.Conveyors.Place(content, company.Factory, "chute",
                                               1.5f, -2.5f, 90f, 1.3f, out note);
            Assert.IsNotNull(belt, note);

            company.Conveyors.PutOn(content, belt, new ItemKey("billet", "beech"), 3);
            belt.Carry = 150;

            var back = SaveMapper.FromSave(SaveMapper.ToSave(company), content);

            Assert.AreEqual(1, back.Conveyors.Count, "Der Abschnitt ist nicht mitgekommen");

            var loaded = back.Conveyors.At(0);
            Assert.AreEqual("chute", loaded.KindId);
            Assert.AreEqual(1.5f, loaded.X, 0.001f);
            Assert.AreEqual(-2.5f, loaded.Z, 0.001f);
            Assert.AreEqual(90f, loaded.Yaw, 0.001f);
            Assert.AreEqual(1.3f, loaded.Height, 0.001f, "Die Hoehe ist weg");
            Assert.AreEqual(150, loaded.Carry, "Der Rest des Takts ist weg");
            Assert.AreEqual(1, loaded.Load.Count, "Die Ware ist weg");
            Assert.AreEqual("billet", loaded.Load[0].Key.ItemId);
            Assert.AreEqual("beech", loaded.Load[0].Key.WoodId, "Das Holz ist weg");
            Assert.AreEqual(3, loaded.Load[0].Count);
            Assert.AreEqual(0, loaded.Load[0].Slot);
        }

        /// <summary>A save from before the machines loads with an empty hall and keeps the rest.</summary>
        [Test]
        public void EinStandOhneMaschinenBleibtLesbar()
        {
            WriteRaw(_path,
                "{\"SchemaVersion\":4,\"CompanyName\":\"Vorher\",\"MoneyCents\":4200," +
                "\"Crew\":[{\"PlayerKey\":\"host\",\"Name\":\"Meister\",\"TicksWorked\":5}]}");

            var notes = new System.Collections.Generic.List<string>();
            var data = SaveSystem.Load(_path, notes);

            Assert.AreEqual(SaveSystem.CurrentSchemaVersion, data.SchemaVersion);
            Assert.IsNotNull(data.Machines, "Die Maschinenliste fehlt ganz");
            Assert.AreEqual(0, data.Machines.Count, "Aus dem Nichts sind Maschinen aufgetaucht");
            Assert.IsNotNull(data.Belts, "Die Bandliste fehlt ganz");
            Assert.AreEqual(0, data.Belts.Count, "Aus dem Nichts sind Baender aufgetaucht");

            var company = SaveMapper.FromSave(data, Content());
            Assert.AreEqual(0, company.Factory.Count);
            Assert.AreEqual(0, company.Conveyors.Count);
            Assert.AreEqual(4200L, company.Wallet.Balance.Cents, "Der Rest ist bei der Migration verloren gegangen");
        }

        /// <summary>
        /// A version three save had one pack and no crew. It belonged to whoever played, so it
        /// has to end up with the host and not in nobody's hands.
        /// </summary>
        [Test]
        public void TheOldSinglePackBecomesTheHostsPack()
        {
            WriteRaw(_path,
                "{\"SchemaVersion\":3,\"CompanyName\":\"Allein\",\"MoneyCents\":900," +
                "\"Backpack\":[{\"Item\":\"log\",\"Wood\":\"spruce\",\"Quality\":0,\"Count\":1}]," +
                "\"SelectedSlot\":2}");

            var notes = new System.Collections.Generic.List<string>();
            var data = SaveSystem.Load(_path, notes);

            Assert.AreEqual(SaveSystem.CurrentSchemaVersion, data.SchemaVersion);
            Assert.AreEqual(1, data.Crew.Count, "Niemand ist in die Mannschaft gerutscht");
            Assert.AreEqual("host", data.Crew[0].PlayerKey);
            Assert.AreEqual(1, data.Crew[0].Backpack.Count, "Der Rucksack ist beim Umzug verloren gegangen");

            var content = Content();
            content.Add(new ItemDef { Id = "log", Name = "Stamm", StackSize = 1, Weight = 10f });
            content.Add(new WoodDef { Id = "spruce", Name = "Fichte" });

            var company = SaveMapper.FromSave(data, content);
            Assert.AreEqual(1, company.Pack.Items.TotalItems, "Der Meister steht mit leeren Haenden da");
            Assert.AreEqual(2, company.Pack.Selected);
        }

        /// <summary>Everybody keeps what they carried, also the ones who are not online.</summary>
        [Test]
        public void EverybodyKeepsTheirOwnPack()
        {
            var content = Content();
            content.Add(new ItemDef { Id = "log", Name = "Stamm", StackSize = 1, Weight = 10f });
            content.Add(new ItemDef { Id = "dowel_8x40", Name = "Duebel", StackSize = 200, Weight = 0.02f });
            content.Add(new WoodDef { Id = "spruce", Name = "Fichte" });

            var company = new CompanyState(content, Money.FromEuro(5.0));
            company.Crew.Me.Pack.Items.Add(new ItemKey("log", "spruce"), 1);

            var mate = company.Crew.Add("76561198000000000", "Jonas");
            mate.Pack.Items.Add(new ItemKey("dowel_8x40", "spruce", Quality.Sanded), 25);
            mate.TicksWorked = 4200;

            SaveSystem.Save(_path, SaveMapper.ToSave(company));
            var back = SaveMapper.FromSave(SaveSystem.Load(_path, new System.Collections.Generic.List<string>()), content);

            Assert.AreEqual(2, back.Crew.Count, "Die Mannschaft ist geschrumpft");
            Assert.AreEqual(1, back.Pack.Items.TotalItems);

            var jonas = back.Crew.Find("76561198000000000");
            Assert.IsNotNull(jonas, "Jonas ist nicht mehr da");
            Assert.AreEqual("Jonas", jonas.Name);
            Assert.AreEqual(25, jonas.Pack.Items.TotalItems, "Jonas Duebel sind weg");
            Assert.AreEqual(4200, jonas.TicksWorked);
        }

        [Test]
        public void RefusesASaveFromANewerVersion()
        {
            // Written by hand, because Save always stamps the current version.
            WriteRaw(_path, "{\"SchemaVersion\":99,\"CompanyName\":\"Aus der Zukunft\"}");

            Assert.Throws<NewerSaveException>(() => SaveSystem.Load(_path));
        }

        [Test]
        public void MissingSaveIsNotAnError()
        {
            Assert.IsNull(SaveSystem.Load(_path));
        }

        static void WriteRaw(string path, string json)
        {
            using (var file = File.Create(path))
            using (var zip = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionLevel.Optimal))
            {
                var bytes = System.Text.Encoding.UTF8.GetBytes(json);
                zip.Write(bytes, 0, bytes.Length);
            }
        }
    }
}
