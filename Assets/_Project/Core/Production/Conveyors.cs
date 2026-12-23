using System.Collections.Generic;
using WoodWorkshop.Core.Content;

namespace WoodWorkshop.Core.Production
{
    /// <summary>
    /// Everything at the end of a belt that is not a machine and not another belt: the crate,
    /// the sales stand, and the floor. Where those stand is a question about the world, so the
    /// game answers it and the core only asks.
    /// </summary>
    public interface IBeltEnds
    {
        /// <summary>What takes goods at this spot, or null when there is nothing.</summary>
        Inventory Taking(float x, float z, float height);

        /// <summary>
        /// What hands goods out at this spot, for a section that has been set to tap it. The
        /// same places that take them, asked the other way round.
        /// </summary>
        Inventory Giving(float x, float z, float height);

        /// <summary>
        /// Nothing takes it. Then it really lies there, on the floor, and somebody has to pick
        /// it up. A belt that ends nowhere is a mistake you can see.
        /// </summary>
        void Falls(ItemKey key, int count, float x, float z, float height);
    }

    /// <summary>
    /// Every section of transport, in one list, stepped in one pass after the machines. The
    /// order in the list decides who gets the last free slot, the same way it does for power.
    ///
    /// A parcel lies on a whole slot and moves a whole slot at a time. Nothing is a fraction of
    /// a metre, so nothing drifts, and a section that was stepped three hundred times in one
    /// call looks exactly like one that was stepped three hundred times in three hundred.
    /// </summary>
    public sealed class Conveyors
    {
        readonly List<Belt> _belts = new List<Belt>();

        /// <summary>How close two sections have to be to hand over.</summary>
        public const float Together = 0.6f;

        /// <summary>How far a belt reaches into a machine or a crate at its end.</summary>
        public const float Into = 1.4f;

        /// <summary>
        /// The most sections one pull may buy. A line across the whole yard in one click would
        /// spend everything the firm has before anybody could look at it.
        /// </summary>
        public const int MostInARun = 40;

        public float PowerUse { get; private set; }

        /// <summary>Scratch list for the sections at one end. Kept so a tick allocates nothing.</summary>
        readonly List<Belt> _reach = new List<Belt>();

        public int Count => _belts.Count;
        public Belt At(int index) => _belts[index];
        public IEnumerable<Belt> All => _belts;

        public void Clear() => _belts.Clear();
        public void Adopt(Belt belt) { if (belt != null) _belts.Add(belt); }
        public bool Remove(Belt belt) => belt != null && _belts.Remove(belt);

        public void Trim(int count)
        {
            if (count < 0) count = 0;
            while (_belts.Count > count) _belts.RemoveAt(_belts.Count - 1);
        }

        public void Replace(int index, Belt belt)
        {
            if (belt != null && index >= 0 && index < _belts.Count) _belts[index] = belt;
        }

        public Belt Nearest(float x, float z, float reach)
        {
            Belt found = null;
            float best = reach * reach;

            for (int i = 0; i < _belts.Count; i++)
            {
                float dx = _belts[i].X - x;
                float dz = _belts[i].Z - z;
                float away = dx * dx + dz * dz;

                if (away > best) continue;
                best = away;
                found = _belts[i];
            }

            return found;
        }

        // ---- putting one down -----------------------------------------------------------

        public Belt Place(ContentDatabase content, Factory factory, string kindId,
                          float x, float z, float yaw, float height, out string note) =>
            Place(content, factory, kindId, x, z, yaw, height, Simulation.Walk.Ground, out note);

        public Belt Place(ContentDatabase content, Factory factory, string kindId,
                          float x, float z, float yaw, float height, int level, out string note)
        {
            note = null;

            var def = content != null ? content.Belt(kindId) : null;
            if (def == null)
            {
                note = "build.nobelt";
                return null;
            }

            if (!Free(content, factory, def, x, z, yaw, height, level, null))
            {
                note = "build.taken";
                return null;
            }

            var belt = new Belt
            {
                KindId = kindId,
                X = x,
                Z = z,
                Level = level,
                Yaw = Factory.Quarter(yaw),
                Height = height
            };

            _belts.Add(belt);
            return belt;
        }

        /// <summary>
        /// Whether a section may lie there. Two sections do not share a spot, and no section
        /// lies in a machine or in the workbench. Two that are far enough apart in height do
        /// cross, one above the other, which is the whole point of a chute.
        /// </summary>
        public bool Free(ContentDatabase content, Factory factory, BeltDef def,
                         float x, float z, float yaw, float height, Belt except) =>
            Free(content, factory, def, x, z, yaw, height, Simulation.Walk.Ground, except);

        public bool Free(ContentDatabase content, Factory factory, BeltDef def,
                         float x, float z, float yaw, float height, int level, Belt except)
        {
            if (def == null) return false;

            float width, depth;
            Area(def, yaw, out width, out depth);

            for (int i = 0; i < _belts.Count; i++)
            {
                var other = _belts[i];
                if (ReferenceEquals(other, except)) continue;

                var otherDef = content.Belt(other.KindId);
                if (otherDef == null) continue;

                if (other.Level != level) continue;
                if (Away(other.Height, height) > 0.35f) continue;

                float otherWidth, otherDepth;
                Area(otherDef, other.Yaw, out otherWidth, out otherDepth);

                bool apartX = Away(x, other.X) >= (width + otherWidth) / 2f;
                bool apartZ = Away(z, other.Z) >= (depth + otherDepth) / 2f;

                if (!apartX && !apartZ) return false;
            }

            return factory == null ||
                   factory.FreeArea(content, x, z, width, depth, level, null);
        }

        /// <summary>
        /// Whether one section may hand over to another at all, height and floor aside from
        /// where they lie. On one floor the two have to carry at the same height, and a lift
        /// is the one section that hands to the floor above, where the height means nothing.
        /// </summary>
        bool Joins(ContentDatabase content, Belt belt, Belt other)
        {
            var def = content != null ? content.Belt(belt.KindId) : null;
            bool lifts = def != null && def.Lifts;

            if (lifts) return other.Level == belt.Level + 1;

            return other.Level == belt.Level && Away(other.Height, belt.Height) <= 0.45f;
        }

        /// <summary>The floor a section hands over on, which is one up for a lift.</summary>
        static int Gives(BeltDef def, Belt belt) =>
            def != null && def.Lifts ? belt.Level + 1 : belt.Level;

        /// <summary>The rectangle a section covers, long side along the way it carries.</summary>
        public static void Area(BeltDef def, float yaw, out float width, out float depth)
        {
            int quarters = ((int)(Factory.Quarter(yaw) / 90f)) & 3;
            bool sideways = quarters == 1 || quarters == 3;

            float length = def.Length;
            float across = def.Width;

            width = sideways ? length : across;
            depth = sideways ? across : length;
        }

        static float Away(float a, float b) => a > b ? a - b : b - a;

        /// <summary>
        /// A free spot near the wish, in rings of half a metre and in a fixed order, the same
        /// way a machine is delivered.
        /// </summary>
        public bool FreeSpotNear(ContentDatabase content, Factory factory, BeltDef def,
                                 float wishX, float wishZ, float yaw, float height,
                                 out float x, out float z)
        {
            x = wishX;
            z = wishZ;

            if (Free(content, factory, def, wishX, wishZ, yaw, height, null)) return true;

            for (int ring = 1; ring <= 12; ring++)
            {
                float step = ring * 0.5f;

                for (int side = 0; side < 8; side++)
                {
                    float tryX = wishX + step * Sideways[side];
                    float tryZ = wishZ + step * Forward[side];

                    if (!Free(content, factory, def, tryX, tryZ, yaw, height, null)) continue;

                    x = tryX;
                    z = tryZ;
                    return true;
                }
            }

            return false;
        }

        static readonly float[] Sideways = { 1f, -1f, 0f, 0f, 1f, 1f, -1f, -1f };
        static readonly float[] Forward = { 0f, 0f, 1f, -1f, 1f, -1f, 1f, -1f };

        // ---- loading by hand ------------------------------------------------------------

        /// <summary>
        /// Puts something on the section by hand, as far back as there is room. This is the
        /// other half of the crank belt: one person turns the handle, one person lays on.
        /// Returns what did not fit.
        /// </summary>
        public int PutOn(ContentDatabase content, Belt belt, ItemKey key, int count)
        {
            var def = content != null ? content.Belt(belt.KindId) : null;
            if (def == null || count <= 0 || key.IsEmpty) return count;

            for (int slot = 0; slot < def.Slots; slot++)
            {
                if (belt.Taken(slot)) continue;

                belt.Load.Add(new Ride { Key = key, Count = count, Slot = slot });
                Sort(belt);
                return 0;
            }

            return count;
        }

        /// <summary>Takes the front parcel off again, for the hand that wants it back.</summary>
        public bool TakeOff(Belt belt, out ItemKey key, out int count)
        {
            key = ItemKey.None;
            count = 0;

            if (belt == null || belt.Load.Count == 0) return false;

            var ride = belt.Load[0];
            key = ride.Key;
            count = ride.Count;
            belt.Load.RemoveAt(0);
            return true;
        }

        /// <summary>Front first, so the parcel about to leave is always the first one.</summary>
        static void Sort(Belt belt)
        {
            belt.Load.Sort((a, b) => b.Slot.CompareTo(a.Slot));
        }

        // ---- the pass -------------------------------------------------------------------

        public void Step(ContentDatabase content, Factory factory, IBeltEnds ends, int ticks)
        {
            if (content == null || _belts.Count == 0) return;

            for (int t = 0; t < ticks; t++) Tick(content, factory, ends);
        }

        void Tick(ContentDatabase content, Factory factory, IBeltEnds ends)
        {
            float left = factory != null ? factory.PowerSupply - factory.MachineUse : 0f;
            float used = 0f;

            for (int i = 0; i < _belts.Count; i++)
            {
                var belt = _belts[i];
                var def = content.Belt(belt.KindId);

                if (def == null)
                {
                    belt.Stop = BeltStop.NoKind;
                    continue;
                }

                if (def.NeedsCrank && !belt.Cranked)
                {
                    belt.Stop = BeltStop.NoCrank;
                    continue;
                }

                if (def.NeedsSlope && !Downhill(content, belt, def))
                {
                    belt.Stop = BeltStop.NoSlope;
                    continue;
                }

                if (def.PowerKw > 0f)
                {
                    if (def.PowerKw > left)
                    {
                        belt.Stop = BeltStop.NoPower;
                        continue;
                    }

                    left -= def.PowerKw;
                    used += def.PowerKw;
                }

                Move(content, factory, ends, belt, def);
            }

            PowerUse = used;
            if (factory != null) factory.SetBeltUse(used);

            // The tick is over, so nothing is fresh any more.
            for (int i = 0; i < _belts.Count; i++)
            {
                var load = _belts[i].Load;

                for (int r = 0; r < load.Count; r++)
                {
                    if (!load[r].Fresh) continue;

                    var ride = load[r];
                    ride.Fresh = false;
                    load[r] = ride;
                }
            }
        }

        /// <summary>
        /// A chute lives off the drop. The section it hands to has to lie lower, and if there
        /// is none, the drop off the end is enough.
        /// </summary>
        bool Downhill(ContentDatabase content, Belt belt, BeltDef def)
        {
            float x, z;
            Handover(belt, def, out x, out z);

            var next = Next(content, belt, x, z);
            return next == null || next.Height < belt.Height - 0.02f;
        }

        void Move(ContentDatabase content, Factory factory, IBeltEnds ends, Belt belt, BeltDef def)
        {
            belt.Carry += def.SlotThousandths;
            int steps = belt.Carry / 1000;
            belt.Carry -= steps * 1000;

            belt.Stop = belt.Load.Count == 0 ? BeltStop.Empty : BeltStop.Runs;

            for (int s = 0; s < steps; s++) Advance(content, factory, ends, belt, def);

            Pull(content, factory, ends, belt, def);
        }

        void Advance(ContentDatabase content, Factory factory, IBeltEnds ends, Belt belt, BeltDef def)
        {
            for (int i = 0; i < belt.Load.Count; i++)
            {
                var ride = belt.Load[i];

                if (ride.Fresh) continue;

                if (ride.Slot >= def.Slots - 1)
                {
                    int moved = HandOver(content, factory, ends, belt, def, ride);

                    if (moved <= 0)
                    {
                        belt.Stop = BeltStop.Blocked;
                        continue;
                    }

                    if (moved >= ride.Count)
                    {
                        belt.Load.RemoveAt(i);
                        i--;
                        continue;
                    }

                    ride.Count -= moved;
                    belt.Load[i] = ride;
                    belt.Stop = BeltStop.Blocked;
                    continue;
                }

                if (belt.Taken(ride.Slot + 1)) continue;

                ride.Slot++;
                belt.Load[i] = ride;
            }
        }

        /// <summary>
        /// The parcel leaves the section. First another section, then a machine, then whatever
        /// the world has standing there, and if all of that is nothing, it falls on the floor.
        /// Returns how many pieces left.
        /// </summary>
        int HandOver(ContentDatabase content, Factory factory, IBeltEnds ends, Belt belt,
                     BeltDef def, Ride ride)
        {
            float x, z;
            Handover(belt, def, out x, out z);

            Nexts(content, belt, x, z, _reach);

            if (_reach.Count > 0)
            {
                var next = Pick(content, belt, def, ride, _reach);

                // Everything at the end is full or wrong. Then it waits, because a parcel that
                // cannot go on is a jam and not a loss.
                if (next == null) return 0;

                var nextDef = content.Belt(next.KindId);
                if (nextDef == null) return 0;

                int slot = Room(nextDef, next);
                if (slot < 0) return 0;

                next.Load.Add(new Ride
                {
                    Key = ride.Key, Count = ride.Count, Slot = slot, Fresh = true
                });

                Sort(next);
                return ride.Count;
            }

            var machine = factory != null
                          ? factory.Touching(content, x, z, Into, Gives(def, belt), ref belt.Ahead) : null;

            // The machine says what it takes. What it has no use for waits on the belt, where
            // it can be seen and taken off, instead of filling the input until nothing runs.
            if (machine != null && machine.Input != null)
                return ride.Count - Factory.Feed(content, machine, ride.Key, ride.Count);

            // A lift hands over on the floor above, where there is no box and no ground to
            // drop onto. With nothing waiting up there it jams, which is better than raining
            // parcels into the hall below.
            if (def.Lifts) return 0;

            if (ends != null)
            {
                var taking = ends.Taking(x, z, belt.Height);
                if (taking != null) return ride.Count - taking.Add(ride.Key, ride.Count);

                ends.Falls(ride.Key, ride.Count, x, z, belt.Height);
                return ride.Count;
            }

            return 0;
        }

        /// <summary>
        /// A section pulls out of the machine it starts at, and out of a box, a stand or a
        /// landing once somebody has set it to. The tap is a switch and not the rule, because
        /// a line that quietly empties the store would be a trap and not an automation.
        /// </summary>
        void Pull(ContentDatabase content, Factory factory, IBeltEnds ends, Belt belt, BeltDef def)
        {
            if (belt.Taken(0)) return;

            float x, z;
            belt.Start(def, out x, out z);

            float dx, dz;
            belt.Direction(out dx, out dz);

            var machine = factory != null
                          ? factory.Touching(content, x - dx * 0.3f, z - dz * 0.3f, Into, belt.Level,
                                             ref belt.Behind) : null;

            if (machine == null || machine.Output == null)
            {
                if (belt.Tap) Tapped(content, ends, belt, x, z);
                return;
            }

            foreach (var slot in machine.Output.Used())
            {
                var key = slot.Key;
                int count = slot.Count;

                if (!machine.Output.Remove(key, count)) continue;

                belt.Load.Add(new Ride { Key = key, Count = count, Slot = 0 });
                Sort(belt);
                return;
            }
        }

        /// <summary>
        /// One parcel off the store the section stands at. A stack at a time, so a tapped line
        /// looks like a line a person is loading and not like a hose.
        /// </summary>
        void Tapped(ContentDatabase content, IBeltEnds ends, Belt belt, float x, float z)
        {
            if (ends == null) return;

            var store = ends.Giving(x, z, belt.Height);
            if (store == null) return;

            foreach (var slot in store.Used())
            {
                var key = slot.Key;

                var item = content.Item(key.ItemId);
                int most = item != null && item.StackSize > 0 ? item.StackSize : 1;
                int count = slot.Count < most ? slot.Count : most;

                if (count <= 0 || !store.Remove(key, count)) continue;

                belt.Load.Add(new Ride { Key = key, Count = count, Slot = 0 });
                Sort(belt);
                return;
            }
        }

        /// <summary>The spot just past the end, where the next thing has to be.</summary>
        /// <summary>
        /// Which of the sections at the end gets this parcel. A plain section hands to the
        /// first that has room, a switch takes turns, and a sorter reads the parcel.
        /// </summary>
        Belt Pick(ContentDatabase content, Belt belt, BeltDef def, Ride ride, List<Belt> ends)
        {
            if (ends.Count == 1) return Room(content, ends[0]) >= 0 ? ends[0] : null;

            switch (def != null ? def.Junction : Junction.None)
            {
                case Junction.Split:
                {
                    // In turn, starting after the one that got the last parcel. A switch in
                    // front of a jam does not stop the other side.
                    for (int i = 0; i < ends.Count; i++)
                    {
                        int at = (belt.Turn + i) % ends.Count;
                        if (Room(content, ends[at]) < 0) continue;

                        belt.Turn = (at + 1) % ends.Count;
                        return ends[at];
                    }

                    return null;
                }

                case Junction.Sort:
                {
                    bool match = !string.IsNullOrEmpty(belt.Wanted) && ride.Key.ItemId == belt.Wanted;

                    // Straight on is the section that carries the same way as the sorter.
                    var straight = Straight(content, belt, ends);
                    var side = Other(ends, straight);

                    var first = match ? straight : side;
                    var second = match ? side : straight;

                    // What matches goes straight on and waits for it. What does not goes to
                    // the side, and if there is no side it stays put, or a sorter without a
                    // second line would quietly throw the rest away.
                    if (first != null && Room(content, first) >= 0) return first;
                    if (!match && second != null && Room(content, second) >= 0) return second;

                    return null;
                }

                default:
                {
                    for (int i = 0; i < ends.Count; i++)
                        if (Room(content, ends[i]) >= 0) return ends[i];

                    return null;
                }
            }
        }

        /// <summary>The section at the end that carries the same way as this one.</summary>
        Belt Straight(ContentDatabase content, Belt belt, List<Belt> ends)
        {
            float quarter = Factory.Quarter(belt.Yaw);

            for (int i = 0; i < ends.Count; i++)
                if (Factory.Quarter(ends[i].Yaw) == quarter) return ends[i];

            return null;
        }

        static Belt Other(List<Belt> ends, Belt not)
        {
            for (int i = 0; i < ends.Count; i++)
                if (!ReferenceEquals(ends[i], not)) return ends[i];

            return null;
        }

        /// <summary>
        /// Which slot a parcel can land on. A plain section only takes at its back, a merger
        /// takes anywhere there is room, so three lines can hand over in the same tick.
        /// </summary>
        static int Room(BeltDef def, Belt belt)
        {
            if (def == null || belt == null) return -1;

            if (def.Junction != Junction.Merge) return belt.Taken(0) ? -1 : 0;

            for (int slot = 0; slot < def.Slots; slot++)
                if (!belt.Taken(slot)) return slot;

            return -1;
        }

        int Room(ContentDatabase content, Belt belt) =>
            Room(content.Belt(belt.KindId), belt);

        public static void Handover(Belt belt, BeltDef def, out float x, out float z)
        {
            belt.End(def, out x, out z);

            float dx, dz;
            belt.Direction(out dx, out dz);

            x += dx * 0.3f;
            z += dz * 0.3f;
        }

        /// <summary>
        /// The section that starts where this one ends. Height counts: two sections at the same
        /// spot but a metre apart in height are not connected.
        /// </summary>
        public Belt Next(ContentDatabase content, Belt belt, float x, float z)
        {
            Belt found = null;
            float best = Together * Together;

            for (int i = 0; i < _belts.Count; i++)
            {
                var other = _belts[i];
                if (ReferenceEquals(other, belt)) continue;

                var def = content.Belt(other.KindId);
                if (def == null) continue;

                if (!Joins(content, belt, other)) continue;

                float sx, sz;
                other.Start(def, out sx, out sz);

                float dx = sx - x;
                float dz = sz - z;
                float away = dx * dx + dz * dz;

                if (away > best) continue;
                best = away;
                found = other;
            }

            return found;
        }

        /// <summary>
        /// Every section whose start lies at this point, nearest first. A plain section only
        /// ever uses the first one; a switch and a sorter need to see all of them.
        /// </summary>
        public void Nexts(ContentDatabase content, Belt belt, float x, float z, List<Belt> into)
        {
            if (into == null) return;
            into.Clear();

            float reach = Together * Together;

            for (int i = 0; i < _belts.Count; i++)
            {
                var other = _belts[i];
                if (ReferenceEquals(other, belt)) continue;

                var def = content.Belt(other.KindId);
                if (def == null) continue;
                if (!Joins(content, belt, other)) continue;

                float sx, sz;
                other.Start(def, out sx, out sz);

                float dx = sx - x;
                float dz = sz - z;
                if (dx * dx + dz * dz > reach) continue;

                into.Add(other);
            }

            // The list order decides who gets the piece when two lie equally close, and the
            // list is the same on every machine, so two computers agree without talking.
        }
    }
}
