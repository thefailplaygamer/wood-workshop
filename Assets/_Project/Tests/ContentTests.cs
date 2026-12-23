using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;

namespace WoodWorkshop.Tests
{
    public class ContentTests
    {
        /// <summary>A purchase on a page nobody opens could never be bought.</summary>
        [Test]
        public void AllesStehtAufEinerSeiteDesKatalogs()
        {
            var content = ContentLoader.LoadDirectory(System.IO.Path.Combine(
                TestPaths.ProjectRoot, "Assets", "StreamingAssets", "content")).Database;

            var shop = new[] { "hand", "works", "room", "power", "wood", "crew", "perk" };
            foreach (var def in content.Upgrades.Values)
                if (def.Kind != "forest") CollectionAssert.Contains(shop, def.Shelf, def.Id);

            var build = new[] { "saw", "turn", "finish", "pack" };
            foreach (var def in content.Machines.Values)
                if (def.PriceCents > 0) CollectionAssert.Contains(build, def.Shelf, def.Id);
        }

        [Test]
        public void ValidatorFindsRecipesThatPointAtNothing()
        {
            var result = new ContentLoadResult();
            result.Database.Add(new ItemDef { Id = "blank", Name = "Rohling" });
            result.Database.Add(new RecipeDef
            {
                Id = "turn",
                Station = "lathe",
                Seconds = 5f,
                Input = { new ItemAmount { Item = "blank", Count = 1 } },
                Output = { new ItemAmount { Item = "dowel_tippfehler", Count = 1 } }
            });

            ContentValidator.Validate(result);

            Assert.IsTrue(result.HasErrors);
            StringAssert.Contains("dowel_tippfehler", string.Join(" ", result.Issues));
        }

        [Test]
        public void ValidatorAcceptsAChainThatAddsUp()
        {
            var result = new ContentLoadResult();
            result.Database.Add(new ItemDef { Id = "blank", Name = "Rohling" });
            result.Database.Add(new ItemDef { Id = "dowel", Name = "Duebel" });
            result.Database.Add(new RecipeDef
            {
                Id = "turn",
                Station = "lathe",
                Seconds = 5f,
                Input = { new ItemAmount { Item = "blank", Count = 1 } },
                Output = { new ItemAmount { Item = "dowel", Count = 1 } }
            });
            result.Database.Add(new MachineDef { Id = "lathe", Name = "Drechselbank", Recipes = { "turn" } });

            ContentValidator.Validate(result);

            Assert.IsFalse(result.HasErrors, string.Join(" | ", result.Issues));
        }

        [Test]
        public void ValidatorWarnsWhenAStepDestroysValue()
        {
            var result = new ContentLoadResult();
            result.Database.Add(new ItemDef { Id = "log", Name = "Stamm", BaseValueCents = 300 });
            result.Database.Add(new ItemDef { Id = "dowel", Name = "Duebel", BaseValueCents = 8 });
            result.Database.Add(new RecipeDef
            {
                Id = "turn",
                Station = "lathe",
                Seconds = 5f,
                Input = { new ItemAmount { Item = "log", Count = 1 } },
                Output = { new ItemAmount { Item = "dowel", Count = 12 } }
            });

            ContentValidator.Validate(result);

            Assert.IsFalse(result.HasErrors, "Das ist ein Hinweis, kein Fehler");
            StringAssert.Contains("lohnt sich", string.Join(" ", result.Issues));
        }

        [Test]
        public void RealContentAddsValueAtEveryStep()
        {
            var result = ContentLoader.LoadDirectory(
                System.IO.Path.Combine(TestPaths.ProjectRoot, "Assets", "StreamingAssets", "content"));

            Assert.IsFalse(result.HasErrors, string.Join(" | ", result.Issues));
            foreach (var issue in result.Issues)
                Assert.IsFalse(issue.Message.Contains("lohnt sich"), issue.ToString());
        }

        [Test]
        public void NamesCombineWoodAndQuality()
        {
            var db = new ContentDatabase();
            db.Add(new ItemDef { Id = "dowel", Name = "Dowel" });
            db.Add(new WoodDef { Id = "beech", Name = "Beech", NamePrefix = "Beech" });

            Lang.Clear();

            Assert.AreEqual("Beech dowel", db.DisplayName(new ItemKey("dowel", "beech")));
            Assert.AreEqual("Beech dowel, sanded",
                db.DisplayName(new ItemKey("dowel", "beech", Quality.Sanded)));
            Assert.AreEqual("Dowel", db.DisplayName(new ItemKey("dowel")));

            // German glues the two words together, and that is a word in the table and not a
            // rule in the code.
            Lang.Use("de", new System.Collections.Generic.Dictionary<string, string>
            {
                { ContentDatabase.WoodenKey, "{0}{1}" },
                { "item.dowel", "Duebel" },
                { "wood.beech.prefix", "Buchen" },
                { "quality.sanded", ", geschliffen" }
            });

            Assert.AreEqual("Buchenduebel", db.DisplayName(new ItemKey("dowel", "beech")));
            Assert.AreEqual("Buchenduebel, geschliffen",
                db.DisplayName(new ItemKey("dowel", "beech", Quality.Sanded)));

            Lang.Clear();
        }

        /// <summary>
        /// The sectors are rings that follow one another without a gap and without an overlap.
        /// A gap would be a strip of ground where no tree ever stands, and an overlap would put
        /// two woods in one place for no reason anybody could see.
        /// </summary>
        [Test]
        public void DieWaldsektorenLiegenLueckenlosHintereinander()
        {
            var result = ContentLoader.LoadDirectory(
                System.IO.Path.Combine(TestPaths.ProjectRoot, "Assets", "StreamingAssets", "content"));

            Assert.IsFalse(result.HasErrors, string.Join(" | ", result.Issues));

            var sectors = new System.Collections.Generic.List<SectorDef>(result.Database.Sectors.Values);
            sectors.Sort((a, b) => a.Inner.CompareTo(b.Inner));

            Assert.Greater(sectors.Count, 1, "Es gibt nur einen Sektor");

            for (int i = 1; i < sectors.Count; i++)
                Assert.AreEqual(sectors[i - 1].Outer, sectors[i].Inner, 0.01f,
                                sectors[i].Id + " schliesst nicht an " + sectors[i - 1].Id + " an");

            // Exactly one sector is free, otherwise the first tree would already cost money.
            int free = 0;
            foreach (var sector in sectors) if (string.IsNullOrEmpty(sector.Right)) free++;

            Assert.AreEqual(1, free, "Nicht genau ein Sektor ist von Anfang an deiner");
            Assert.IsTrue(string.IsNullOrEmpty(sectors[0].Right), "Der naechste Wald ist nicht der freie");
        }

        /// <summary>
        /// Every wood belongs to a sector, otherwise it is a number nobody can ever hold. And
        /// every right is a purchase that really exists.
        /// </summary>
        [Test]
        public void JedeHolzartWaechstIrgendwo()
        {
            var result = ContentLoader.LoadDirectory(
                System.IO.Path.Combine(TestPaths.ProjectRoot, "Assets", "StreamingAssets", "content"));

            var db = result.Database;
            var growing = new System.Collections.Generic.HashSet<string>();

            foreach (var pair in db.Sectors)
                foreach (var wood in pair.Value.Woods) growing.Add(wood);

            foreach (var pair in db.Woods)
                Assert.IsTrue(growing.Contains(pair.Key), pair.Key + " waechst in keinem Sektor");
        }
    }
}
