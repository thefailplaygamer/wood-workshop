using System.Collections.Generic;
using WoodWorkshop.Core.Content;

namespace WoodWorkshop.Core
{
    public struct InventorySlot
    {
        public ItemKey Key;
        public int Count;
        public bool IsEmpty => Count <= 0 || Key.IsEmpty;
    }

    /// <summary>
    /// Fixed number of slots, stacking by item and wood. Used for the shared store room and for
    /// player pockets. Machine input and output boxes use it too.
    /// </summary>
    public sealed class Inventory
    {
        readonly InventorySlot[] _slots;
        readonly ContentDatabase _content;

        public Inventory(int slotCount, ContentDatabase content)
        {
            _slots = new InventorySlot[slotCount < 1 ? 1 : slotCount];
            _content = content;
        }

        public int SlotCount => _slots.Length;
        public InventorySlot Slot(int index) => _slots[index];

        public int CountOf(ItemKey key)
        {
            int sum = 0;
            for (int i = 0; i < _slots.Length; i++)
                if (!_slots[i].IsEmpty && _slots[i].Key == key) sum += _slots[i].Count;
            return sum;
        }

        public bool Has(ItemKey key, int count) => CountOf(key) >= count;

        /// <summary>Adds what fits and returns the amount that did not.</summary>
        public int Add(ItemKey key, int count)
        {
            if (key.IsEmpty || count <= 0) return count;
            int stack = _content != null ? _content.StackSizeOf(key.ItemId) : 1;

            for (int i = 0; i < _slots.Length && count > 0; i++)
            {
                if (_slots[i].IsEmpty || _slots[i].Key != key) continue;
                int room = stack - _slots[i].Count;
                if (room <= 0) continue;
                int moved = room < count ? room : count;
                _slots[i].Count += moved;
                count -= moved;
            }

            for (int i = 0; i < _slots.Length && count > 0; i++)
            {
                if (!_slots[i].IsEmpty) continue;
                int moved = stack < count ? stack : count;
                _slots[i].Key = key;
                _slots[i].Count = moved;
                count -= moved;
            }

            return count;
        }

        public bool Remove(ItemKey key, int count)
        {
            if (count <= 0) return true;
            if (!Has(key, count)) return false;

            for (int i = 0; i < _slots.Length && count > 0; i++)
            {
                if (_slots[i].IsEmpty || _slots[i].Key != key) continue;
                int taken = _slots[i].Count < count ? _slots[i].Count : count;
                _slots[i].Count -= taken;
                count -= taken;
                if (_slots[i].Count <= 0) _slots[i] = default;
            }
            return true;
        }

        public void Clear()
        {
            for (int i = 0; i < _slots.Length; i++) _slots[i] = default;
        }

        public IEnumerable<InventorySlot> Used()
        {
            for (int i = 0; i < _slots.Length; i++)
                if (!_slots[i].IsEmpty) yield return _slots[i];
        }

        public int TotalItems
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < _slots.Length; i++) if (!_slots[i].IsEmpty) sum += _slots[i].Count;
                return sum;
            }
        }
    }
}
