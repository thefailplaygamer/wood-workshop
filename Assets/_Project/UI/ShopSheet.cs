using UnityEngine.UIElements;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// The catalogue at the trader: wood by delivery, people, tools, what the crew learns and
    /// what the trade grants a name it knows. Machines are not here, they are on the build key.
    /// </summary>
    public sealed class ShopSheet : Catalog
    {
        protected override bool Wanted => Shop.Open != null;

        protected override string Headline => Lang.T("shop.board");

        protected override string Notice() => Shop.Notice;

        protected override void Shut()
        {
            var shop = Shop.Open;
            if (shop != null) shop.Close();
        }

        protected override string Stamp(CompanyState company) =>
            company.UnlockedUpgrades.Count + "/" + company.UnlockedWoods.Count + "/"
            + company.Hands.Count + "/" + company.Reputation + "/" + company.Pack.Items.TotalItems;

        protected override void Build()
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return;

            Woods(runtime);
            Hands(runtime);
            Upgrades(runtime, "tool", Lang.T("shop.tools"), Lang.T("shop.tools.note"));
            Upgrades(runtime, "right", Lang.T("shop.rights"), Lang.T("shop.rights.note"));
            Upgrades(runtime, "crew", Lang.T("shop.crew"), Lang.T("shop.crew.note"));
            Upgrades(runtime, "perk", Lang.T("shop.perks"), Lang.T("shop.perks.note"));
        }

        /// <summary>
        /// Wood out of the yard instead of out of the forest. One row per wood the firm is
        /// allowed to work.
        /// </summary>
        void Woods(GameRuntime runtime)
        {
            Group(Lang.T("shop.wood"), Lang.T("shop.wood.note"));

            foreach (var pair in runtime.Content.Woods)
            {
                var def = pair.Value;
                if (!runtime.Company.UnlockedWoods.Contains(def.Id)) continue;

                VisualElement right;
                Line(Lang.T("shop.wood.logs", Pricing.LogsPerDelivery(runtime.Content), def.Display),
                     null, out right);

                string id = def.Id;
                Price(right, Pricing.Delivery(def.Id, runtime.Content).Cents, () => Shop.BuyWood(id));
            }
        }

        /// <summary>Hiring, and who already works here. Where somebody stands is set at the machine.</summary>
        void Hands(GameRuntime runtime)
        {
            Group(Lang.T("shop.hands"), Lang.T("shop.hands.note"));

            var company = runtime.Company;

            foreach (var pair in runtime.Content.CrewKinds)
            {
                var def = pair.Value;

                if (company.Reputation < def.MinReputation)
                {
                    VisualElement shut;
                    var row = Line(def.Display, def.Says, out shut);
                    State(shut, Lang.T("shop.needs.name", def.MinReputation));
                    row.AddToClassList("line--off");
                    continue;
                }

                VisualElement right;
                Line(def.Display, def.Says + ", " + Lang.T("shop.hands.wage",
                                                          new Money(def.WageCentsPerHour)), out right);

                string id = def.Id;
                Price(right, def.HirePriceCents, () => Shop.Hire(id));
            }

            if (company.Hands.Count > 0) Group(Lang.T("shop.hands.yours"), null);

            foreach (var hand in company.Hands.All)
            {
                string where = hand.Posted
                               ? Lang.T("shop.hands.at", Where(runtime, hand.Post))
                               : Lang.T("shop.hands.idle");

                VisualElement right;
                Line(hand.Name + ", " + where, Lang.T("shop.hands.spoiled", hand.Spoiled), out right);

                string id = hand.Id;
                right.Add(Bits.Knob(Lang.T("shop.hands.go"), () => Shop.Fire(id), "knob--quiet"));
            }

            if (company.Unpaid > 0)
                List.Add(Bits.Dim(Lang.T("shop.hands.unpaid", company.Unpaid)));
        }

        /// <summary>One block of the board. All the same rows, because all of it is bought with money.</summary>
        void Upgrades(GameRuntime runtime, string kind, string title, string note)
        {
            Group(title, note);

            var company = runtime.Company;

            foreach (var pair in runtime.Content.Upgrades)
            {
                var def = pair.Value;
                if (def.Kind != kind) continue;

                VisualElement right;
                var row = Line(def.Display, def.Says, out right);

                bool owned = def.IsItem ? company.Owns(def.Item) : company.IsUnlocked(def.Id);
                string missing = Missing(runtime, def);

                if (owned)
                {
                    State(right, Where(runtime, def), "t--good");
                }
                else if (def.MinReputation > company.Reputation)
                {
                    State(right, Lang.T("shop.needs.name", def.MinReputation));
                    row.AddToClassList("line--off");
                }
                else if (missing != null)
                {
                    State(right, Lang.T("shop.needs", missing));
                    row.AddToClassList("line--off");
                }
                else
                {
                    string id = def.Id;
                    Price(right, def.PriceCents, () => Shop.Buy(id));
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
