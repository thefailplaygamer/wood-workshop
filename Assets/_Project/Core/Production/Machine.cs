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
        Setup = 7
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

        /// <summary>Ticks into the running cycle.</summary>
        public long Progress;

        /// <summary>Ticks this cycle takes, fixed when it starts so a changing bonus cannot stretch it.</summary>
        public long Needed;

        /// <summary>Set by the game while somebody is within reach.</summary>
        public bool Attended;

        /// <summary>Ticks of work since the last service.</summary>
        public long TicksRun;

        public MachineStop Stop = MachineStop.NoInput;

        public bool Running => Stop == MachineStop.Runs;

        /// <summary>Between zero and one, for a bar.</summary>
        public float Share => Needed > 0 ? (float)Progress / Needed : 0f;

        /// <summary>How worn it is, one means it wants a service.</summary>
        public float Wear(MachineDef def) =>
            def == null || def.ServiceHours <= 0f
                ? 0f
                : TicksRun / (def.ServiceHours * 3600f * SimulationRate);

        /// <summary>Ten ticks a second, the same rate as the clock.</summary>
        public const int SimulationRate = 10;

        public bool WantsService(MachineDef def) => Wear(def) >= 1f;

        public void Service() => TicksRun = 0;
    }
}
