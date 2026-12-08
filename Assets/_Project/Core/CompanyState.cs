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

        public readonly HashSet<string> UnlockedUpgrades = new HashSet<string>();
        public readonly HashSet<string> UnlockedWoods = new HashSet<string>();

        public long DowelsMade;
        public long DowelsSold;
        public long TreesFelled;
        public long Accidents;
        /// <summary>Marks a save that was touched by the debug console. Never cleared again.</summary>
        public bool Cheated;

        public CompanyState(ContentDatabase content, Money startMoney)
        {
            Wallet = new Wallet(startMoney);
            Store = new Inventory(48, content);
            UnlockedWoods.Add("spruce");
        }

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
