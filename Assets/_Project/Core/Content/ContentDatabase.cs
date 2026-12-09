using System.Collections.Generic;

namespace WoodWorkshop.Core.Content
{
    /// <summary>
    /// Everything that was loaded from StreamingAssets/content. Read only once loading is done.
    /// </summary>
    public sealed class ContentDatabase
    {
        readonly Dictionary<string, WoodDef> _woods = new Dictionary<string, WoodDef>();
        readonly Dictionary<string, ItemDef> _items = new Dictionary<string, ItemDef>();
        readonly Dictionary<string, RecipeDef> _recipes = new Dictionary<string, RecipeDef>();
        readonly Dictionary<string, MachineDef> _machines = new Dictionary<string, MachineDef>();
        readonly Dictionary<string, BeltDef> _belts = new Dictionary<string, BeltDef>();
        readonly Dictionary<string, UpgradeDef> _upgrades = new Dictionary<string, UpgradeDef>();

        public IReadOnlyDictionary<string, WoodDef> Woods => _woods;
        public IReadOnlyDictionary<string, ItemDef> Items => _items;
        public IReadOnlyDictionary<string, RecipeDef> Recipes => _recipes;
        public IReadOnlyDictionary<string, MachineDef> Machines => _machines;
        public IReadOnlyDictionary<string, BeltDef> Belts => _belts;
        public IReadOnlyDictionary<string, UpgradeDef> Upgrades => _upgrades;

        ulong _mark = 14695981039346656037UL;

        /// <summary>
        /// Fingerprint of the content files as they were read. Host and guest compare it before
        /// anybody joins, because two workshops with different prices drift apart in a minute
        /// and nobody could tell why.
        /// </summary>
        public string Fingerprint => _mark.ToString("x16");

        /// <summary>Folds one file into the fingerprint. Whitespace is ignored, numbers are not.</summary>
        public void Mix(string text)
        {
            if (string.IsNullOrEmpty(text)) return;

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == ' ' || c == '\t' || c == '\r' || c == '\n') continue;
                _mark ^= c;
                _mark *= 1099511628211UL;
            }
        }

        public void Add(WoodDef d) { _woods[d.Id] = d; }
        public void Add(ItemDef d) { _items[d.Id] = d; }
        public void Add(RecipeDef d) { _recipes[d.Id] = d; }
        public void Add(MachineDef d) { _machines[d.Id] = d; }
        public void Add(BeltDef d) { _belts[d.Id] = d; }
        public void Add(UpgradeDef d) { _upgrades[d.Id] = d; }

        public WoodDef Wood(string id) { WoodDef d; return id != null && _woods.TryGetValue(id, out d) ? d : null; }
        public ItemDef Item(string id) { ItemDef d; return id != null && _items.TryGetValue(id, out d) ? d : null; }
        public RecipeDef Recipe(string id) { RecipeDef d; return id != null && _recipes.TryGetValue(id, out d) ? d : null; }
        public MachineDef Machine(string id) { MachineDef d; return id != null && _machines.TryGetValue(id, out d) ? d : null; }
        public BeltDef Belt(string id) { BeltDef d; return id != null && _belts.TryGetValue(id, out d) ? d : null; }
        public UpgradeDef Upgrade(string id) { UpgradeDef d; return id != null && _upgrades.TryGetValue(id, out d) ? d : null; }

        public int StackSizeOf(string itemId)
        {
            var def = Item(itemId);
            return def == null ? 1 : (def.StackSize < 1 ? 1 : def.StackSize);
        }

        public string DisplayName(ItemKey key)
        {
            var item = Item(key.ItemId);
            string itemName = item != null ? item.Name : key.ItemId;
            var wood = Wood(key.WoodId);
            if (wood != null)
            {
                string prefix = string.IsNullOrEmpty(wood.NamePrefix) ? wood.Name : wood.NamePrefix;
                itemName = prefix + itemName.ToLowerInvariant();
            }
            return itemName + QualitySuffix(key.Quality);
        }

        public static string QualitySuffix(Quality quality)
        {
            switch (quality)
            {
                case Quality.Scrap: return ", Ausschuss";
                case Quality.Sanded: return ", geschliffen";
                case Quality.Fluted: return ", geriffelt";
                case Quality.Waxed: return ", gewachst";
                default: return string.Empty;
            }
        }

        public int Count => _woods.Count + _items.Count + _recipes.Count + _machines.Count
                            + _upgrades.Count + _belts.Count;
    }
}
