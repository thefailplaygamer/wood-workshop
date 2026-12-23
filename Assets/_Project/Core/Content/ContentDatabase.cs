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
        readonly Dictionary<string, MachineLineDef> _lines = new Dictionary<string, MachineLineDef>();
        readonly Dictionary<string, CanopyDef> _canopies = new Dictionary<string, CanopyDef>();
        readonly Dictionary<string, LookDef> _presets = new Dictionary<string, LookDef>();
        readonly Dictionary<string, LampDef> _lamps = new Dictionary<string, LampDef>();
        readonly Dictionary<string, AwardDef> _awards = new Dictionary<string, AwardDef>();

        /// <summary>
        /// The awards in the order they stand in the file, because that is the order the book
        /// shows them in and a list that sorts itself would put the first dowel at the end.
        /// </summary>
        readonly List<AwardDef> _inOrder = new List<AwardDef>();
        DarkDef _dark;
        MarketDef _market;
        OutsideDef _outside;
        readonly Dictionary<string, BeltDef> _belts = new Dictionary<string, BeltDef>();
        readonly Dictionary<string, SectorDef> _sectors = new Dictionary<string, SectorDef>();
        readonly Dictionary<string, OrderDef> _orderKinds = new Dictionary<string, OrderDef>();
        readonly Dictionary<string, CrewDef> _crew = new Dictionary<string, CrewDef>();
        readonly Dictionary<string, UpgradeDef> _upgrades = new Dictionary<string, UpgradeDef>();
        readonly Dictionary<string, CosmeticDef> _cosmetics = new Dictionary<string, CosmeticDef>();
        readonly List<ActDef> _acts = new List<ActDef>();
        readonly Dictionary<string, SizeDef> _sizes = new Dictionary<string, SizeDef>();
        readonly List<SizeDef> _sizeOrder = new List<SizeDef>();

        /// <summary>Family and size to the one item that is both, for example dowel and 8x40.</summary>
        readonly Dictionary<string, ItemDef> _byFamily = new Dictionary<string, ItemDef>();

        public IReadOnlyDictionary<string, WoodDef> Woods => _woods;
        public IReadOnlyDictionary<string, ItemDef> Items => _items;
        public IReadOnlyDictionary<string, RecipeDef> Recipes => _recipes;
        public IReadOnlyDictionary<string, MachineDef> Machines => _machines;

        /// <summary>The three lines a single machine is upgraded along.</summary>
        public IReadOnlyDictionary<string, MachineLineDef> MachineLines => _lines;

        /// <summary>The roofs that can go up in the yard.</summary>
        public IReadOnlyDictionary<string, CanopyDef> Canopies => _canopies;
        public IReadOnlyDictionary<string, LookDef> Presets => _presets;
        public IReadOnlyDictionary<string, LampDef> Lamps => _lamps;
        public IReadOnlyList<AwardDef> Awards => _inOrder;
        public IReadOnlyDictionary<string, BeltDef> Belts => _belts;
        public IReadOnlyDictionary<string, SectorDef> Sectors => _sectors;
        public IReadOnlyDictionary<string, OrderDef> OrderKinds => _orderKinds;
        public IReadOnlyDictionary<string, CrewDef> CrewKinds => _crew;
        public IReadOnlyDictionary<string, UpgradeDef> Upgrades => _upgrades;
        public IReadOnlyDictionary<string, CosmeticDef> Cosmetics => _cosmetics;

        /// <summary>The acts in the order they are played.</summary>
        public IReadOnlyList<ActDef> Acts => _acts;

        readonly Dictionary<string, MarkDef> _marks = new Dictionary<string, MarkDef>();
        readonly List<MarkDef> _markOrder = new List<MarkDef>();

        /// <summary>The kinds of sign, in the order one key walks through them.</summary>
        public IReadOnlyList<MarkDef> MarkKinds => _markOrder;

        public void Add(MarkDef def)
        {
            if (def == null || string.IsNullOrEmpty(def.Id)) return;

            _marks[def.Id] = def;
            _markOrder.Add(def);
        }

        public MarkDef Mark(string id)
        {
            MarkDef def;
            return id != null && _marks.TryGetValue(id, out def) ? def : null;
        }

        /// <summary>The dowel sizes in the order they stand in the file, thin ones first.</summary>
        public IReadOnlyList<SizeDef> Sizes => _sizeOrder;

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
        public void Add(ItemDef d)
        {
            _items[d.Id] = d;
            if (!string.IsNullOrEmpty(d.Family) && !string.IsNullOrEmpty(d.Size))
                _byFamily[d.Family + "/" + d.Size] = d;
        }

        public void Add(SizeDef d)
        {
            if (!_sizes.ContainsKey(d.Id)) _sizeOrder.Add(d);
            else _sizeOrder[_sizeOrder.FindIndex(s => s.Id == d.Id)] = d;

            _sizes[d.Id] = d;
        }

        /// <summary>
        /// Whether this item belongs to that family, for example every dowel of every size.
        /// Everything that counts dowels asks here, so a new size counts from the day it is
        /// written into the file.
        /// </summary>
        public bool IsFamily(string itemId, string family)
        {
            var item = Item(itemId);
            return item != null && item.Family == family;
        }

        /// <summary>
        /// How many loose dowels are in one piece of this. One for the dowel itself, fifty for
        /// a bundle, and so on up to the pallet. Nought for everything that is no dowel. Read
        /// out of the recipes, so the answer cannot drift away from what is really packed.
        /// </summary>
        public int DowelsIn(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return 0;

            int known;
            if (_dowels.TryGetValue(itemId, out known)) return known;

            // Written down before looking, so a recipe that goes in a circle ends here.
            _dowels[itemId] = 0;

            int found = Unpack(Item(itemId));
            _dowels[itemId] = found;
            return found;
        }

        readonly Dictionary<string, int> _dowels = new Dictionary<string, int>();

        int Unpack(ItemDef item)
        {
            if (item == null || string.IsNullOrEmpty(item.Family)) return 0;
            if (item.Family == "dowel") return 1;

            foreach (var pair in _recipes)
            {
                var recipe = pair.Value;

                for (int o = 0; o < recipe.Output.Count; o++)
                {
                    var made = Item(recipe.Output[o].Item);
                    if (made == null || made.Family != item.Family || recipe.Output[o].Count < 1) continue;

                    for (int i = 0; i < recipe.Input.Count; i++)
                    {
                        var part = Item(recipe.Input[i].Item);
                        if (part == null || string.IsNullOrEmpty(part.Family)) continue;
                        if (part.Family == item.Family) continue;

                        int inside = DowelsIn(part.Id);
                        if (inside > 0) return inside * recipe.Input[i].Count / recipe.Output[o].Count;
                    }
                }
            }

            return 0;
        }

        /// <summary>
        /// The loose dowel this piece is made of, or the piece itself. The market asks: a
        /// bundle presses on the price of the dowel inside it and not on a price of its own.
        /// </summary>
        public string LooseOf(string itemId)
        {
            var item = Item(itemId);
            if (item == null || DowelsIn(itemId) <= 1) return itemId;

            var loose = Sized("dowel", item.Size);
            return loose != null ? loose.Id : itemId;
        }

        public SizeDef Size(string id)
        {
            SizeDef d;
            return id != null && _sizes.TryGetValue(id, out d) ? d : null;
        }

        /// <summary>
        /// The item of this family in this size, for example dowel and 8x40. Null when the
        /// combination does not exist, which is how a machine falls back to what its recipe says.
        /// </summary>
        public ItemDef Sized(string family, string size)
        {
            ItemDef d;
            return family != null && size != null && _byFamily.TryGetValue(family + "/" + size, out d)
                ? d : null;
        }
        public void Add(RecipeDef d) { _recipes[d.Id] = d; }
        public void Add(MachineDef d) { _machines[d.Id] = d; }
        public void Add(MachineLineDef d) { _lines[d.Id] = d; }
        public void Add(OutsideDef d) { if (d.Id == "open") _outside = d; }
        public void Add(CanopyDef d) { _canopies[d.Id] = d; }
        public void Add(LookDef d) { _presets[d.Id] = d; }
        public void Add(LampDef d) { _lamps[d.Id] = d; }

        public void Add(AwardDef d)
        {
            if (d == null || string.IsNullOrEmpty(d.Id)) return;

            if (!_awards.ContainsKey(d.Id)) _inOrder.Add(d);
            else _inOrder[_inOrder.FindIndex(one => one.Id == d.Id)] = d;

            _awards[d.Id] = d;
        }

        /// <summary>Only the one entry. A second rule about the dark would be two answers.</summary>
        public void Add(DarkDef d) { if (d != null && d.Id == "dark") _dark = d; }
        public void Add(MarketDef d) { if (d != null && d.Id == "market") _market = d; }
        public void Add(BeltDef d) { _belts[d.Id] = d; }
        public void Add(SectorDef d) { _sectors[d.Id] = d; }
        public void Add(OrderDef d) { _orderKinds[d.Id] = d; }
        public void Add(CrewDef d) { _crew[d.Id] = d; }
        public void Add(CosmeticDef d) { _cosmetics[d.Id] = d; }
        public void Add(UpgradeDef d) { _upgrades[d.Id] = d; }

        public void Add(ActDef d)
        {
            for (int i = 0; i < d.Goals.Count; i++) d.Goals[i].ActId = d.Id;
            _acts.Add(d);
        }

        public WoodDef Wood(string id) { WoodDef d; return id != null && _woods.TryGetValue(id, out d) ? d : null; }
        public ItemDef Item(string id) { ItemDef d; return id != null && _items.TryGetValue(id, out d) ? d : null; }
        public RecipeDef Recipe(string id) { RecipeDef d; return id != null && _recipes.TryGetValue(id, out d) ? d : null; }
        public MachineDef Machine(string id) { MachineDef d; return id != null && _machines.TryGetValue(id, out d) ? d : null; }
        public MachineLineDef MachineLine(string id) { MachineLineDef d; return id != null && _lines.TryGetValue(id, out d) ? d : null; }
        public CanopyDef Canopy(string id) { CanopyDef d; return id != null && _canopies.TryGetValue(id, out d) ? d : null; }
        public CosmeticDef Cosmetic(string id) { CosmeticDef d; return id != null && _cosmetics.TryGetValue(id, out d) ? d : null; }
        public LookDef Preset(string id) { LookDef d; return id != null && _presets.TryGetValue(id, out d) ? d : null; }
        public LampDef Lamp(string id) { LampDef d; return id != null && _lamps.TryGetValue(id, out d) ? d : null; }
        public AwardDef Award(string id) { AwardDef d; return id != null && _awards.TryGetValue(id, out d) ? d : null; }

        /// <summary>
        /// What the dark costs. Never null, the same as the open air, so a test without content
        /// still gets an answer instead of a crash.
        /// </summary>
        public DarkDef Dark => _dark ?? (_dark = new DarkDef());

        /// <summary>What the trade pays. Never null: without a file the plain numbers stand.</summary>
        public MarketDef Market => _market ?? MarketDef.Plain;

        /// <summary>
        /// What the open air costs a machine. Never null: without the file the numbers are the
        /// ones in the definition, so a test with no content still has an answer.
        /// </summary>
        public OutsideDef Outside => _outside ?? (_outside = new OutsideDef());
        public BeltDef Belt(string id) { BeltDef d; return id != null && _belts.TryGetValue(id, out d) ? d : null; }
        public SectorDef Sector(string id) { SectorDef d; return id != null && _sectors.TryGetValue(id, out d) ? d : null; }
        public CrewDef Crew(string id) { CrewDef d; return id != null && _crew.TryGetValue(id, out d) ? d : null; }
        public UpgradeDef Upgrade(string id) { UpgradeDef d; return id != null && _upgrades.TryGetValue(id, out d) ? d : null; }

        public ActDef Act(string id)
        {
            for (int i = 0; i < _acts.Count; i++)
                if (_acts[i].Id == id) return _acts[i];

            return null;
        }

        /// <summary>
        /// What a bench makes out of the thing in the hand, or nothing. A grade in the recipe is
        /// a demand: sanding a dowel that is already waxed is not work, it is damage. Spent says
        /// how many portions of the pile are used up already.
        /// </summary>
        public RecipeDef AtBench(string station, ItemKey held, int count, int spent = 0)
        {
            foreach (var pair in _recipes)
            {
                var recipe = pair.Value;
                if (recipe.Station != station || recipe.Input.Count != 1) continue;

                var wants = recipe.Input[0];
                if (wants.Item != held.ItemId || wants.Count * (1 + spent) > count) continue;
                if (wants.Fits(held.Quality)) return recipe;
            }

            return null;
        }

        public int StackSizeOf(string itemId)
        {
            var def = Item(itemId);
            return def == null ? 1 : (def.StackSize < 1 ? 1 : def.StackSize);
        }

        /// <summary>
        /// How a wood and an item become one name. German glues them together, English puts a
        /// space between them, so the join is a word in the table.
        /// </summary>
        public const string WoodenKey = "name.wooden";

        public string DisplayName(ItemKey key)
        {
            var item = Item(key.ItemId);
            string itemName = item != null ? item.Display : key.ItemId;
            var wood = Wood(key.WoodId);

            if (wood != null)
            {
                string pattern = Lang.Knows(WoodenKey) ? Lang.T(WoodenKey) : "{0} {1}";
                itemName = string.Format(pattern, wood.Prefix, itemName.ToLowerInvariant());
            }

            return itemName + QualitySuffix(key.Quality);
        }

        public static string QualitySuffix(Quality quality)
        {
            switch (quality)
            {
                case Quality.Scrap: return Grade("quality.scrap", ", scrap");
                case Quality.Sanded: return Grade("quality.sanded", ", sanded");
                case Quality.Fluted: return Grade("quality.fluted", ", fluted");
                case Quality.Waxed: return Grade("quality.waxed", ", waxed");
                default: return string.Empty;
            }
        }

        /// <summary>
        /// A grade in the language that is on, and the English one when no table was loaded,
        /// which is what a test without content gets.
        /// </summary>
        static string Grade(string key, string plain) => Lang.Knows(key) ? Lang.T(key) : plain;

        public int Count => _woods.Count + _items.Count + _recipes.Count + _machines.Count
                            + _upgrades.Count + _belts.Count + _lines.Count + _canopies.Count;
    }
}
