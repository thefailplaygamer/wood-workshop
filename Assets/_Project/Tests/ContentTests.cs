using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;

namespace WoodWorkshop.Tests
{
    public class ContentTests
    {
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
    }
}
