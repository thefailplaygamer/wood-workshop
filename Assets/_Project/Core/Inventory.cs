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
        InventorySlot[] _slots;
        readonly ContentDatabase _content;

        public Inventory(int slotCount, ContentDatabase content)
        {
            _slots = new InventorySlot[slotCount < 1 ? 1 : slotCount];
            _content = content;
        }

        /// <summary>
        /// The one item this takes, or empty for everything. Asked here and not in the window,
        /// so a belt, a hired hand and a guest over the wire all get the same answer.
        /// </summary>
        public string Only = "";

        bool Takes(ItemKey key) => string.IsNullOrEmpty(Only) || key.ItemId == Only;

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
        /// <summary>
        /// How many more of this would fit, counting part-filled stacks and empty slots. Asked
        /// before anything is handed over, so half a batch never lands anywhere.
        /// </summary>
        public int RoomFor(ItemKey key)
        {
            if (key.IsEmpty || !Takes(key)) return 0;

            int stack = _content != null ? _content.StackSizeOf(key.ItemId) : 1;
            if (stack < 1) stack = 1;

            int room = 0;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].IsEmpty) room += stack;
                else if (_slots[i].Key == key) room += stack - _slots[i].Count;
            }

            return room;
        }

        /// <summary>
        /// The slot that would take this, a part filled stack before an empty one, and minus
        /// one when none would. A move has to name a slot, because that is what the host is
        /// told about it, and a hand that throws a stack across the window names none.
        /// </summary>
        public int RoomAt(ItemKey key)
        {
            if (key.IsEmpty || !Takes(key)) return -1;

            int stack = _content != null ? _content.StackSizeOf(key.ItemId) : 1;
            if (stack < 1) stack = 1;

            for (int i = 0; i < _slots.Length; i++)
                if (!_slots[i].IsEmpty && _slots[i].Key == key && _slots[i].Count < stack) return i;

            for (int i = 0; i < _slots.Length; i++)
                if (_slots[i].IsEmpty) return i;

            return -1;
        }

        /// <summary>
        /// Makes room for more stacks, for a shelf that was bought. Only ever bigger: shrinking
        /// would have to throw something away, and nothing in the workshop does that.
        /// </summary>
        public void Grow(int slotCount)
        {
            if (slotCount <= _slots.Length) return;

            var wider = new InventorySlot[slotCount];
            for (int i = 0; i < _slots.Length; i++) wider[i] = _slots[i];

            _slots = wider;
        }

        public int Add(ItemKey key, int count)
        {
            if (key.IsEmpty || count <= 0 || !Takes(key)) return count;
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

        /// <summary>
        /// Puts things in one named slot, which is what dragging onto a slot means. Returns what
        /// did not fit, so the caller can leave the rest where it came from.
        /// </summary>
        public int AddAt(int index, ItemKey key, int count)
        {
            if (key.IsEmpty || count <= 0 || !Takes(key)) return count;
            if (index < 0 || index >= _slots.Length) return count;

            int stack = _content != null ? _content.StackSizeOf(key.ItemId) : 1;

            if (_slots[index].IsEmpty)
            {
                int moved = stack < count ? stack : count;
                _slots[index].Key = key;
                _slots[index].Count = moved;
                return count - moved;
            }

            if (_slots[index].Key != key) return count;

            int room = stack - _slots[index].Count;
            if (room <= 0) return count;

            int fits = room < count ? room : count;
            _slots[index].Count += fits;
            return count - fits;
        }

        /// <summary>Takes from one named slot. Returns what really came out.</summary>
        public int RemoveAt(int index, int count)
        {
            if (index < 0 || index >= _slots.Length || count <= 0) return 0;
            if (_slots[index].IsEmpty) return 0;

            int taken = _slots[index].Count < count ? _slots[index].Count : count;
            _slots[index].Count -= taken;
            if (_slots[index].Count <= 0) _slots[index] = default;
            return taken;
        }

        /// <summary>Trades two slots, so dragging onto a full slot does something sensible.</summary>
        public void Swap(int a, int b)
        {
            if (a < 0 || b < 0 || a >= _slots.Length || b >= _slots.Length || a == b) return;

            var keep = _slots[a];
            _slots[a] = _slots[b];
            _slots[b] = keep;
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
