using System.Collections.Generic;
using WoodWorkshop.Core.Content;

namespace WoodWorkshop.Core.Production
{
    public enum BeltStop
    {
        Runs = 0,
        NoKind = 1,
        /// <summary>A chute needs a drop, and this one has none.</summary>
        NoSlope = 2,
        /// <summary>Nobody is turning the handle.</summary>
        NoCrank = 3,
        NoPower = 4,
        /// <summary>Nothing on it, which is not a fault.</summary>
        Empty = 5,
        /// <summary>The front parcel has nowhere to go.</summary>
        Blocked = 6
    }

    /// <summary>One parcel riding along a section. The place is a whole slot, never a fraction.</summary>
    public struct Ride
    {
        public ItemKey Key;
        public int Count;
        public int Slot;

        /// <summary>
        /// Just handed over from the section before. It waits out the rest of this tick, so a
        /// parcel moves one slot per tick and not two just because it crossed a seam.
        /// </summary>
        public bool Fresh;
    }

    /// <summary>
    /// Which machine stands at a spot, with everything the answer depended on. A works with
    /// three hundred sections asks this six thousand times a second, and the answer changes
    /// when somebody pushes a machine around.
    /// </summary>
    public struct Contact
    {
        public Factory Floor;
        public int Layout;
        public float X;
        public float Z;
        public int Level;
        public Machine Found;
    }

    /// <summary>
    /// One section of transport. It knows where it lies, which way it carries and what is on
    /// it. Everything else, where the parcel goes next above all, is decided by the list that
    /// steps all sections, because only the list can see the section after this one.
    ///
    /// Sections lie along a quarter turn, so the direction is one of four whole numbers and no
    /// angle has to be trusted.
    /// </summary>
    public sealed class Belt
    {
        public string KindId;

        /// <summary>The machine at either end, remembered until one of them is moved.</summary>
        internal Contact Ahead;
        internal Contact Behind;

        /// <summary>The middle of the section.</summary>
        public float X;
        public float Z;

        /// <summary>
        /// Which floor it lies on. Two sections on different floors are two lines, whatever
        /// they look like from above, and only a lift joins them.
        /// </summary>
        public int Level;

        /// <summary>Which way it carries. Snapped to a quarter turn.</summary>
        public float Yaw;

        /// <summary>The height of the carrying surface. A chute wants the next one lower.</summary>
        public float Height = 0.9f;

        /// <summary>Set by the game while somebody stands at the handle and turns it.</summary>
        public bool Cranked;

        /// <summary>
        /// Whether this section helps itself to the box, the stand or the landing it starts at.
        /// Off unless somebody put a wrench to it, because a line that quietly empties the
        /// store would be a trap and not an automation.
        /// </summary>
        public bool Tap;

        /// <summary>
        /// Which output a switch used last. Kept on the section and not worked out from the
        /// load, so a switch keeps alternating even when a line runs empty for a while.
        /// </summary>
        public int Turn;

        /// <summary>
        /// What a sorter lets go straight on. Empty means nothing is set yet, and then it
        /// behaves like a plain section, which is what a sorter nobody told anything should do.
        /// </summary>
        public string Wanted = "";

        public BeltStop Stop = BeltStop.Empty;
        public bool Running => Stop == BeltStop.Runs;

        /// <summary>Thousandths of a slot carried over from the last tick.</summary>
        public int Carry;

        /// <summary>Front first, so the parcel that is about to leave is the first one.</summary>
        public readonly List<Ride> Load = new List<Ride>();

        public int Pieces
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Load.Count; i++) count += Load[i].Count;
                return count;
            }
        }

        /// <summary>The direction, as whole steps. Quarter turns only, so this is exact.</summary>
        public void Direction(out float dx, out float dz)
        {
            int quarters = ((int)(Factory.Quarter(Yaw) / 90f)) & 3;

            switch (quarters)
            {
                case 1: dx = 1f; dz = 0f; return;
                case 2: dx = 0f; dz = -1f; return;
                case 3: dx = -1f; dz = 0f; return;
                default: dx = 0f; dz = 1f; return;
            }
        }

        public void Start(BeltDef def, out float x, out float z)
        {
            float dx, dz;
            Direction(out dx, out dz);
            float half = (def != null ? def.Length : 1.5f) / 2f;

            x = X - dx * half;
            z = Z - dz * half;
        }

        public void End(BeltDef def, out float x, out float z)
        {
            float dx, dz;
            Direction(out dx, out dz);
            float half = (def != null ? def.Length : 1.5f) / 2f;

            x = X + dx * half;
            z = Z + dz * half;
        }

        /// <summary>Where a parcel in this slot lies, for the eye and for handing over.</summary>
        public void SlotAt(BeltDef def, int slot, out float x, out float z)
        {
            float dx, dz;
            Direction(out dx, out dz);

            float length = def != null ? def.Length : 1.5f;
            int slots = def != null && def.Slots > 0 ? def.Slots : 6;
            float along = length * (slot + 0.5f) / slots - length / 2f;

            x = X + dx * along;
            z = Z + dz * along;
        }

        public bool Taken(int slot)
        {
            for (int i = 0; i < Load.Count; i++) if (Load[i].Slot == slot) return true;
            return false;
        }
    }
}
