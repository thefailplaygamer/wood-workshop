using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// The catalogue at the trader: wood by delivery, people, tools, what the workshop is made
    /// of and what the trade grants a name it knows. Machines are not here, they are on the
    /// build key. Which page a purchase stands on is in upgrades.json.
    /// </summary>
    public sealed class ShopSheet : Catalog
    {
        protected override bool Wanted => Shop.Open != null;

        protected override string Headline => Lang.T("shop.board");
        protected override string Notice() => Shop.Notice;

        protected override int At
        {
            get => Shop.Tab;
            set => Shop.Tab = value;
        }

        protected override void Shut()
        {
            var shop = Shop.Open;
            if (shop != null) shop.Close();
        }

        protected override string Stamp(CompanyState company) =>
            company.UnlockedUpgrades.Count + "/" + company.UnlockedWoods.Count + "/"
            + company.Hands.Count + "/" + company.Reputation + "/" + company.Pack.Items.TotalItems;

        protected override void Pages()
        {
            Page(Lang.T("shop.tools"), Lang.T("shop.tools.note"), () => Upgrades("hand"));
            Page(Lang.T("shop.works"), Lang.T("shop.works.note"), () => Upgrades("works"));
            Page(Lang.T("shop.rooms"), Lang.T("shop.rooms.note"), () => Upgrades("room"));
            Page(Lang.T("shop.power"), Lang.T("shop.power.note"), () => Upgrades("power"));
            Page(Lang.T("shop.wood"), Lang.T("shop.wood.note"), Woods);
            Page(Lang.T("shop.hands"), Lang.T("shop.hands.note"), Hands);
            Page(Lang.T("shop.perks"), Lang.T("shop.perks.note"), () => Upgrades("perk"));
        }

        /// <summary>
        /// Wood out of the yard instead of out of the forest, for every wood the firm is
        /// allowed to work, and below it the rights to the better ones.
        /// </summary>
        void Woods()
        {
            var runtime = GameRuntime.Instance;

            foreach (var pair in runtime.Content.Woods)
            {
                var def = pair.Value;
                if (!runtime.Company.UnlockedWoods.Contains(def.Id)) continue;

                string id = def.Id;
                Sell(new Offer
                {
                    Name = Lang.T("shop.wood.logs", Pricing.LogsPerDelivery(runtime.Content), def.Display),
                    Picture = "logs:" + id,
                    Cents = Pricing.Delivery(id, runtime.Content).Cents,
                    Buy = () => Shop.BuyWood(id)
                });
            }

            Part(Lang.T("shop.rights"));
            Remark(Lang.T("shop.rights.note"));
            Upgrades("wood");
        }

        /// <summary>Hiring, what the crew learns, and who already works here.</summary>
        void Hands()
        {
            var runtime = GameRuntime.Instance;
            var company = runtime.Company;

            foreach (var pair in runtime.Content.CrewKinds)
            {
                var def = pair.Value;

                if (company.Reputation < def.MinReputation)
                {
                    Later(def.Display, Lang.T("shop.needs.name", def.MinReputation));
                    continue;
                }

                string id = def.Id;
                Sell(new Offer
                {
                    Name = def.Display,
                    Says = def.Says,
                    Facts = Lang.T("shop.hands.wage", new Money(def.WageCentsPerHour)),
                    Picture = "crew:" + id,
                    Cents = def.HirePriceCents,
                    Buy = () => Shop.Hire(id)
                });
            }

            if (company.Hands.Count > 0) Part(Lang.T("shop.hands.yours"));

            foreach (var hand in company.Hands.All)
            {
                string where = hand.Posted
                               ? Lang.T("shop.hands.at", Where(runtime, hand.Post))
                               : Lang.T("shop.hands.idle");

                string id = hand.Id;
                Line(hand.Name + ", " + where, Lang.T("shop.hands.spoiled", hand.Spoiled),
                     Lang.T("shop.hands.go"), () => Shop.Fire(id));
            }

            if (company.Unpaid > 0) Remark(Lang.T("shop.hands.unpaid", company.Unpaid));

            Part(Lang.T("shop.crew"));
            Remark(Lang.T("shop.crew.note"));
            Upgrades("crew");
        }

        /// <summary>Everything that stands on one page of the board.</summary>
        void Upgrades(string shelf)
        {
            var runtime = GameRuntime.Instance;
            var company = runtime.Company;

            foreach (var pair in runtime.Content.Upgrades)
            {
                var def = pair.Value;
                if (def.Shelf != shelf || def.Kind == "forest") continue;

                bool owned = def.IsItem ? company.Owns(def.Item) : company.IsUnlocked(def.Id);
                string missing = Missing(runtime, def);

                if (owned)
                {
                    Have(def.Display, Where(runtime, def));
                }
                else if (def.MinReputation > company.Reputation)
                {
                    Later(def.Display, Lang.T("shop.needs.name", def.MinReputation));
                }
                else if (missing != null)
                {
                    Later(def.Display, Lang.T("shop.needs", missing));
                }
                else
                {
                    string id = def.Id;
                    Sell(new Offer
                    {
                        Name = def.Display,
                        Says = def.Says,
                        Picture = def.IsItem ? "item:" + def.Item : "upgrade:" + id,
                        Cents = def.PriceCents,
                        Buy = () => Shop.Buy(id)
                    });
                }
            }
        }

        /// <summary>The name of the machine somebody stands at.</summary>
        static string Where(GameRuntime runtime, int index)
        {
            if (index < 0 || index >= runtime.Company.Factory.Count) return "";

            var machine = runtime.Company.Factory.At(index);
            var def = runtime.Content.Machine(machine.KindId);

            return def != null ? def.Display : machine.KindId;
        }

        /// <summary>Where a bought tool is, because that decides whether it is doing anything.</summary>
        static string Where(GameRuntime runtime, UpgradeDef def)
        {
            if (!def.IsItem) return Lang.T("shop.bought");

            var pack = runtime.Company.Pack;
            if (pack.SelectedKey.ItemId == def.Item) return Lang.T("shop.inhand");

            foreach (var slot in pack.Items.Used())
                if (slot.Key.ItemId == def.Item) return Lang.T("shop.inpack");

            return Lang.T("shop.instore");
        }

        static string Missing(GameRuntime runtime, UpgradeDef def)
        {
            foreach (var need in def.Requires)
            {
                if (runtime.Company.IsUnlocked(need)) continue;

                var other = runtime.Content.Upgrade(need);
                return other != null ? other.Display : need;
            }

            return null;
        }
    }
}
