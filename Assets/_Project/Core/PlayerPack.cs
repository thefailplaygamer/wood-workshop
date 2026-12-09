using WoodWorkshop.Core.Content;

namespace WoodWorkshop.Core
{
    /// <summary>
    /// What the player carries: nine slots and a weight limit. The slot in hand is the selected
    /// one, that is what stations take and what the sales stand receives.
    ///
    /// Weight is what actually stops you, not the slot count. One log fills you up, two hundred
    /// dowels do not.
    /// </summary>
    public sealed class PlayerPack
    {
        public const int SlotCount = 9;

        public readonly Inventory Items;
        readonly ContentDatabase _content;

        /// <summary>Weight the player manages without help. The handcart raises it.</summary>
        public float BaseLimit = 12f;

        int _selected;

        public PlayerPack(ContentDatabase content)
        {
            _content = content;
            Items = new Inventory(SlotCount, content);
        }

        public int Selected
        {
            get => _selected;
            set
            {
                int index = value % SlotCount;
                if (index < 0) index += SlotCount;
                _selected = index;
            }
        }

        public InventorySlot Slot => Items.Slot(_selected);
        public bool HasSelection => !Items.Slot(_selected).IsEmpty;
        public ItemKey SelectedKey => Items.Slot(_selected).Key;

        public float Weight
        {
            get
            {
                float sum = 0f;
                foreach (var slot in Items.Used()) sum += WeightOf(slot.Key) * slot.Count;
                return sum;
            }
        }

        public float WeightOf(ItemKey key)
        {
            var item = _content.Item(key.ItemId);
            return item != null ? item.Weight : 1f;
        }

        /// <summary>Zero when empty, one at the limit. Drives walking speed.</summary>
        public float Load(float limit) => limit <= 0f ? 1f : Clamp01(Weight / limit);

        /// <summary>
        /// Puts what fits into the pack and returns what is left over. The caller decides where
        /// the rest goes, usually into the output tray of the station that made it.
        /// </summary>
        /// <summary>How many more of this the carrier could take before it gets too heavy.</summary>
        public int RoomFor(ItemKey key, float limit)
        {
            float each = WeightOf(key);
            if (each <= 0f) return int.MaxValue;

            float free = limit - Weight;
            return free <= 0f ? 0 : (int)(free / each);
        }

        public int Add(ItemKey key, int count, float limit)
        {
            if (count <= 0) return 0;

            int room = count;
            int byWeight = RoomFor(key, limit);
            if (byWeight < room) room = byWeight;

            if (room <= 0) return count;

            int leftover = Items.Add(key, room);
            return count - room + leftover;
        }

        /// <summary>Takes one piece out of the slot in hand.</summary>
        public bool TakeOne()
        {
            var slot = Items.Slot(_selected);
            if (slot.IsEmpty) return false;
            return Items.Remove(slot.Key, 1);
        }

        /// <summary>Empties the slot in hand and says how many were in it.</summary>
        public int TakeStack()
        {
            var slot = Items.Slot(_selected);
            if (slot.IsEmpty) return 0;
            return Items.Remove(slot.Key, slot.Count) ? slot.Count : 0;
        }

        /// <summary>Moves the hand to the next slot that holds something, if any does.</summary>
        public void SelectFilled()
        {
            if (HasSelection) return;
            for (int i = 0; i < SlotCount; i++)
                if (!Items.Slot(i).IsEmpty) { Selected = i; return; }
        }

        static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }
}
