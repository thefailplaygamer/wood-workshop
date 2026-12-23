using WoodWorkshop.Core;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// What the cursor is carrying, and every rule about where a thing may go. The windows only
    /// show slots, the moving happens here, so the crate, the counter, the ramp and the boxes
    /// of a machine all behave the same way.
    /// </summary>
    public static class Hand
    {
        public static ItemKey Held;
        public static int HeldCount;

        static Inventory _from;
        static int _fromWhere = -1;
        static int _fromSlot = -1;

        public static bool Dragging => HeldCount > 0 && !Held.IsEmpty;

        /// <summary>
        /// Which thing the open window belongs to, for the holders that need a name. Two boxes
        /// of the same kind look alike on the wire, so the machine says which one it is.
        /// </summary>
        public static string Named;

        /// <summary>
        /// Anything in the air goes back where it came from, and if that is full, into the
        /// store. Nothing may quietly disappear because a window was closed.
        /// </summary>
        public static void PutBack()
        {
            if (!Dragging) { Clear(); return; }

            // Its own slot first, so a stack that was only looked at lies where it lay.
            int left = HeldCount;
            if (_from != null) left = _from.AddAt(_fromSlot, Held, left);
            if (_from != null && left > 0) left = _from.Add(Held, left);

            var runtime = Game.GameRuntime.Instance;
            if (left > 0 && runtime != null && runtime.Company != null)
                runtime.Company.Store.Add(Held, left);

            Clear();
        }

        static Hand() => Game.NetGame.Painted = Again;

        /// <summary>
        /// A new picture of the workshop came in while something is in the air. For the host it
        /// still lies in its slot, so it is lifted out of the picture again.
        /// </summary>
        public static void Again(int came)
        {
            if (!Dragging || _from == null || _fromSlot < 0) return;
            if (!Game.NetGame.Came(came, _fromWhere)) return;

            var slot = _from.Slot(_fromSlot);
            int there = !slot.IsEmpty && slot.Key.Equals(Held) ? slot.Count : 0;

            if (there < HeldCount) HeldCount = there;
            if (HeldCount <= 0) { Clear(); return; }

            _from.RemoveAt(_fromSlot, HeldCount);
        }

        static void Clear()
        {
            Held = default;
            HeldCount = 0;
            _from = null;
            _fromWhere = -1;
            _fromSlot = -1;
        }

        /// <summary>
        /// As a guest the move only looks as if it happened here. The same move goes to the
        /// host, and its answer a tenth of a second later is the one that counts.
        /// </summary>
        static void Tell(int where, int slot, int count)
        {
            if (!Game.NetGame.IsGuest) return;
            if (_fromWhere < 0 || where < 0 || _fromSlot < 0) return;

            int move = ((_fromWhere & 0xF) << 24) | ((_fromSlot & 0xFF) << 16)
                     | ((where & 0xF) << 8) | (slot & 0xFF);
            Game.NetGame.Ask(Net.IntentKind.Shift, Named, move, count);
        }

        /// <summary>
        /// The two sides a window shows, so shift and a click can throw a stack over without
        /// anybody dragging it across the screen. Said once before the grids are shown.
        /// </summary>
        public static void Pair(Inventory here, int hereWhere, Inventory pack, int packWhere,
                                float weightLimit, PlayerPack carrier, string only = null,
                                string onlyNote = null)
        {
            _here = here;
            _hereWhere = hereWhere;
            _hereOnly = only;
            _hereNote = onlyNote;
            _pack = pack;
            _packWhere = packWhere;
            _limit = weightLimit;
            _carrier = carrier;
        }

        static Inventory _here, _pack;
        static int _hereWhere = -1, _packWhere = -1;
        static string _hereOnly, _hereNote;
        static float _limit;
        static PlayerPack _carrier;

        /// <summary>What a side takes, for a store that holds one kind of thing only.</summary>
        public static bool Fits(string only, ItemKey key) =>
            string.IsNullOrEmpty(only) || key.ItemId == only;

        /// <summary>
        /// Shift and a click: the whole stack goes to the other side of the window, into the
        /// first slot that has room for it. Slot by slot, because every single step is what
        /// the host is told, and a guest that moved eight at once would say nothing at all.
        /// </summary>
        public static void Throw(Inventory from, int fromWhere, int index)
        {
            if (from == null) return;

            bool mine = from == _pack;
            var to = mine ? _here : _pack;
            int toWhere = mine ? _hereWhere : _packWhere;
            string only = mine ? _hereOnly : null;

            float limit = mine ? 0f : _limit;
            var carrier = mine ? null : _carrier;

            if (to == null || to == from) return;

            var slot = from.Slot(index);
            if (slot.IsEmpty) return;

            if (!Fits(only, slot.Key))
            {
                Game.Remark.Say(Lang.T(string.IsNullOrEmpty(_hereNote) ? "ui.only" : _hereNote));
                return;
            }

            int want = slot.Count;
            if (limit > 0f && carrier != null)
            {
                int room = carrier.RoomFor(slot.Key, limit);
                if (room < want) want = room;

                if (want <= 0)
                {
                    Game.Remark.Say(Lang.T("hand.heavy.much"));
                    return;
                }
            }

            int moved = 0;
            while (moved < want)
            {
                int target = to.RoomAt(slot.Key);
                if (target < 0) break;

                int over = to.AddAt(target, slot.Key, want - moved);
                int step = want - moved - over;
                if (step <= 0) break;

                from.RemoveAt(index, step);

                _fromWhere = fromWhere;
                _fromSlot = index;
                Tell(toWhere, target, step);

                moved += step;
            }

            Clear();
            if (moved <= 0) Game.Remark.Say(Lang.T("ui.nothing.fits"));
        }

        public static void Lift(Inventory inventory, int where, int index, bool single)
        {
            var slot = inventory.Slot(index);
            if (slot.IsEmpty) return;

            int want = single ? 1 : slot.Count;
            int taken = inventory.RemoveAt(index, want);
            if (taken <= 0) return;

            Held = slot.Key;
            HeldCount = taken;
            _from = inventory;
            _fromWhere = where;
            _fromSlot = index;
        }

        public static void Place(Inventory inventory, int where, int index, float weightLimit,
                                 PlayerPack pack)
        {
            int allowed = Allowed(HeldCount, weightLimit, pack);
            if (allowed <= 0) return;

            var slot = inventory.Slot(index);

            // A slot with something else in it trades places, the usual way round.
            if (!slot.IsEmpty && slot.Key != Held && allowed >= HeldCount)
            {
                inventory.RemoveAt(index, slot.Count);
                int over = inventory.AddAt(index, Held, HeldCount);
                if (over > 0)
                {
                    // Would not fit, so put the slot back the way it was.
                    inventory.RemoveAt(index, HeldCount - over);
                    inventory.AddAt(index, slot.Key, slot.Count);
                    return;
                }

                Tell(where, index, 0);

                Held = slot.Key;
                HeldCount = slot.Count;

                // At the host a swap puts what lay here into the slot the hand came from. A
                // guest only holds the picture of it, so that is where it is from now on.
                if (Game.NetGame.IsGuest) return;

                _from = inventory;
                _fromWhere = where;
                _fromSlot = index;
                return;
            }

            int leftover = inventory.AddAt(index, Held, allowed);
            int moved = allowed - leftover;
            if (moved > 0) Tell(where, index, moved);

            HeldCount -= moved;
            if (HeldCount <= 0) Clear();
        }

        /// <summary>
        /// Letting go over a slot. Unlike a click this always ends with an empty hand: what
        /// lay there, or what did not fit, goes back to where the stack came from.
        /// </summary>
        public static void Drop(Inventory inventory, int where, int index, float weightLimit,
                                PlayerPack pack)
        {
            var from = _from;
            int fromWhere = _fromWhere, fromSlot = _fromSlot;

            int before = HeldCount;
            var what = Held;
            Place(inventory, where, index, weightLimit, pack);

            if (Dragging && Held == what && HeldCount == before)
                Game.Remark.Say(Lang.T(Allowed(before, weightLimit, pack) <= 0
                    ? "hand.heavy.much" : "ui.nothing.fits"));

            _from = from;
            _fromWhere = fromWhere;
            _fromSlot = fromSlot;
            PutBack();
        }

        public static void PlaceOne(Inventory inventory, int where, int index, float weightLimit,
                                    PlayerPack pack)
        {
            if (Allowed(1, weightLimit, pack) <= 0) return;

            int leftover = inventory.AddAt(index, Held, 1);
            if (leftover > 0) return;

            Tell(where, index, 1);

            HeldCount--;
            if (HeldCount <= 0) Clear();
        }

        /// <summary>A weighed target takes only what the carrier can still bear.</summary>
        static int Allowed(int count, float weightLimit, PlayerPack pack)
        {
            if (weightLimit <= 0f || pack == null) return count;

            int room = pack.RoomFor(Held, weightLimit);
            return room < count ? room : count;
        }

        /// <summary>Which inventory the stack came out of, so a window knows it was not this one.</summary>
        public static Inventory From => _from;
    }
}
