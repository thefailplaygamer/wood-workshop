using WoodWorkshop.Core.Content;

namespace WoodWorkshop.Core.Economy
{
    /// <summary>
    /// What a thing is worth. Multiplicative on purpose: base price times wood times quality.
    /// Diameter and length already sit in the item id, packaging and market come in M4 and M6.
    /// </summary>
    public static class Pricing
    {
        public static float QualityFactor(Quality quality)
        {
            switch (quality)
            {
                case Quality.Scrap: return 0.30f;
                case Quality.Sanded: return 1.35f;
                case Quality.Fluted: return 1.70f;
                case Quality.Waxed: return 2.10f;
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
            value *= QualityFactor(key.Quality);

            return new Money((long)System.Math.Round(value)) * count;
        }
    }
}
