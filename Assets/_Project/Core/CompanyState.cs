using System.Collections.Generic;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Simulation;

namespace WoodWorkshop.Core
{
    /// <summary>
    /// The company. Belongs to the host save, shared by everybody in the lobby. Everything that
    /// survives a restart lives here or hangs off it.
    /// </summary>
    public sealed class CompanyState
    {
        public string CompanyName = "Holzwerkstatt";
        public Wallet Wallet;
        public Inventory Store;

        /// <summary>
        /// Every machine standing in the workshop. Belongs to the firm and not to the scene, so
        /// it is saved, it is sent to guests and it runs without Unity.
        /// </summary>
        public readonly Production.Factory Factory = new Production.Factory();
        public SimClock Clock = new SimClock();

        /// <summary>Everybody who works here, each with their own pack.</summary>
        public Crew Crew;

        /// <summary>What the person at this computer carries.</summary>
        public PlayerPack Pack => Crew.Me.Pack;

        /// <summary>Goods laid out on the sales stand. Only these are for sale.</summary>
        public Inventory Stand;

        public readonly HashSet<string> UnlockedUpgrades = new HashSet<string>();
        public readonly HashSet<string> UnlockedWoods = new HashSet<string>();

        public long DowelsMade;
        public long DowelsSold;
        public long TreesFelled;
        public long Accidents;
        /// <summary>Marks a save that was touched by the debug console. Never cleared again.</summary>
        public bool Cheated;

        readonly ContentDatabase _content;

        public CompanyState(ContentDatabase content, Money startMoney)
        {
            _content = content;
            Wallet = new Wallet(startMoney);
            Store = new Inventory(48, content);
            Crew = new Crew(content);
            Stand = new Inventory(12, content);
            UnlockedWoods.Add("spruce");
        }

        /// <summary>How much weight the player manages, with the handcart counted in.</summary>
        public float CarryLimit => LimitFor(Crew.Me);

        public float LimitFor(CrewMember member) =>
            (member ?? Crew.Me).Pack.BaseLimit * Multiplier("carry_limit", _content);

        /// <summary>Puts something in the pack and returns what did not fit.</summary>
        public int PickUp(ItemKey key, int count) => PickUp(Crew.Me, key, count);

        /// <summary>Into one person's pack. A guest's work never lands in the host's.</summary>
        public int PickUp(CrewMember member, ItemKey key, int count)
        {
            var who = member ?? Crew.Me;
            return who.Pack.Add(key, count, LimitFor(who));
        }

        public bool IsUnlocked(string upgradeId) => UnlockedUpgrades.Contains(upgradeId);

        /// <summary>
        /// Combined effect of every unlocked upgrade with this key, multiplied together. An
        /// effect nobody bought returns one, so callers can use it without asking first.
        /// </summary>
        /// <summary>
        /// What the workshop itself and the crew are worth for this effect. Tools that are
        /// items are left out on purpose: they only count while somebody carries them, which
        /// is what <see cref="ToolBonus"/> answers.
        /// </summary>
        public float Multiplier(string effect, ContentDatabase content)
        {
            float value = 1f;
            foreach (var id in UnlockedUpgrades)
            {
                var def = content.Upgrade(id);
                if (def == null || def.Effect != effect || def.IsItem) continue;
                value *= def.Value;
            }
            return value;
        }

        /// <summary>
        /// What the tools in the pack add. A tool you swing has to be the slot in your hand, a
        /// tool you work with at a station only has to be with you. The best one counts, not all
        /// of them multiplied, so carrying three axes is pointless.
        /// </summary>
        public float ToolBonus(string effect, ContentDatabase content)
        {
            if (content == null || string.IsNullOrEmpty(effect)) return 1f;

            float best = 1f;
            foreach (var slot in Pack.Items.Used())
            {
                var def = content.Item(slot.Key.ItemId);
                if (def == null || def.Tool != effect) continue;
                if (def.ToolInHand && Pack.SelectedKey.ItemId != def.Id) continue;
                if (def.ToolValue > best) best = def.ToolValue;
            }
            return best;
        }

        /// <summary>Everything that counts for this effect right now.</summary>
        public float Power(string effect, ContentDatabase content) =>
            Multiplier(effect, content) * ToolBonus(effect, content);

        /// <summary>
        /// True when a bought tool is somewhere the company can still reach it. A tool left in
        /// the forest is gone, and then the catalogue sells it again.
        /// </summary>
        public bool Owns(string itemId) => Owns(itemId, Crew.Me);

        /// <summary>
        /// Does this person have one, counting the shared store. Somebody else's axe does not
        /// count, otherwise the second person in the lobby could never buy one.
        /// </summary>
        public bool Owns(string itemId, CrewMember who)
        {
            if (string.IsNullOrEmpty(itemId)) return false;

            var pack = (who ?? Crew.Me).Pack;
            foreach (var slot in pack.Items.Used()) if (slot.Key.ItemId == itemId) return true;
            foreach (var slot in Store.Used()) if (slot.Key.ItemId == itemId) return true;
            foreach (var slot in Stand.Used()) if (slot.Key.ItemId == itemId) return true;
            return false;
        }

        /// <summary>
        /// Buys one entry off the board. An entry that hands over an item may be bought again
        /// once that item is gone, so losing your axe costs money and not the run.
        /// </summary>
        public bool TryBuyUpgrade(UpgradeDef def) => TryBuyUpgrade(def, Crew.Me);

        /// <summary>
        /// The same, for one person. Everybody needs their own axe, so what counts as owned is
        /// what the buyer has, not what somebody else is carrying.
        /// </summary>
        public bool TryBuyUpgrade(UpgradeDef def, CrewMember buyer)
        {
            if (def == null) return false;

            var who = buyer ?? Crew.Me;
            if (def.IsItem ? Owns(def.Item, who) : IsUnlocked(def.Id)) return false;

            foreach (var need in def.Requires)
                if (!HasBought(need)) return false;

            if (!Wallet.TrySpend(new Money(def.PriceCents))) return false;

            if (def.IsItem)
            {
                var key = new ItemKey(def.Item, null);
                if (PickUp(who, key, 1) > 0) Store.Add(key, 1);
            }

            UnlockedUpgrades.Add(def.Id);
            return true;
        }

        /// <summary>Was this ever bought, whether it is a flag or a thing in a slot.</summary>
        public bool HasBought(string upgradeId) => IsUnlocked(upgradeId);
    }
}
