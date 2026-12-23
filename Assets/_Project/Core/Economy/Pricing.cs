using WoodWorkshop.Core.Content;

namespace WoodWorkshop.Core.Economy
{
    /// <summary>
    /// What a thing is worth. Multiplicative on purpose: base price times wood times quality.
    /// Diameter and length already sit in the item id, packaging and market come in M4 and M6.
    /// </summary>
    public static class Pricing
    {
        /// <summary>The numbers the trade runs on, out of the content or plain.</summary>
        public static MarketDef Rules(ContentDatabase content) =>
            content != null ? content.Market : MarketDef.Plain;

        /// <summary>How many logs one delivery brings.</summary>
        public static int LogsPerDelivery(ContentDatabase content) => Rules(content).LogsPerDelivery;

        /// <summary>What a delivery of logs costs, the yard's markup included.</summary>
        public static Money Delivery(string woodId, ContentDatabase content)
        {
            var rules = Rules(content);
            var logs = ValueOf(new ItemKey("log", woodId), content, rules.LogsPerDelivery);

            return new Money((long)(logs.Cents * rules.DeliveryMarkup));
        }

        public static float QualityFactor(Quality quality, ContentDatabase content = null)
        {
            var rules = Rules(content);

            switch (quality)
            {
                case Quality.Scrap: return rules.Scrap;
                case Quality.Sanded: return rules.Sanded;
                case Quality.Fluted: return rules.Fluted;
                case Quality.Waxed: return rules.Waxed;
                default: return 1.00f;
            }
        }

        public static Money ValueOf(ItemKey key, ContentDatabase content, int count = 1)
        {
            var item = content.Item(key.ItemId);
            if (item == null || count <= 0) return Money.Zero;

            double value = item.BaseValueCents;
            var wood = content.Wood(key.WoodId);
            if (wood != null) value *= wood.ValueFactor;
            value *= QualityFactor(key.Quality, content);

            return new Money((long)System.Math.Round(value)) * count;
        }
    }
}
