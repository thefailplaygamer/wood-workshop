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
        public SimClock Clock = new SimClock();

        /// <summary>
        /// What the player carries. Sits on the company for now because the save holds one
        /// player. In M2 every crew member gets their own.
        /// </summary>
        public PlayerPack Pack;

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
            Pack = new PlayerPack(content);
            Stand = new Inventory(12, content);
            UnlockedWoods.Add("spruce");
        }

        /// <summary>How much weight the player manages, with the handcart counted in.</summary>
        public float CarryLimit => Pack.BaseLimit * Multiplier("carry_limit", _content);

        /// <summary>Puts something in the pack and returns what did not fit.</summary>
        public int PickUp(ItemKey key, int count) => Pack.Add(key, count, CarryLimit);

        public bool IsUnlocked(string upgradeId) => UnlockedUpgrades.Contains(upgradeId);

        /// <summary>
        /// Combined effect of every unlocked upgrade with this key, multiplied together. An
        /// effect nobody bought returns one, so callers can use it without asking first.
        /// </summary>
        public float Multiplier(string effect, ContentDatabase content)
        {
            float value = 1f;
            foreach (var id in UnlockedUpgrades)
            {
                var def = content.Upgrade(id);
                if (def != null && def.Effect == effect) value *= def.Value;
            }
            return value;
        }

        public bool TryBuyUpgrade(UpgradeDef def)
        {
            if (def == null || IsUnlocked(def.Id)) return false;
            foreach (var need in def.Requires)
                if (!IsUnlocked(need)) return false;
            if (!Wallet.TrySpend(new Money(def.PriceCents))) return false;
            UnlockedUpgrades.Add(def.Id);
            return true;
        }
    }
}
