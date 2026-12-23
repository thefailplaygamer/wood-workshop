using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// A tool only works while somebody carries it, and a lost tool can be bought again. Both
    /// decide money and speed, so both are checked against the real content files.
    /// </summary>
    public sealed class ToolTests
    {
        ContentDatabase _content;

        [SetUp]
        public void SetUp()
        {
            var result = ContentLoader.LoadDirectory(
                System.IO.Path.Combine(TestPaths.ProjectRoot, "Assets", "StreamingAssets", "content"));
            Assert.IsFalse(result.HasErrors, string.Join(" | ", result.Issues));
            _content = result.Database;
        }

        CompanyState Company() => new CompanyState(_content, Money.FromEuro(500));

        [Test]
        public void TheAxeOnlyCountsInYourHand()
        {
            var company = Company();
            var axe = new ItemKey("axe", null);

            Assert.AreEqual(1f, company.ToolBonus("fell_speed", _content), "Ohne Axt gibt es schon einen Bonus");

            company.PickUp(new ItemKey("billet", "spruce"), 1);
            company.Pack.Selected = 0;
            company.PickUp(axe, 1);

            // Slot one holds the billet, so the axe is with us but not in hand.
            Assert.AreEqual(1f, company.ToolBonus("fell_speed", _content), "Die Axt wirkt aus dem Rucksack");

            company.Pack.Selected = 1;
            Assert.Greater(company.ToolBonus("fell_speed", _content), 1f, "Die Axt in der Hand wirkt nicht");
        }

        [Test]
        public void TheChiselCountsFromTheBag()
        {
            var company = Company();
            company.PickUp(new ItemKey("chisel", null), 1);
            company.PickUp(new ItemKey("blank", "spruce"), 1);
            company.Pack.Selected = 1;

            Assert.Greater(company.ToolBonus("lathe_speed", _content), 1f,
                           "Mit dem Rohling in der Hand faellt das Beitel aus");
        }

        [Test]
        public void ToolsInTheStoreDoNothing()
        {
            var company = Company();
            company.Store.Add(new ItemKey("axe", null), 1);
            company.Pack.Selected = 0;

            Assert.AreEqual(1f, company.ToolBonus("fell_speed", _content), "Werkzeug im Lager arbeitet mit");
            Assert.IsTrue(company.Owns("axe"), "Das Lager zaehlt nicht als Besitz");
        }

        [Test]
        public void BuyingTheAxeHandsOverTheItem()
        {
            var company = Company();
            var axe = _content.Upgrade("sharp_axe");
            Assert.IsNotNull(axe);
            Assert.IsTrue(axe.IsItem, "Die Axt ist kein Gegenstand");

            long before = company.Wallet.Balance.Cents;
            Assert.IsTrue(company.TryBuyUpgrade(axe));

            Assert.AreEqual(before - axe.PriceCents, company.Wallet.Balance.Cents);
            Assert.IsTrue(company.Owns("axe"), "Die Axt ist nicht da");
            Assert.IsFalse(company.TryBuyUpgrade(axe), "Die Axt laesst sich zweimal kaufen");
        }

        [Test]
        public void ALostAxeCanBeBoughtAgain()
        {
            var company = Company();
            var axe = _content.Upgrade("sharp_axe");

            Assert.IsTrue(company.TryBuyUpgrade(axe));
            company.Pack.Items.Clear();

            Assert.IsFalse(company.Owns("axe"));
            Assert.IsTrue(company.TryBuyUpgrade(axe), "Eine verlorene Axt bleibt verloren");
        }

        /// <summary>
        /// Crew training is not a thing, so it cannot be lost and it counts for everyone. That
        /// is the whole difference to a tool.
        /// </summary>
        [Test]
        public void CrewTrainingStaysForever()
        {
            var company = Company();
            var feet = _content.Upgrade("quick_feet");
            Assert.IsNotNull(feet);
            Assert.IsFalse(feet.IsItem);

            Assert.IsTrue(company.TryBuyUpgrade(feet));
            Assert.Greater(company.Multiplier("walk_speed", _content), 1f);

            company.Pack.Items.Clear();
            company.Store.Clear();
            Assert.Greater(company.Multiplier("walk_speed", _content), 1f, "Die Schulung ist weg");
        }

        [Test]
        public void AToolUpgradeDoesNotCountAsAPermanentBonus()
        {
            var company = Company();
            company.TryBuyUpgrade(_content.Upgrade("sharp_axe"));

            Assert.AreEqual(1f, company.Multiplier("fell_speed", _content),
                            "Die Axt wirkt zweimal, als Freischaltung und als Gegenstand");
            Assert.Greater(company.Power("fell_speed", _content), 1f,
                           "Mit Axt in der Hand muss die Arbeit schneller gehen");
        }

        [Test]
        public void EveryToolItemHasAnEffectThatSomethingUses()
        {
            string[] used = { "fell_speed", "lathe_speed", "saw_speed", "carry_limit", "walk_speed", "lathe_band" };

            foreach (var pair in _content.Items)
            {
                var item = pair.Value;
                if (!item.IsTool) continue;

                Assert.Contains(item.Tool, used, item.Id + " hat einen Effekt, den niemand liest");
                Assert.Greater(item.ToolValue, 1f, item.Id + " macht die Arbeit nicht schneller");
            }
        }

        [Test]
        public void EveryItemUpgradeNamesAnItemThatExists()
        {
            foreach (var pair in _content.Upgrades)
            {
                var def = pair.Value;
                if (!def.IsItem) continue;

                var item = _content.Item(def.Item);
                Assert.IsNotNull(item, def.Id + " verkauft " + def.Item + ", das es nicht gibt");
                Assert.AreEqual(def.Effect, item.Tool,
                                def.Id + " verspricht " + def.Effect + ", das Werkzeug macht " + item.Tool);
            }
        }

        /// <summary>
        /// Work takes the edge off, and a blunt tool is worth as much as no tool. That is the
        /// whole point: the bonus you bought is something you have to keep.
        /// </summary>
        [Test]
        public void ArbeitNimmtDieSchneideUndStumpfIstWieOhne()
        {
            var company = new CompanyState(_content, new Money(0));
            company.PickUp(new ItemKey("axe"), 1);
            company.Pack.Selected = 0;

            float sharp = company.ToolBonus("fell_speed", _content);
            Assert.Greater(sharp, 1f, "Die Axt wirkt nicht");
            Assert.AreEqual(1f, company.Edge("axe"), "Eine neue Axt ist nicht scharf");

            company.Worked("fell_speed", _content, 1f);
            Assert.Less(company.Edge("axe"), 1f, "Hacken nimmt nichts von der Schneide");
            Assert.Less(company.ToolBonus("fell_speed", _content), sharp,
                        "Die stumpfere Axt arbeitet genauso gut");

            company.SetEdge("axe", 0f);
            Assert.AreEqual(1f, company.ToolBonus("fell_speed", _content), 0.001f,
                            "Eine ganz stumpfe Axt ist noch besser als keine");

            // Half the edge is half the bonus, straight across.
            company.SetEdge("axe", 0.5f);
            Assert.AreEqual(1f + (sharp - 1f) * 0.5f, company.ToolBonus("fell_speed", _content),
                            0.001f, "Der Schliff wirkt nicht gleichmaessig");
        }

        /// <summary>Hard wood eats the edge faster. Oak costs more than spruce in every way.</summary>
        [Test]
        public void HartesHolzNimmtMehrVonDerSchneide()
        {
            var soft = new CompanyState(_content, new Money(0));
            var hard = new CompanyState(_content, new Money(0));

            foreach (var company in new[] { soft, hard })
            {
                company.PickUp(new ItemKey("axe"), 1);
                company.Pack.Selected = 0;
            }

            soft.Worked("fell_speed", _content, 1f, 1f);
            hard.Worked("fell_speed", _content, 1f, 2.3f);

            Assert.Less(hard.Edge("axe"), soft.Edge("axe"), "Eiche kostet nicht mehr als Fichte");
        }

        [Test]
        public void SchaerfenGibtDieSchneideZurueckUndNichtMehr()
        {
            var company = new CompanyState(_content, new Money(0));

            company.SetEdge("axe", 0.4f);
            Assert.AreEqual(0.3f, company.Sharpen("axe", 0.3f), 0.001f);
            Assert.AreEqual(0.7f, company.Edge("axe"), 0.001f);

            // Over the top is not more than the top, and what it says it gave is the truth.
            Assert.AreEqual(0.3f, company.Sharpen("axe", 1f), 0.001f, "Es gibt mehr als ganz");
            Assert.AreEqual(1f, company.Edge("axe"), 0.001f);
            Assert.AreEqual(0f, company.Sharpen("axe", 0.5f), 0.001f);
        }

        /// <summary>A tool with no number for it never goes blunt, and the cart is one.</summary>
        [Test]
        public void WasNichtStumpfWirdBleibtScharf()
        {
            var company = new CompanyState(_content, new Money(0));
            company.PickUp(new ItemKey("handsaw"), 1);

            company.Worked("saw_speed", _content, 1f);
            Assert.Less(company.Edge("handsaw"), 1f, "Die Saege wird nie stumpf");

            company.Worked("carry_limit", _content, 1f);
            Assert.AreEqual(1f, company.Edge("handcart"), "Ein Wagen wird stumpf");
        }

        /// <summary>
        /// The shelves and the extraction are two purchases that change the box itself, and
        /// both have to hold after a save as well, which is why one method does it.
        /// </summary>
        [Test]
        public void RegaleUndAbsaugungAendernDieKiste()
        {
            var company = Company();

            int before = company.Store.SlotCount;
            Assert.IsNull(company.Factory.Dust, "Es wird schon abgesaugt");

            company.Wallet.Earn(Money.FromEuro(200));
            Assert.IsTrue(company.TryBuyUpgrade(_content.Upgrade("shelves")), "Der Kauf geht nicht durch");
            Assert.Greater(company.Store.SlotCount, before, "Die Kiste fasst nicht mehr");

            Assert.IsTrue(company.TryBuyUpgrade(_content.Upgrade("extraction")), "Der Kauf geht nicht durch");
            Assert.AreSame(company.Store, company.Factory.Dust, "Die Spaene gehen nicht in die Kiste");

            // A fresh company with the same purchases ends up with the same box.
            var loaded = new CompanyState(_content, new Money(0));
            loaded.UnlockedUpgrades.Add("shelves");
            loaded.UnlockedUpgrades.Add("extraction");
            loaded.Fitting();

            Assert.AreEqual(company.Store.SlotCount, loaded.Store.SlotCount);
            Assert.AreSame(loaded.Store, loaded.Factory.Dust);
        }

        /// <summary>
        /// A right over a piece of forest is the permission to work its woods. Bought, and the
        /// woods are on the list; before that they are not, and the list is never kept by hand.
        /// </summary>
        [Test]
        public void EinForstrechtGibtSeineHolzartenFrei()
        {
            var company = Company();

            Assert.IsTrue(company.UnlockedWoods.Contains("spruce"), "Fichte ist nicht frei");
            Assert.IsFalse(company.UnlockedWoods.Contains("oak"), "Eiche ist von Anfang an frei");

            company.Wallet.Earn(Money.FromEuro(600));
            Assert.IsTrue(company.TryBuyUpgrade(_content.Upgrade("forest_ridge")));
            Assert.IsTrue(company.UnlockedWoods.Contains("beech"), "Buche bleibt gesperrt");
            Assert.IsFalse(company.UnlockedWoods.Contains("oak"), "Der Suedhang kam gratis mit");

            Assert.IsTrue(company.TryBuyUpgrade(_content.Upgrade("forest_slope")));
            Assert.IsTrue(company.UnlockedWoods.Contains("oak"), "Eiche bleibt gesperrt");
        }

        /// <summary>
        /// Buying wood has to stay the expensive way, otherwise nobody walks into the forest
        /// again and the whole first half of the game is pointless.
        /// </summary>
        [Test]
        public void GekauftesHolzIstTeurerAlsGeholtes()
        {
            var logs = Pricing.ValueOf(new ItemKey("log", "spruce"), _content,
                                       Pricing.LogsPerDelivery(_content));
            var order = Pricing.Delivery("spruce", _content);

            Assert.Greater(order.Cents, logs.Cents, "Eine Lieferung kostet nicht mehr als das Holz wert ist");

            // And harder wood costs more to order, the same way it is worth more to sell.
            Assert.Greater(Pricing.Delivery("oak", _content).Cents, order.Cents,
                           "Eiche wird nicht teurer geliefert als Fichte");
        }
    }
}
