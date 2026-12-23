using System;

namespace WoodWorkshop.Core.Economy
{
    /// <summary>The company account. One per save, shared by everybody in the lobby.</summary>
    public sealed class Wallet
    {
        public Money Balance { get; private set; }
        public Money TotalEarned { get; private set; }
        public Money TotalSpent { get; private set; }

        public event Action<Money> Changed;

        public Wallet(Money start) { Balance = start; }

        public void Earn(Money amount)
        {
            if (amount.Cents <= 0) return;
            Balance += amount;
            TotalEarned += amount;
            Changed?.Invoke(Balance);
        }

        public bool CanAfford(Money amount) => Balance >= amount;

        public bool TrySpend(Money amount)
        {
            if (amount.Cents <= 0 || !CanAfford(amount)) return false;
            Balance -= amount;
            TotalSpent += amount;
            Changed?.Invoke(Balance);
            return true;
        }

        /// <summary>Debug only. Never call this from gameplay.</summary>
        /// <summary>What came in and went out before this session, as the save says.</summary>
        public void Remember(Money earned, Money spent)
        {
            TotalEarned = earned;
            TotalSpent = spent;
        }

        public void SetBalance(Money amount)
        {
            Balance = amount;
            Changed?.Invoke(Balance);
        }
    }
}
