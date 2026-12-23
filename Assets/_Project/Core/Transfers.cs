namespace WoodWorkshop.Core
{
    /// <summary>Where a thing can sit. Short numbers, because they travel over the wire.</summary>
    public enum Holder { Pack = 0, Store = 1, Stand = 2, MachineIn = 3, MachineOut = 4, Ramp = 5, Pile = 6 }

    /// <summary>
    /// Moving things between pack, crate and stand. One place for the rules, because the same
    /// move has to come out the same whether a hand did it on this computer or a message asked
    /// for it from another one.
    /// </summary>
    public static class Transfers
    {
        /// <summary>
        /// Takes from one slot and puts into another. A count of zero means the whole stack.
        /// A weight limit above zero weighs the target, which is how a pack refuses a trunk.
        /// Returns how many pieces actually moved.
        /// </summary>
        public static int Move(Inventory from, int fromSlot, Inventory to, int toSlot,
                               int count = 0, float limit = 0f, PlayerPack pack = null)
        {
            if (from == null || to == null) return 0;
            if (fromSlot < 0 || fromSlot >= from.SlotCount) return 0;
            if (toSlot < 0 || toSlot >= to.SlotCount) return 0;
            if (ReferenceEquals(from, to) && fromSlot == toSlot) return 0;

            var source = from.Slot(fromSlot);
            if (source.IsEmpty) return 0;

            int want = count <= 0 || count > source.Count ? source.Count : count;
            if (limit > 0f && pack != null)
            {
                int room = pack.RoomFor(source.Key, limit);
                if (room < want) want = room;
            }
            if (want <= 0) return 0;

            var target = to.Slot(toSlot);
            bool swap = !target.IsEmpty && !target.Key.Equals(source.Key);

            // Two different things trade places, but only as whole stacks. Half a swap would
            // leave somebody holding something they never asked for.
            if (swap)
            {
                if (want < source.Count) return 0;
                if (limit > 0f && pack != null) return 0;

                int back = to.RemoveAt(toSlot, target.Count);
                int taken = from.RemoveAt(fromSlot, want);

                int over = to.AddAt(toSlot, source.Key, taken);
                int home = from.AddAt(fromSlot, target.Key, back);

                // Anything that would not fit goes back where it came from.
                if (over > 0)
                {
                    to.RemoveAt(toSlot, taken - over);
                    from.RemoveAt(fromSlot, back - home);
                    from.AddAt(fromSlot, source.Key, taken);
                    to.AddAt(toSlot, target.Key, back);
                    return 0;
                }

                return taken;
            }

            int moved = from.RemoveAt(fromSlot, want);
            if (moved <= 0) return 0;

            int leftover = to.AddAt(toSlot, source.Key, moved);
            if (leftover > 0) from.AddAt(fromSlot, source.Key, leftover);
            return moved - leftover;
        }
    }
}
