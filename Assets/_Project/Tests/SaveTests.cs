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

        [Test]
        public void RefusesASaveFromANewerVersion()
        {
            // Written by hand, because Save always stamps the current version.
            WriteRaw(_path, "{\"SchemaVersion\":99,\"CompanyName\":\"Aus der Zukunft\"}");

            Assert.Throws<InvalidDataException>(() => SaveSystem.Load(_path));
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
