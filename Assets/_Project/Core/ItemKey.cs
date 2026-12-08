using System;
using WoodWorkshop.Core.Content;

namespace WoodWorkshop.Core
{
    /// <summary>
    /// A concrete thing in the world or in a box. Wood and quality travel with the item instead
    /// of sitting in a side list, because every price and every machine downstream needs them.
    /// Diameter and length are part of the item id, so a new size is a line of JSON.
    /// </summary>
    public readonly struct ItemKey : IEquatable<ItemKey>
    {
        public readonly string ItemId;
        public readonly string WoodId;
        public readonly Quality Quality;

        public ItemKey(string itemId, string woodId = null, Quality quality = Quality.None)
        {
            ItemId = itemId;
            WoodId = string.IsNullOrEmpty(woodId) ? null : woodId;
            Quality = quality;
        }

        public bool IsEmpty => string.IsNullOrEmpty(ItemId);
        public static ItemKey None => default;

        public ItemKey With(Quality quality) => new ItemKey(ItemId, WoodId, quality);

        public bool Equals(ItemKey other) =>
            ItemId == other.ItemId && WoodId == other.WoodId && Quality == other.Quality;

        public override bool Equals(object obj) => obj is ItemKey other && Equals(other);

        public override int GetHashCode()
        {
            int h = ItemId == null ? 0 : ItemId.GetHashCode();
            h = (h * 397) ^ (WoodId == null ? 0 : WoodId.GetHashCode());
            return (h * 397) ^ (int)Quality;
        }

        public static bool operator ==(ItemKey a, ItemKey b) => a.Equals(b);
        public static bool operator !=(ItemKey a, ItemKey b) => !a.Equals(b);

        public override string ToString()
        {
            string s = ItemId;
            if (WoodId != null) s += ":" + WoodId;
            if (Quality != Quality.None) s += ":" + Quality;
            return s;
        }
    }
}
