using WoodWorkshop.Core.Content;

namespace WoodWorkshop.Core.Production
{
    /// <summary>Why a machine is standing still, in words the interface can show.</summary>
    public enum MachineStop
    {
        Runs = 0,
        NoRecipe = 1,
        NoInput = 2,
        OutputFull = 3,

        /// <summary>A half automatic one. It runs while somebody stands next to it.</summary>
        NoHand = 4,
        NoPower = 5,
        Worn = 6,

        /// <summary>Being set up for another recipe, another wood or another grade.</summary>
        Setup = 7,

        /// <summary>Standing in the open and asked for finer work than the weather allows.</summary>
        Weather = 8,

        /// <summary>Something lies in the input that it has no use for.</summary>
        Wrong = 9
    }

    /// <summary>
    /// A machine standing in the workshop. It knows where it was put down and nothing about how
    /// it is drawn, because the workshop is simulated without Unity.
    ///
    /// There is no grid. The position is where somebody carried it to, which is what the design
    /// asks for: what you built stands where you dragged it.
    /// </summary>
    public sealed class Machine
    {
        public string KindId;

        public float X;
        public float Z;

        /// <summary>
        /// Which floor it stands on: the ground, or the mezzanine above it. Two machines may
        /// share the same spot as long as one of them is upstairs.
        /// </summary>
        public int Level;

        /// <summary>Snapped to quarter turns when two footprints are compared.</summary>
        public float Yaw;

        public Inventory Input;
        public Inventory Output;

        /// <summary>The recipe of the cycle that is running, empty while nothing runs.</summary>
        public string RecipeId;

        /// <summary>The wood of the piece in the machine, so the dowel comes out of the same tree.</summary>
        public string WoodId;

        /// <summary>
        /// The grade of the running cycle, for a recipe that takes any grade and gives it back.
        /// None for everything else, which is almost everything.
        /// </summary>
        public Content.Quality Grade;

        /// <summary>Ticks left of a setup. Nothing is produced while this runs down.</summary>
        public long Setup;

        /// <summary>
        /// A hired hand stands here. Set by the workforce every tick and cleared with the rest,
        /// so somebody who was let go does not keep a machine running.
        /// </summary>
        public bool Helper;

        /// <summary>
        /// What the machine stands set up for: the last recipe, wood and grade it really ran.
        /// A cycle that matches all three starts right away, anything else costs the setup
        /// time first.
        /// </summary>
        public string SetRecipe;
        public string SetWood;
        public Content.Quality SetGrade;
        public string SetSize;

        /// <summary>
        /// The dowel size this machine is changed over to, empty for what the recipe itself
        /// says. Setting it is a decision of the player, not of the simulation, and changing it
        /// costs the setup time like any other changeover.
        /// </summary>
        public string SizeId;

        /// <summary>Ticks into the running cycle.</summary>
        public long Progress;

        /// <summary>Ticks this cycle takes, fixed when it starts so a changing bonus cannot stretch it.</summary>
        public long Needed;

        /// <summary>Set by the game while somebody is within reach.</summary>
        public bool Attended;

        /// <summary>
        /// Standing in the open with no roof over it. Worked out from the position every tick,
        /// because a machine that is carried outside is outside from that moment.
        /// </summary>
        public bool Rough;

        /// <summary>
        /// Whether no lamp reaches this spot. Worked out every tick from where it stands, the
        /// same as the weather, and nobody writes it into a save.
        /// </summary>
        public bool Dark;

        /// <summary>The layout of the floor at which roof and light were last looked at.</summary>
        public int Looked = -1;

        /// <summary>Ticks of work since the last service.</summary>
        public long TicksRun;

        /// <summary>
        /// The three upgrade lines, nought to three steps each. What they are worth is read out
        /// of content by Upgrades, which is the only place that knows what a step means.
        /// </summary>
        public int Drive;
        public int Guide;
        public int Store;

        public MachineStop Stop = MachineStop.NoInput;

        public bool Running => Stop == MachineStop.Runs;

        /// <summary>Between zero and one, for a bar.</summary>
        public float Share => Needed > 0 ? (float)Progress / Needed : 0f;

        /// <summary>
        /// How much a tick of work wears this machine, in ticks. Out in the open everything
        /// takes its toll twice as fast, which is the one penalty a service cannot undo.
        /// </summary>
        public long Toll(ContentDatabase content)
        {
            if (!Rough) return 1;

            var open = content != null ? content.Outside : null;
            long toll = open != null ? (long)System.Math.Round(open.Wear) : 2;
            return toll < 1 ? 1 : toll;
        }

        /// <summary>How worn it is, one means it wants a service.</summary>
        public float Wear(MachineDef def) =>
            def == null || def.ServiceHours <= 0f
                ? 0f
                : TicksRun / (def.ServiceHours * 3600f * SimulationRate);

        /// <summary>Ten ticks a second, the same rate as the clock.</summary>
        public const int SimulationRate = 10;

        public bool WantsService(MachineDef def) => Wear(def) >= 1f;

        public void Service() => TicksRun = 0;

        /// <summary>Which way the machine looks, as whole steps. Quarter turns only.</summary>
        public void Facing(out float dx, out float dz)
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

        /// <summary>
        /// Where the goods come out. The front, a hand's width clear of the body, which is
        /// near enough to the middle that the pass still finds the machine from there.
        /// </summary>
        public void Outlet(MachineDef def, out float x, out float z)
        {
            Side(def, 1f, out x, out z);
        }

        /// <summary>Where the goods go in. The back, for the same reasons.</summary>
        public void Inlet(MachineDef def, out float x, out float z)
        {
            Side(def, -1f, out x, out z);
        }

        void Side(MachineDef def, float sign, out float x, out float z)
        {
            float dx, dz;
            Facing(out dx, out dz);

            // Along the way the machine looks, which is its own depth and not the depth of
            // the box it takes up on the floor. Those two are the same thing only at a
            // quarter turn of nought.
            float deep = def != null && def.FootprintZ > 0f ? def.FootprintZ : 1f;
            float away = deep / 2f + 0.25f;

            x = X + dx * away * sign;
            z = Z + dz * away * sign;
        }

        /// <summary>How far a mark may be from the machine and still be its mark.</summary>
        public const float AtThePort = 0.7f;
    }
}
