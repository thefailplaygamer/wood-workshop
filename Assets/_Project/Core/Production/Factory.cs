using System.Collections.Generic;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Simulation;

namespace WoodWorkshop.Core.Production
{
    /// <summary>
    /// Every machine in the workshop, in one list, stepped in one pass. No machine updates
    /// itself, there is no object per dowel, and the whole thing runs without Unity so the
    /// numbers can be tested.
    ///
    /// The order in the list decides everything that has to be decided in an order, which is
    /// what makes two computers agree: who gets the last watt, who gets the last free slot.
    /// </summary>
    public sealed class Factory
    {
        readonly List<Machine> _machines = new List<Machine>();

        /// <summary>
        /// What the house connection carries. Three and a half kilowatts is a socket in a
        /// garage, and that is where the workshop starts.
        /// </summary>
        public float PowerSupply = 3.5f;

        /// <summary>
        /// What a changeover costs, as a factor. Set from the company when something is bought,
        /// the same way the extraction sets where the dust goes.
        /// </summary>
        public float SetupFactor = 1f;

        /// <summary>
        /// Counts up whenever a machine is put down, moved or taken away. Anything that has
        /// drawn a map of the floor watches this instead of redrawing it every tick.
        /// </summary>
        public int Layout { get; private set; }

        /// <summary>Says that the floor is not what it was.</summary>
        public void Moved() => Layout++;

        /// <summary>What the machines drew in the last tick.</summary>
        public float MachineUse { get; private set; }

        /// <summary>
        /// What the belts drew in the last tick. Kept apart from the machines so the belts can
        /// ask what is left over without the answer depending on who ran first.
        /// </summary>
        public float BeltUse { get; private set; }

        /// <summary>Everything that was drawn in the last tick.</summary>
        public float PowerUse => MachineUse + BeltUse;

        /// <summary>
        /// Sets the draw without stepping anything. Only a guest does this, from what the host
        /// sent, because a guest never runs the machines itself.
        /// </summary>
        public void SetUse(float kilowatts)
        {
            MachineUse = kilowatts;
            BeltUse = 0f;
        }

        /// <summary>What the belts took this tick. Set once per tick, never added up.</summary>
        public void SetBeltUse(float kilowatts) => BeltUse = kilowatts;

        /// <summary>
        /// Where the extraction puts what it pulls out of the machines. Null means there is no
        /// extraction, and then sawdust takes a slot in the machine like everything else.
        /// </summary>
        public Inventory Dust;

        /// <summary>
        /// Called for everything a machine finishes, so the firm can keep count without the
        /// factory knowing what a firm is.
        /// </summary>
        public System.Action<RecipeDef, ItemKey, int> Delivered;

        /// <summary>
        /// Whether a spot has a roof over it. The world knows this and the core does not, so
        /// whoever builds the world leaves the answer here. Nothing set means everything is
        /// under a roof, which is what a test without a world should see.
        /// </summary>
        public static System.Func<float, float, bool> Sheltered;

        /// <summary>
        /// Whether a lamp reaches a spot. Left here by whoever builds the world, the same way
        /// as the roof. Nothing set means every spot is lit, which is what a test without a
        /// world should see.
        /// </summary>
        public static System.Func<float, float, bool> Lamplit;

        bool Sucked(ItemDef item) => Dust != null && item != null && item.Extracted;

        public int Count => _machines.Count;
        public Machine At(int index) => _machines[index];
        public int IndexOf(Machine machine) => _machines.IndexOf(machine);
        public IEnumerable<Machine> All => _machines;

        public void Clear() => _machines.Clear();

        /// <summary>
        /// Puts a machine down. Returns null when it does not fit, and then why is in the note.
        /// </summary>
        /// <summary>On the ground, which is where a machine goes unless somebody says otherwise.</summary>
        public Machine Place(ContentDatabase content, string kindId, float x, float z, float yaw,
                             out string note) =>
            Place(content, kindId, x, z, yaw, Simulation.Walk.Ground, out note);

        public Machine Place(ContentDatabase content, string kindId, float x, float z, float yaw,
                             int level, out string note)
        {
            note = null;

            var def = content != null ? content.Machine(kindId) : null;
            if (def == null)
            {
                note = "build.nokind";
                return null;
            }

            if (!Free(content, kindId, x, z, yaw, level, null))
            {
                note = "build.taken";
                return null;
            }

            var machine = new Machine
            {
                KindId = kindId,
                X = x,
                Z = z,
                Level = level,
                Yaw = Quarter(yaw),
                Input = new Inventory(def.InputSlots, content),
                Output = new Inventory(def.OutputSlots, content)
            };

            _machines.Add(machine);
            Layout++;
            return machine;
        }

        /// <summary>Takes it away again. What was inside is handed back by the caller.</summary>
        public bool Remove(Machine machine)
        {
            if (machine == null || !_machines.Remove(machine)) return false;

            Layout++;
            return true;
        }

        /// <summary>
        /// Puts a machine back where it stood, without asking whether it fits. A save is a
        /// fact, and a layout that loads differently than it was left is worse than one that
        /// breaks a rule written later.
        /// </summary>
        public void Adopt(Machine machine)
        {
            if (machine != null) _machines.Add(machine);
            Layout++;
        }

        /// <summary>
        /// What a socket in a garage carries. Everything above that is bought.
        /// </summary>
        public const float BaseSupply = 3.5f;

        /// <summary>
        /// A free spot close to where it was meant to go. Searched in rings of half a metre and
        /// in a fixed order, so the delivery lands in the same place on every computer. False
        /// when even twelve rings out is full, which means the yard is the problem.
        /// </summary>
        public bool FreeSpotNear(ContentDatabase content, string kindId, float wishX, float wishZ,
                                 float yaw, out float x, out float z) =>
            FreeSpotNear(content, kindId, wishX, wishZ, yaw, Simulation.Walk.Ground, out x, out z);

        public bool FreeSpotNear(ContentDatabase content, string kindId, float wishX, float wishZ,
                                 float yaw, int level, out float x, out float z)
        {
            x = wishX;
            z = wishZ;

            if (Free(content, kindId, wishX, wishZ, yaw, level, null)) return true;

            for (int ring = 1; ring <= 12; ring++)
            {
                float step = ring * 0.5f;

                for (int side = 0; side < 8; side++)
                {
                    float tryX = wishX + step * Sideways[side];
                    float tryZ = wishZ + step * Forward[side];

                    if (!Free(content, kindId, tryX, tryZ, yaw, level, null)) continue;

                    x = tryX;
                    z = tryZ;
                    return true;
                }
            }

            return false;
        }

        static readonly float[] Sideways = { 1f, -1f, 0f, 0f, 1f, 1f, -1f, -1f };
        static readonly float[] Forward = { 0f, 0f, 1f, -1f, 1f, -1f, 1f, -1f };

        /// <summary>
        /// Cuts the list down to this many. A guest uses it to match the host exactly, nothing
        /// in the game itself removes machines this way.
        /// </summary>
        public void Trim(int count)
        {
            if (count < 0) count = 0;
            while (_machines.Count > count) _machines.RemoveAt(_machines.Count - 1);
        }

        /// <summary>Puts a different machine in a place that is already taken.</summary>
        public void Replace(int index, Machine machine)
        {
            if (machine == null || index < 0 || index >= _machines.Count) return;
            _machines[index] = machine;
        }

        /// <summary>How close to its side something has to end to reach into a machine.</summary>
        public const float AtTheSide = 0.55f;

        /// <summary>
        /// The machine something at this spot reaches into. Measured to the side of it and not
        /// only to its middle: a frame saw is six metres long, and a belt that ends right at it
        /// is still three metres away from the middle.
        /// </summary>
        public Machine Touching(ContentDatabase content, float x, float z, float reach, int level,
                                ref Contact known)
        {
            if (ReferenceEquals(known.Floor, this) && known.Layout == Layout && known.X == x &&
                known.Z == z && known.Level == level)
                return known.Found;

            known.Floor = this;
            known.Layout = Layout;
            known.X = x;
            known.Z = z;
            known.Level = level;
            known.Found = Touching(content, x, z, reach, level);

            return known.Found;
        }

        public Machine Touching(ContentDatabase content, float x, float z, float reach, int level = 0)
        {
            Machine found = null;
            float best = float.MaxValue;

            for (int i = 0; i < _machines.Count; i++)
            {
                var machine = _machines[i];
                if (machine.Level != level) continue;

                float dx = Away(machine.X, x);
                float dz = Away(machine.Z, z);
                float middle = dx * dx + dz * dz;

                var def = content != null ? content.Machine(machine.KindId) : null;
                float side = float.MaxValue;

                if (def != null)
                {
                    float width, depth;
                    Footprint(def, machine.Yaw, out width, out depth);

                    float overX = dx - width / 2f;
                    float overZ = dz - depth / 2f;
                    if (overX < 0f) overX = 0f;
                    if (overZ < 0f) overZ = 0f;

                    side = overX * overX + overZ * overZ;
                }

                bool near = middle <= reach * reach || side <= AtTheSide * AtTheSide;
                if (!near) continue;

                // The side decides, and the middle settles a tie between two neighbours.
                float rank = (side < float.MaxValue ? side : middle) * 1000f + middle;
                if (rank >= best) continue;

                best = rank;
                found = machine;
            }

            return found;
        }

        public Machine Nearest(float x, float z, float reach, int level = 0)
        {
            Machine found = null;
            float best = reach * reach;

            for (int i = 0; i < _machines.Count; i++)
            {
                if (_machines[i].Level != level) continue;

                float dx = _machines[i].X - x;
                float dz = _machines[i].Z - z;
                float away = dx * dx + dz * dz;

                if (away > best) continue;
                best = away;
                found = _machines[i];
            }

            return found;
        }

        /// <summary>
        /// A rectangle in the hall that a machine may not stand on: the workbench, the lathe,
        /// the sales stand. They are not machines, they are furniture, and furniture does not
        /// belong in the save. The world says where it stands every time it is built.
        /// </summary>
        public void Reserve(float x, float z, float width, float depth)
        {
            _taken.Add(new Spot { X = x, Z = z, Width = width, Depth = depth });
        }

        /// <summary>Forgets the furniture. The world is being built again.</summary>
        public void ClearReserved() => _taken.Clear();

        /// <summary>
        /// Shuts every cell the furniture stands on. The rectangles belong to the factory, the
        /// grid belongs to the floor, and this is the one line where the two meet: a workbench
        /// is no more walkable than a machine.
        /// </summary>
        public void BlockFurniture(Simulation.Walk walk)
        {
            if (walk == null) return;

            for (int i = 0; i < _taken.Count; i++)
                walk.Block(_taken[i].X, _taken[i].Z, _taken[i].Width, _taken[i].Depth);
        }

        struct Spot
        {
            public float X;
            public float Z;
            public float Width;
            public float Depth;
        }

        readonly List<Spot> _taken = new List<Spot>();

        /// <summary>
        /// Whether a footprint at this spot is clear of every machine but the one named, which
        /// is how a machine can be asked whether it may stay where it is.
        /// </summary>
        public bool Free(ContentDatabase content, string kindId, float x, float z, float yaw,
                         Machine except) =>
            Free(content, kindId, x, z, yaw, except != null ? except.Level : Simulation.Walk.Ground,
                 except);

        public bool Free(ContentDatabase content, string kindId, float x, float z, float yaw,
                         int level, Machine except)
        {
            var def = content != null ? content.Machine(kindId) : null;
            if (def == null) return false;

            float width, depth;
            Footprint(def, yaw, out width, out depth);

            return FreeArea(content, x, z, width, depth, level, except);
        }

        /// <summary>
        /// The same question for a plain rectangle, which is what a belt section needs: it is
        /// not a machine, but it may not lie in one either.
        /// </summary>
        public bool FreeArea(ContentDatabase content, float x, float z, float width, float depth,
                             Machine except) =>
            FreeArea(content, x, z, width, depth, Simulation.Walk.Ground, except);

        public bool FreeArea(ContentDatabase content, float x, float z, float width, float depth,
                             int level, Machine except)
        {
            for (int i = 0; i < _machines.Count; i++)
            {
                var other = _machines[i];
                if (ReferenceEquals(other, except)) continue;
                if (other.Level != level) continue;

                var otherDef = content != null ? content.Machine(other.KindId) : null;
                if (otherDef == null) continue;

                float otherWidth, otherDepth;
                Footprint(otherDef, other.Yaw, out otherWidth, out otherDepth);

                bool apartX = Away(x, other.X) >= (width + otherWidth) / 2f;
                bool apartZ = Away(z, other.Z) >= (depth + otherDepth) / 2f;

                if (!apartX && !apartZ) return false;
            }

            // The furniture stands on the ground, and upstairs is nothing but deck.
            for (int i = 0; level == 0 && i < _taken.Count; i++)
            {
                var spot = _taken[i];

                bool apartX = Away(x, spot.X) >= (width + spot.Width) / 2f;
                bool apartZ = Away(z, spot.Z) >= (depth + spot.Depth) / 2f;

                if (!apartX && !apartZ) return false;
            }

            return true;
        }

        /// <summary>
        /// The footprint as an axis aligned rectangle. Turned by a quarter, length and depth
        /// swap places. Anything between is snapped, because a machine standing crooked is a
        /// collision test nobody can read.
        /// </summary>
        public static void Footprint(MachineDef def, float yaw, out float width, out float depth)
        {
            bool sideways = Turned(yaw);
            width = sideways ? def.FootprintZ : def.FootprintX;
            depth = sideways ? def.FootprintX : def.FootprintZ;
        }

        static bool Turned(float yaw)
        {
            int quarters = ((int)(Quarter(yaw) / 90f)) & 3;
            return quarters == 1 || quarters == 3;
        }

        /// <summary>Yaw snapped to a quarter turn, between zero and three hundred sixty.</summary>
        public static float Quarter(float yaw)
        {
            int quarters = (int)System.Math.Round(yaw / 90.0);
            quarters %= 4;
            if (quarters < 0) quarters += 4;
            return quarters * 90f;
        }

        static float Away(float a, float b) => a > b ? a - b : b - a;

        /// <summary>
        /// One pass over every machine. Ticks are whole simulation steps, so the same run gives
        /// the same result whatever the frame rate was.
        /// </summary>
        public void Step(ContentDatabase content, int ticks)
        {
            if (content == null || _machines.Count == 0) return;

            for (int t = 0; t < ticks; t++) Tick(content);
        }

        int _beat;

        void Tick(ContentDatabase content)
        {
            float left = PowerSupply;
            float used = 0f;

            bool look = _beat % SimClock.TicksPerSecond == 0;
            _beat++;

            for (int i = 0; i < _machines.Count; i++)
            {
                var machine = _machines[i];
                var def = content.Machine(machine.KindId);

                if (def == null)
                {
                    machine.Stop = MachineStop.NoRecipe;
                    continue;
                }

                // Roofs and lamps do not come and go ten times a second, and asking the world
                // about them is the dearest question in here.
                if (look || machine.Looked != Layout)
                {
                    machine.Looked = Layout;
                    machine.Rough = Sheltered != null && !Sheltered(machine.X, machine.Z);
                    machine.Dark = Lamplit != null && !Lamplit(machine.X, machine.Z);
                }

                if (machine.WantsService(def))
                {
                    machine.Stop = MachineStop.Worn;
                    continue;
                }

                // Having nothing to do is not the same as having nobody there. An empty
                // machine says it wants wood, which is the answer that helps.
                if (machine.Needed == 0)
                {
                    string ready;
                    Quality grade;
                    if (Pick(content, machine, def, out ready, out grade) == null)
                    {
                        machine.Stop = def.Recipes.Count == 0 ? MachineStop.NoRecipe
                                       : Clogged(content, machine) ? MachineStop.Wrong
                                       : MachineStop.NoInput;
                        continue;
                    }
                }

                // A half automatic machine runs while somebody stands next to it and refills.
                if (def.Level <= AutomationLevel.SemiAuto && !machine.Attended && !machine.Helper)
                {
                    machine.Stop = MachineStop.NoHand;
                    continue;
                }

                if (def.PowerKw > 0f)
                {
                    if (def.PowerKw > left)
                    {
                        machine.Stop = MachineStop.NoPower;
                        continue;
                    }

                    left -= def.PowerKw;
                    used += def.PowerKw;
                }

                Work(content, machine, def);
            }

            MachineUse = used;

            // The hand at a machine is said again every tick. Cleared here, so somebody who
            // was let go does not keep a machine running for the rest of the night.
            for (int i = 0; i < _machines.Count; i++) _machines[i].Helper = false;
        }

        /// <summary>
        /// Whether this cycle would turn out something finer than the open air allows. Asked of
        /// the grade the cycle really runs at, not of the recipe, because a recipe that keeps
        /// the grade it is given is as fine as whatever went in.
        /// </summary>
        static bool TooFine(ContentDatabase content, RecipeDef recipe, Quality grade)
        {
            if (content == null || recipe == null) return false;

            var open = content.Outside;
            if (open == null) return false;

            for (int i = 0; i < recipe.Output.Count; i++)
            {
                var amount = recipe.Output[i];
                var made = amount.TakesAnyGrade || amount.KeepsGrade ? grade : amount.Quality;

                if (made > open.TopGrade) return true;
            }

            return false;
        }

        /// <summary>Seconds as whole ticks, and never less than one for anything above zero.</summary>
        static long Ticks(float seconds)
        {
            if (seconds <= 0f) return 0;

            long ticks = (long)(seconds * SimClock.TicksPerSecond);
            return ticks < 1 ? 1 : ticks;
        }

        /// <summary>
        /// The key a part of a recipe means, with the wood and the grade of the running cycle
        /// filled in. Everything that reads a recipe goes through here, so the question before
        /// the cycle and the handover after it cannot answer differently.
        /// </summary>
        /// <summary>
        /// The item this part is, in the size a machine stands changed over to. A part without
        /// a family, or a machine without a size, is the part the recipe names: that is what
        /// every line in recipes.json means on its own.
        /// </summary>
        public static string InSize(ContentDatabase content, string itemId, string size)
        {
            if (content == null || string.IsNullOrEmpty(size)) return itemId;

            var item = content.Item(itemId);
            if (item == null || string.IsNullOrEmpty(item.Family)) return itemId;

            var sized = content.Sized(item.Family, size);
            return sized != null ? sized.Id : itemId;
        }

        /// <summary>
        /// The size this machine makes right now: the one it was changed over to, or the one
        /// its own recipe names. Everything that asks what comes off a machine asks here.
        /// </summary>
        public static string SizeOf(ContentDatabase content, Machine machine)
        {
            if (machine == null || content == null) return null;
            if (!string.IsNullOrEmpty(machine.SizeId)) return machine.SizeId;

            var def = content.Machine(machine.KindId);
            if (def == null) return null;

            for (int r = 0; r < def.Recipes.Count; r++)
            {
                var recipe = content.Recipe(def.Recipes[r]);
                if (recipe == null) continue;

                for (int o = 0; o < recipe.Output.Count; o++)
                {
                    var item = content.Item(recipe.Output[o].Item);
                    if (item != null && !string.IsNullOrEmpty(item.Size)) return item.Size;
                }
            }

            return null;
        }

        /// <summary>
        /// Whether this kind of machine can turn this size. The thick dowels want a lathe with
        /// a drive behind it, which is what a size says with its stage.
        /// </summary>
        public static bool Allows(ContentDatabase content, MachineDef def, string sizeId)
        {
            if (string.IsNullOrEmpty(sizeId)) return true;

            var size = content != null ? content.Size(sizeId) : null;
            if (size == null) return false;

            return def != null && def.Level >= size.MinLevel;
        }

        /// <summary>
        /// Whether this recipe cuts the dowel itself, out of something that has no size yet.
        /// Only there does the size decide how much wood goes in: sanding a thick dowel takes
        /// one dowel, the same as sanding a thin one.
        /// </summary>
        public static bool Turns(ContentDatabase content, RecipeDef recipe)
        {
            if (content == null || recipe == null) return false;

            for (int i = 0; i < recipe.Input.Count; i++)
            {
                var part = content.Item(recipe.Input[i].Item);
                if (part != null && !string.IsNullOrEmpty(part.Family)) return false;
            }

            for (int i = 0; i < recipe.Output.Count; i++)
                if (content.IsFamily(recipe.Output[i].Item, "dowel")) return true;

            return false;
        }

        /// <summary>How many pieces of this part one cycle takes, in the size being made.</summary>
        public static int Takes(ContentDatabase content, RecipeDef recipe, ItemAmount amount, string sizeId)
        {
            var size = content != null ? content.Size(sizeId) : null;
            if (size == null || size.Take <= 1 || !Turns(content, recipe)) return amount.Count;

            return amount.Count * size.Take;
        }

        /// <summary>How many pieces of this one cycle leaves, waste included.</summary>
        public static int Gives(ContentDatabase content, RecipeDef recipe, ItemAmount amount, string sizeId)
        {
            var size = content != null ? content.Size(sizeId) : null;
            if (size == null) return amount.Count;

            int many = size.Give > 1 && Turns(content, recipe) ? size.Give : 1;
            return amount.Waste ? size.Dust * amount.Count * many : amount.Count * many;
        }

        /// <summary>
        /// How many of this one cycle of this machine wants, over all its recipes. Nought says
        /// it has no use for it at all, and then it must not be let in.
        /// </summary>
        public static int Wants(ContentDatabase content, Machine machine, ItemKey key)
        {
            var def = content != null && machine != null ? content.Machine(machine.KindId) : null;
            if (def == null || key.IsEmpty) return 0;

            for (int r = 0; r < def.Recipes.Count; r++)
            {
                var recipe = content.Recipe(def.Recipes[r]);
                if (recipe == null || recipe.MinLevel > def.Level) continue;

                for (int i = 0; i < recipe.Input.Count; i++)
                {
                    var amount = recipe.Input[i];
                    if (InSize(content, amount.Item, machine.SizeId) != key.ItemId) continue;
                    if (!amount.TakesAnyGrade && amount.Quality != key.Quality) continue;

                    return Takes(content, recipe, amount, machine.SizeId);
                }
            }

            return 0;
        }

        /// <summary>
        /// How many of this may still go into the machine. Not the same as how many would fit:
        /// a kind that could never be completed stays outside. Four slots with three bundles of
        /// four different woods in them would stand there forever.
        /// </summary>
        public static int RoomIn(ContentDatabase content, Machine machine, ItemKey key)
        {
            if (machine == null || machine.Input == null) return 0;

            int need = Wants(content, machine, key);
            if (need <= 0) return 0;

            var input = machine.Input;
            int empty = 0, mine = 0, have = 0, promised = 0;

            for (int i = 0; i < input.SlotCount; i++)
            {
                var slot = input.Slot(i);
                if (slot.IsEmpty) { empty++; continue; }
                if (slot.Key.Equals(key)) { mine++; have += slot.Count; continue; }

                // The slots another kind still needs to become a cycle are spoken for. Each
                // kind is asked once, at the first slot it lies in.
                bool first = true;
                int held = 0, pieces = 0;

                for (int o = 0; o < input.SlotCount; o++)
                {
                    var other = input.Slot(o);
                    if (other.IsEmpty || !other.Key.Equals(slot.Key)) continue;
                    if (o < i) { first = false; break; }

                    held++;
                    pieces += other.Count;
                }

                if (!first) continue;

                int wants = Wants(content, machine, slot.Key);
                if (wants <= pieces) continue;

                int more = Slots(content, slot.Key, wants) - held;
                if (more > 0) promised += more;
            }

            int stack = Stack(content, key);
            int free = empty - promised;
            if (free < 0) free = 0;

            int missing = Slots(content, key, need) - mine;
            if (missing > free) return have > 0 ? mine * stack - have : 0;

            return mine * stack - have + free * stack;
        }

        static int Stack(ContentDatabase content, ItemKey key)
        {
            int stack = content != null ? content.StackSizeOf(key.ItemId) : 1;
            return stack < 1 ? 1 : stack;
        }

        static int Slots(ContentDatabase content, ItemKey key, int pieces)
        {
            int stack = Stack(content, key);
            return (pieces + stack - 1) / stack;
        }

        /// <summary>Puts in what may go in, and says how many stay outside.</summary>
        public static int Feed(ContentDatabase content, Machine machine, ItemKey key, int count)
        {
            int room = RoomIn(content, machine, key);
            if (room <= 0 || count <= 0) return count;

            int put = count < room ? count : room;
            return count - put + machine.Input.Add(key, put);
        }

        /// <summary>
        /// Whether something lies in the input that this machine has no use for. It waits just
        /// the same, but the reason is another one, and somebody has to take the thing out.
        /// </summary>
        public static bool Clogged(ContentDatabase content, Machine machine)
        {
            if (machine == null || machine.Input == null) return false;

            for (int i = 0; i < machine.Input.SlotCount; i++)
            {
                var slot = machine.Input.Slot(i);
                if (!slot.IsEmpty && Wants(content, machine, slot.Key) == 0) return true;
            }

            return false;
        }

        static ItemKey KeyOf(ContentDatabase content, ItemAmount amount, string wood, Quality grade,
                             string size = null)
        {
            string id = InSize(content, amount.Item, size);
            var item = content.Item(id);
            var quality = amount.TakesAnyGrade || amount.KeepsGrade ? grade : amount.Quality;

            return new ItemKey(id, item != null && item.HasWood ? wood : null, quality);
        }

        void Work(ContentDatabase content, Machine machine, MachineDef def)
        {
            // A cycle that is waiting to be unloaded blocks the machine, nothing is lost.
            if (machine.Needed > 0 && machine.Progress >= machine.Needed)
            {
                if (!Deliver(content, machine)) return;
            }

            if (machine.Needed == 0 && !Load(content, machine, def)) return;

            // Being set up is work too, it just makes nothing. It runs down before the first
            // tick of the cycle, so a line that keeps changing over stands still a lot.
            if (machine.Setup > 0)
            {
                machine.Setup--;
                machine.Stop = MachineStop.Setup;
                return;
            }

            machine.Stop = MachineStop.Runs;
            machine.Progress++;
            machine.TicksRun += machine.Toll(content);

            if (machine.Progress >= machine.Needed) Deliver(content, machine);
        }

        /// <summary>
        /// Starts a cycle: the first recipe whose parts are in the input, and the wood of those
        /// parts is remembered so the dowel comes out of the same tree.
        /// </summary>
        bool Load(ContentDatabase content, Machine machine, MachineDef def)
        {
            if (def.Recipes.Count == 0)
            {
                machine.Stop = MachineStop.NoRecipe;
                return false;
            }

            string wood;
            Quality grade;
            var recipe = Pick(content, machine, def, out wood, out grade);

            if (recipe == null)
            {
                machine.Stop = MachineStop.NoInput;
                return false;
            }

            // Fine work wants a roof. The parts stay in the box, so carrying the machine back
            // inside starts the cycle that the weather stopped.
            if (machine.Rough && TooFine(content, recipe, grade))
            {
                machine.Stop = MachineStop.Weather;
                return false;
            }

            for (int i = 0; i < recipe.Input.Count; i++)
                machine.Input.Remove(KeyOf(content, recipe.Input[i], wood, grade, machine.SizeId),
                                     Takes(content, recipe, recipe.Input[i], machine.SizeId));

            machine.RecipeId = recipe.Id;
            machine.WoodId = wood;
            machine.Grade = grade;
            machine.Progress = 0;
            machine.Needed = Length(content, recipe, wood, machine);

            bool same = machine.SetRecipe == recipe.Id && machine.SetWood == wood
                        && machine.SetGrade == grade && machine.SetSize == machine.SizeId;

            machine.Setup = same
                ? 0
                : Ticks(def.SetupSeconds * SetupFactor * Upgrades.Guided(content, machine));
            machine.SetRecipe = recipe.Id;
            machine.SetWood = wood;
            machine.SetGrade = grade;
            machine.SetSize = machine.SizeId;
            return true;
        }

        /// <summary>
        /// The recipe this machine could start right now, and out of which wood. Touches
        /// nothing, so the same question can be asked before the gates and again behind them.
        /// </summary>
        RecipeDef Pick(ContentDatabase content, Machine machine, MachineDef def, out string wood,
                       out Quality grade)
        {
            wood = null;
            grade = Quality.None;

            for (int r = 0; r < def.Recipes.Count; r++)
            {
                var recipe = content.Recipe(def.Recipes[r]);
                if (recipe == null || recipe.MinLevel > def.Level) continue;

                string found;
                Quality held;
                if (!Holds(content, machine.Input, recipe, out found, out held, machine.SizeId,
                           machine.SetWood)) continue;

                wood = found;
                grade = held;
                return recipe;
            }

            return null;
        }

        /// <summary>
        /// Whether the input holds everything for one cycle, all of it out of the same wood.
        /// Mixing two woods in one dowel is not a thing.
        ///
        /// Every wood that lies there is tried, the one the machine is set up for first. Three
        /// blanks of beech in the front slot must not keep a full stack of oak behind it from
        /// being worked.
        /// </summary>
        static bool Holds(ContentDatabase content, Inventory input, RecipeDef recipe, out string wood,
                          out Quality grade, string size = null, string prefer = null)
        {
            wood = null;
            grade = Quality.None;

            string wooden = null;

            for (int i = 0; i < recipe.Input.Count && wooden == null; i++)
            {
                string want = InSize(content, recipe.Input[i].Item, size);
                var item = content.Item(want);
                if (item != null && item.HasWood) wooden = want;
            }

            if (wooden == null) return Complete(content, input, recipe, null, size, out grade);

            if (prefer != null && Complete(content, input, recipe, prefer, size, out grade))
            {
                wood = prefer;
                return true;
            }

            for (int i = 0; i < input.SlotCount; i++)
            {
                var slot = input.Slot(i);
                if (slot.IsEmpty || slot.Key.ItemId != wooden) continue;
                if (!Complete(content, input, recipe, slot.Key.WoodId, size, out grade)) continue;

                wood = slot.Key.WoodId;
                return true;
            }

            grade = Quality.None;
            return false;
        }

        /// <summary>
        /// The same question for one wood. A part that takes any grade decides the grade of the
        /// cycle, and every grade that lies there gets its turn. Scrap counts too, and whoever
        /// wrote the recipe that way asked for it.
        /// </summary>
        static bool Complete(ContentDatabase content, Inventory input, RecipeDef recipe, string wood,
                             string size, out Quality grade)
        {
            grade = Quality.None;

            string open = null;

            for (int i = 0; i < recipe.Input.Count && open == null; i++)
                if (recipe.Input[i].TakesAnyGrade) open = InSize(content, recipe.Input[i].Item, size);

            if (open == null) return Every(content, input, recipe, wood, Quality.None, size);

            for (int i = 0; i < input.SlotCount; i++)
            {
                var slot = input.Slot(i);
                if (slot.IsEmpty || slot.Key.ItemId != open) continue;
                if (!Every(content, input, recipe, wood, slot.Key.Quality, size)) continue;

                grade = slot.Key.Quality;
                return true;
            }

            return false;
        }

        static bool Every(ContentDatabase content, Inventory input, RecipeDef recipe, string wood,
                        Quality grade, string size)
        {
            for (int i = 0; i < recipe.Input.Count; i++)
            {
                var amount = recipe.Input[i];
                var key = KeyOf(content, amount, wood, grade, size);

                if (!input.Has(key, Takes(content, recipe, amount, size))) return false;
            }

            return true;
        }

        /// <summary>
        /// Takes the wood of an unfinished cycle back out and hands it over piece by piece, for
        /// a machine that is about to be sold with a job in it.
        /// </summary>
        public static void Unload(ContentDatabase content, Machine machine, Inventory into)
        {
            var recipe = content != null && machine != null ? content.Recipe(machine.RecipeId) : null;

            if (recipe != null && machine.Needed > 0 && into != null)
                for (int i = 0; i < recipe.Input.Count; i++)
                    into.Add(KeyOf(content, recipe.Input[i], machine.WoodId, machine.Grade, machine.SetSize),
                             Takes(content, recipe, recipe.Input[i], machine.SetSize));

            if (machine == null) return;

            machine.RecipeId = null;
            machine.Needed = 0;
            machine.Progress = 0;
            machine.Setup = 0;
        }

        /// <summary>
        /// Puts the finished parts into the output. False when they do not fit, and then the
        /// cycle stays finished and waits instead of throwing the work away.
        /// </summary>
        bool Deliver(ContentDatabase content, Machine machine)
        {
            var recipe = content.Recipe(machine.RecipeId);
            if (recipe == null)
            {
                machine.Needed = 0;
                machine.Progress = 0;
                return true;
            }

            if (!Fits(content, machine, recipe))
            {
                machine.Stop = MachineStop.OutputFull;
                return false;
            }

            // The size the cycle was started in, not the one on the switch. Somebody who
            // changes the machine over half way through must not get a thick dowel out of the
            // wood for a thin one.
            for (int i = 0; i < recipe.Output.Count; i++)
            {
                var amount = recipe.Output[i];
                var key = KeyOf(content, amount, machine.WoodId, machine.Grade, machine.SetSize);
                var item = content.Item(key.ItemId);

                int made = Gives(content, recipe, amount, machine.SetSize);
                int left = made;
                if (Sucked(item)) left = Dust.Add(key, left);

                if (left > 0) machine.Output.Add(key, left);

                if (Delivered != null && made > 0) Delivered(recipe, key, made);
            }

            machine.RecipeId = null;
            machine.Progress = 0;
            machine.Needed = 0;
            return true;
        }

        /// <summary>
        /// Whether the whole batch fits. Asked before anything is added, so half a batch never
        /// lands in the box.
        /// </summary>
        bool Fits(ContentDatabase content, Machine machine, RecipeDef recipe)
        {
            int free = 0;
            for (int i = 0; i < machine.Output.SlotCount; i++)
                if (machine.Output.Slot(i).IsEmpty) free++;

            int pulled = 0;

            for (int i = 0; i < recipe.Output.Count; i++)
            {
                var amount = recipe.Output[i];
                var key = KeyOf(content, amount, machine.WoodId, machine.Grade, machine.SetSize);
                var item = content.Item(key.ItemId);

                int made = Gives(content, recipe, amount, machine.SetSize);
                int room = 0;
                int stack = item != null && item.StackSize > 0 ? item.StackSize : 1;

                // What the extraction pulls away needs no slot here, as long as there is room
                // at the other end. Two by-products in one recipe share that room, so the
                // second one does not count the same space again.
                if (Sucked(item))
                {
                    int away = Dust.RoomFor(key) - pulled;
                    if (away >= made)
                    {
                        pulled += made;
                        continue;
                    }
                }

                for (int s = 0; s < machine.Output.SlotCount; s++)
                {
                    var slot = machine.Output.Slot(s);
                    if (slot.IsEmpty || !slot.Key.Equals(key)) continue;
                    room += stack - slot.Count;
                }

                if (room >= made) continue;

                int boxes = (made - room + stack - 1) / stack;
                if (boxes > free) return false;
                free -= boxes;
            }

            return true;
        }

        /// <summary>
        /// How long one cycle takes, in ticks. Hard wood takes longer, the same way it does in
        /// the hand stations, and the result is whole ticks so nothing drifts.
        /// </summary>
        public static long Length(ContentDatabase content, RecipeDef recipe, string woodId,
                                  Machine machine = null)
        {
            if (recipe == null) return 1;

            float seconds = recipe.Seconds;

            // Hard wood takes longer, the same factor the hand stations use.
            var wood = content != null ? content.Wood(woodId) : null;
            if (wood != null && wood.Hardness > 0f) seconds *= wood.Hardness;

            // And the size. A thick dowel is more wood to take off than a thin one, which is
            // why a works that turns the big sizes needs more lathes for the same count.
            var size = content != null && machine != null ? content.Size(machine.SizeId) : null;
            if (size != null && size.Seconds > 0f)
            {
                seconds *= size.Seconds;
                if (size.Give > 1 && Turns(content, recipe)) seconds *= size.Give;
            }

            // The drive line of this machine alone. Without a machine the question is about the
            // kind and not about a thing standing somewhere, so nothing is divided.
            if (machine != null) seconds /= Upgrades.Pace(content, machine);

            // And the weather. A quarter slower in the open, by the numbers in content.
            if (machine != null && machine.Rough && content != null)
            {
                float pace = content.Outside.Pace;
                if (pace > 0.05f) seconds /= pace;
            }

            long ticks = (long)System.Math.Round(seconds * Machine.SimulationRate);
            return ticks < 1 ? 1 : ticks;
        }
    }
}
