using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;

namespace WoodWorkshop.Core.Production
{
    /// <summary>
    /// The three lines a single machine is upgraded along. Throughput comes from putting a
    /// second machine next to the first, so these lines are what you buy when the floor is
    /// full: they cost more than they give and they take no room.
    ///
    /// The steps belong to the machine. Carrying it somewhere else takes them along, selling it
    /// loses them, and nothing here is ever company wide.
    /// </summary>
    public static class Upgrades
    {
        public const string Drive = "drive";
        public const string Guide = "guide";

        /// <summary>
        /// The steel that carries the mezzanine. Named here because the core has to know
        /// whether there is a floor up there before it lets a machine stand on it.
        /// </summary>
        public const string Deck = "steel_deck";
        public const string Store = "store";

        public static readonly string[] Lines = { Drive, Guide, Store };

        /// <summary>
        /// Hand work is not upgraded. How fast a sawhorse cuts is how fast the player saws, and
        /// a better bearing in a sawhorse would be a lie.
        /// </summary>
        public static bool Takes(MachineDef def) =>
            def != null && def.Level != AutomationLevel.Hand && def.PriceCents > 0;

        /// <summary>How many steps this line has at all.</summary>
        public static int Top(ContentDatabase content, string line)
        {
            var def = content != null ? content.MachineLine(line) : null;
            return def != null && def.Steps > 0 ? def.Steps : 0;
        }

        /// <summary>Which step this machine stands on, in this line.</summary>
        public static int StepOf(Machine machine, string line)
        {
            if (machine == null) return 0;

            switch (line)
            {
                case Drive: return machine.Drive;
                case Guide: return machine.Guide;
                case Store: return machine.Store;
                default: return 0;
            }
        }

        static void Put(Machine machine, string line, int step)
        {
            switch (line)
            {
                case Drive: machine.Drive = step; break;
                case Guide: machine.Guide = step; break;
                case Store: machine.Store = step; break;
            }
        }

        static float Per(ContentDatabase content, string line)
        {
            var def = content != null ? content.MachineLine(line) : null;
            return def != null ? def.PerStep : 0f;
        }

        /// <summary>
        /// What the next step of this line costs, in cents. Nought when the line is already at
        /// the top, when the machine takes no upgrades, or when there is no such line.
        /// </summary>
        public static long Price(ContentDatabase content, MachineDef def, Machine machine, string line)
        {
            var kind = content != null ? content.MachineLine(line) : null;
            if (kind == null || !Takes(def)) return 0;

            int next = StepOf(machine, line) + 1;
            if (next > kind.Steps) return 0;

            double cents = def.PriceCents * (double)kind.PriceShare;
            for (int i = 1; i < next; i++) cents *= kind.PriceRise;

            long rounded = (long)System.Math.Round(cents);
            return rounded < 1 ? 1 : rounded;
        }

        /// <summary>
        /// Takes the money and raises the line by one. False when the money is short, the line
        /// is at the top, or this machine is not the kind that gets upgraded.
        /// </summary>
        public static bool Buy(CompanyState company, ContentDatabase content, Machine machine,
                               string line, out string note)
        {
            note = null;

            if (company == null || machine == null)
            {
                note = "line.nothing";
                return false;
            }

            var def = content != null ? content.Machine(machine.KindId) : null;
            if (!Takes(def))
            {
                note = "line.nothand";
                return false;
            }

            long price = Price(content, def, machine, line);
            if (price <= 0)
            {
                note = "line.top";
                return false;
            }

            if (!company.Wallet.TrySpend(new Money(price)))
            {
                note = "line.poor";
                return false;
            }

            Put(machine, line, StepOf(machine, line) + 1);
            Fit(content, def, machine);
            return true;
        }

        /// <summary>How much faster this machine runs. One is how it left the factory.</summary>
        public static float Pace(ContentDatabase content, Machine machine)
        {
            float pace = 1f + StepOf(machine, Drive) * Per(content, Drive);
            return pace < 0.1f ? 0.1f : pace;
        }

        /// <summary>
        /// What is left of the changeover time, and of the chance a hand spoils something on the
        /// way in. One is untouched, nought would be perfect, and the line never reaches nought.
        /// </summary>
        public static float Guided(ContentDatabase content, Machine machine)
        {
            float left = 1f - StepOf(machine, Guide) * Per(content, Guide);
            if (left < 0.1f) left = 0.1f;
            return left > 1f ? 1f : left;
        }

        /// <summary>How many slots this machine has on one side, storage line counted in.</summary>
        public static int Slots(ContentDatabase content, MachineDef def, Machine machine, bool output)
        {
            if (def == null) return 1;

            int plain = output ? def.OutputSlots : def.InputSlots;
            if (plain < 1) plain = 1;

            int more = (int)System.Math.Round(StepOf(machine, Store) * Per(content, Store));
            return more > 0 ? plain + more : plain;
        }

        /// <summary>
        /// Widens the two boxes to what the storage line has bought. Called after a purchase and
        /// after a save is read, because an older save has the steps but not the room.
        /// </summary>
        public static void Fit(ContentDatabase content, MachineDef def, Machine machine)
        {
            if (machine == null || def == null) return;

            if (machine.Input != null) machine.Input.Grow(Slots(content, def, machine, false));
            if (machine.Output != null) machine.Output.Grow(Slots(content, def, machine, true));
        }
    }
}
