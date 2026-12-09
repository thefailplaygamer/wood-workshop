using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Simulation;

namespace WoodWorkshop.Core.Economy
{
    /// <summary>
    /// The ramp in the yard. Whatever lies on it is taken away and paid for, without anybody
    /// pressing anything. It pays less than the counter does, and that is the whole deal: the
    /// counter is worth your time, the ramp is worth your line.
    /// </summary>
    public static class Shipping
    {
        /// <summary>What the ramp pays, against what the same piece fetches at the counter.</summary>
        public const float Cut = 0.86f;

        /// <summary>Ticks between two pieces leaving. A lorry, not a drain.</summary>
        public const int TicksPerPiece = 3;

        /// <summary>
        /// One pass of the ramp. Pieces leave one at a time, at a rate, so a line that makes
        /// more than this piles up on the ramp and you can see that it does.
        /// </summary>
        public static void Step(CompanyState company, ContentDatabase content, int ticks)
        {
            if (company == null || content == null || ticks <= 0) return;
            if (!company.HasRamp || company.Ramp.TotalItems == 0) return;

            company.RampTicks += ticks;

            int pieces = (int)(company.RampTicks / TicksPerPiece);
            if (pieces <= 0) return;

            company.RampTicks -= pieces * TicksPerPiece;

            for (int i = 0; i < pieces; i++)
                if (!Ship(company, content)) break;
        }

        /// <summary>
        /// One piece off the ramp. The front slot first, so what went on first goes out first
        /// and a jam clears in the order it arrived.
        /// </summary>
        static bool Ship(CompanyState company, ContentDatabase content)
        {
            foreach (var slot in company.Ramp.Used())
            {
                var key = slot.Key;
                if (!company.Ramp.Remove(key, 1)) return false;

                var paid = Pay(company, content, key, 1);

                company.Wallet.Earn(paid);
                company.Market.Took(key.ItemId, 1);
                company.Shipped++;
                company.ShippedCents += paid.Cents;

                if (key.ItemId == "dowel_8x40") company.DowelsSold++;

                return true;
            }

            return false;
        }

        /// <summary>What the ramp pays for this much of one kind.</summary>
        public static Money Pay(CompanyState company, ContentDatabase content, ItemKey key, int count)
        {
            if (company == null || count <= 0) return Money.Zero;

            var full = company.Market.Value(key, content, company.Clock, count);
            float share = Cut * company.Multiplier("ramp_cut", content);
            if (share > 1f) share = 1f;

            return new Money((long)System.Math.Round(full.Cents * share));
        }

        /// <summary>What lies on the ramp right now, at what the ramp pays for it.</summary>
        public static Money Waiting(CompanyState company, ContentDatabase content)
        {
            if (company == null) return Money.Zero;

            var sum = Money.Zero;
            foreach (var slot in company.Ramp.Used())
                sum += Pay(company, content, slot.Key, slot.Count);

            return sum;
        }
    }
}
