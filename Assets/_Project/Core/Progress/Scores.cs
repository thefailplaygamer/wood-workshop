namespace WoodWorkshop.Core.Progress
{
    /// <summary>
    /// What a workshop can be measured by, each number under a name. The book shows them and
    /// the awards wait for them, and both ask here, so a name means the same thing in both
    /// places and a new number is added once.
    ///
    /// Everything is a whole number: money in cents, time in ticks, the rest counted. A name
    /// that means euros in one place and pieces in another is a mistake waiting in the content
    /// folder, so there is only one kind.
    /// </summary>
    public static class Scores
    {
        public const string Dowels = "dowels";
        public const string Hand = "hand";
        public const string Machine = "machine";
        public const string Sold = "sold";
        public const string Trees = "trees";
        public const string Orders = "orders";
        public const string Revenue = "revenue";
        public const string Earned = "earned";
        public const string Balance = "balance";
        public const string Reputation = "reputation";
        public const string Machines = "machines";
        public const string Belts = "belts";
        public const string Rooms = "rooms";
        public const string Crew = "crew";
        public const string Lamps = "lamps";
        public const string Roofs = "roofs";
        public const string Ticks = "ticks";
        public const string Spoiled = "spoiled";
        public const string Upgrades = "upgrades";

        /// <summary>Every name there is, in the order the book shows them.</summary>
        public static readonly string[] All =
        {
            Ticks, Dowels, Hand, Machine, Sold, Revenue, Orders, Trees,
            Earned, Balance, Reputation, Spoiled,
            Machines, Belts, Rooms, Crew, Lamps, Roofs, Upgrades
        };

        /// <summary>Whether anybody knows this name. The content check asks before the game runs.</summary>
        public static bool Known(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;

            for (int i = 0; i < All.Length; i++)
                if (All[i] == name) return true;

            return false;
        }

        /// <summary>
        /// Which of these are money in cents, because a thousand of them is ten euros and
        /// nobody wants to read that as a thousand.
        /// </summary>
        public static bool IsMoney(string name) =>
            name == Revenue || name == Earned || name == Balance;

        /// <summary>The number itself. An unknown name is zero and not a throw: content may be wrong.</summary>
        public static long Of(CompanyState company, string name)
        {
            if (company == null || string.IsNullOrEmpty(name)) return 0;

            switch (name)
            {
                case Dowels: return company.DowelsMade;
                case Hand: return company.HandMade;
                case Machine: return Above(company.DowelsMade - company.HandMade);
                case Sold: return company.DowelsSold;
                case Trees: return company.TreesFelled;
                case Orders: return company.OrdersDone;
                case Revenue: return company.ShippedCents;
                case Earned: return company.Wallet.TotalEarned.Cents;
                case Balance: return Above(company.Wallet.Balance.Cents);
                case Reputation: return company.Reputation;
                case Machines: return company.Factory.Count;
                case Belts: return company.Conveyors.Count;
                case Rooms: return Rooms_(company);
                case Crew: return company.Hands.Count;
                case Lamps: return company.Lights.Count;
                case Roofs: return company.Roofs.Count;
                case Ticks: return company.Clock.Tick;
                case Spoiled: return company.Accidents;
                case Upgrades: return company.UnlockedUpgrades.Count;
                default: return 0;
            }
        }

        static long Above(long value) => value > 0 ? value : 0;

        /// <summary>
        /// How many rooms the firm has bought. The garage was always there and is not counted,
        /// which is why five is all of them.
        /// </summary>
        static long Rooms_(CompanyState company)
        {
            var content = company.Content;
            if (content == null) return 0;

            long count = 0;

            foreach (var id in company.UnlockedUpgrades)
            {
                var def = content.Upgrade(id);
                if (def != null && def.Effect == "room") count++;
            }

            return count;
        }
    }
}
