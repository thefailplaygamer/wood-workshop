using System;
using WoodWorkshop.Core.Content;

namespace WoodWorkshop.Core.Minigames
{
    /// <summary>
    /// The turning of one blank into one dowel, as pure numbers.
    ///
    /// The chisel rides at a set depth, like a real tool against the rest. Wood above that line
    /// comes off while the chisel travels, wood below it is never touched. That is what makes a
    /// straight dowel possible at all: set the depth, sweep the length, lower the depth, again.
    ///
    /// The danger is not in moving too much, it is in taking too deep a bite at once. Wood that
    /// stands more than <see cref="MaxBite"/> above the line tears out, and a line pushed below
    /// the lower edge of the band snaps the blank.
    /// </summary>
    public sealed class LatheJob
    {
        /// <summary>Radius per segment, from one end of the blank to the other.</summary>
        public readonly float[] Radius;

        public readonly float Start;
        public readonly float Target;
        /// <summary>Half the width of the band that counts as finished.</summary>
        public readonly float Tolerance;

        /// <summary>Hit this and the blank snaps.</summary>
        public float BreakRadius => Target - Tolerance;
        /// <summary>Evener than this and the dowel comes off smooth enough to skip sanding.</summary>
        public float CleanBand => Tolerance * 0.3f;

        /// <summary>How wide the chisel reaches, as a share of the whole length.</summary>
        public float Reach = 0.13f;
        /// <summary>
        /// How far the chisel may sit below the wood before it tears instead of cuts. Two notches
        /// of the wheel still work, three tear the grain out.
        /// </summary>
        public float MaxBite = 0.11f;
        /// <summary>How far past each end the chisel may travel.</summary>
        public float Overrun => Reach;

        /// <summary>Where the chisel rides. Set by whoever is turning, before every cut.</summary>
        public float Depth;

        public bool Broken { get; private set; }
        public bool Done { get; private set; }
        /// <summary>Segments that were torn by too deep a bite.</summary>
        public int Torn { get; private set; }
        /// <summary>How much wood the last cut really took off. Zero when it only scraped air.</summary>
        public float LastTaken { get; private set; }

        readonly bool[] _torn;

        public LatheJob(int segments = 24, float start = 1f, float target = 0.45f, float tolerance = 0.07f)
        {
            if (segments < 4) segments = 4;
            Radius = new float[segments];
            _torn = new bool[segments];
            for (int i = 0; i < segments; i++) Radius[i] = start;

            Start = start;
            Target = target;
            Tolerance = tolerance;
            Depth = start;
        }

        /// <summary>Lowest the chisel may be pushed. Below the band it breaks the blank.</summary>
        public float DeepestAllowed => Target - Tolerance * 1.5f;

        /// <summary>
        /// Takes the state of the piece from somewhere else. Only a guest uses this, where the
        /// wood on the screen has to follow the wood on the host, not the other way round. A
        /// piece that looked finished or snapped over here is not, as long as the host still has
        /// it in the bench.
        /// </summary>
        public void Overwrite(float depth, float[] radius, int torn)
        {
            if (radius == null) return;

            Depth = depth;
            Torn = torn;

            int count = radius.Length < Radius.Length ? radius.Length : Radius.Length;
            for (int i = 0; i < count; i++) Radius[i] = radius[i];

            Broken = false;
            Done = false;
        }

        /// <summary>
        /// Whether a piece in this state is the one that lies here, down to what a byte on the
        /// wire can tell apart.
        /// </summary>
        public bool Same(float depth, float[] radius, int torn)
        {
            if (radius == null || Torn != torn || Math.Abs(Depth - depth) > 0.001f) return false;

            int count = radius.Length < Radius.Length ? radius.Length : Radius.Length;
            for (int i = 0; i < count; i++)
                if (Math.Abs(Radius[i] - radius[i]) > 0.006f) return false;

            return true;
        }

        public void SetDepth(float depth)
        {
            if (depth < DeepestAllowed) depth = DeepestAllowed;
            if (depth > Start) depth = Start;
            Depth = depth;
        }

        /// <summary>
        /// Moves the chisel to a point along the blank and lets it work there. The amount is how
        /// much the caller's travel, sharpness and wood hardness allow it to take off, and the
        /// depth line caps what it actually takes.
        ///
        /// Position may run past both ends by <see cref="Overrun"/>, because the chisel leaves
        /// the wood there. Without that the ends would get half the bite of the middle.
        /// </summary>
        public void Cut(float position, float amount)
        {
            LastTaken = 0f;
            if (Broken || Done || amount <= 0f) return;

            int count = Radius.Length;
            float span = Reach * count;
            if (span < 1f) span = 1f;
            float centre = Clamp(position, -1f, 2f) * (count - 1);

            int from = (int)Math.Floor(centre - span);
            int to = (int)Math.Ceiling(centre + span);
            if (from < 0) from = 0;
            if (to > count - 1) to = count - 1;

            for (int i = from; i <= to; i++)
            {
                float distance = Math.Abs(i - centre);
                if (distance > span) continue;

                float over = Radius[i] - Depth;
                if (over <= 0f) continue;

                if (over > MaxBite && !_torn[i])
                {
                    _torn[i] = true;
                    Torn++;
                }

                float take = amount * (1f - distance / span);
                if (take > over) take = over;
                Radius[i] -= take;
                LastTaken += take;

                if (Radius[i] <= BreakRadius)
                {
                    Radius[i] = BreakRadius;
                    Broken = true;
                    return;
                }
            }

            Done = IsWithinBand();
        }

        bool IsWithinBand()
        {
            for (int i = 0; i < Radius.Length; i++)
                if (Radius[i] > Target + Tolerance) return false;
            return true;
        }

        /// <summary>How deep the chisel sits below the thickest wood it is about to meet.</summary>
        public float BiteAt(float position)
        {
            int count = Radius.Length;
            float span = Reach * count;
            if (span < 1f) span = 1f;
            float centre = Clamp(position, -1f, 2f) * (count - 1);

            float worst = 0f;
            for (int i = 0; i < count; i++)
            {
                if (Math.Abs(i - centre) > span) continue;
                float over = Radius[i] - Depth;
                if (over > worst) worst = over;
            }
            return worst;
        }

        /// <summary>True when the next pass at this spot would tear the wood.</summary>
        public bool TooDeepAt(float position) => BiteAt(position) > MaxBite;

        /// <summary>Zero at the start, one when the last segment reaches the band.</summary>
        public float Completion
        {
            get
            {
                float needed = Start - (Target + Tolerance);
                if (needed <= 0f) return 1f;

                float total = 0f;
                for (int i = 0; i < Radius.Length; i++)
                {
                    float cut = Start - Radius[i];
                    if (cut > needed) cut = needed;
                    total += cut / needed;
                }
                return total / Radius.Length;
            }
        }

        /// <summary>Difference between the thickest and the thinnest spot.</summary>
        public float Spread
        {
            get
            {
                float low = float.MaxValue;
                float high = float.MinValue;
                for (int i = 0; i < Radius.Length; i++)
                {
                    if (Radius[i] < low) low = Radius[i];
                    if (Radius[i] > high) high = Radius[i];
                }
                return high - low;
            }
        }

        /// <summary>One for dead even, zero once the blank is as lumpy as the band is wide.</summary>
        public float Evenness
        {
            get
            {
                if (Tolerance <= 0f) return 1f;
                return Clamp(1f - Spread / Tolerance, 0f, 1f);
            }
        }

        /// <summary>
        /// Snapped wood is scrap, so is a piece that tore over much of its length. Even work
        /// without tearing comes off smooth enough to skip the sanding step. Everything between
        /// is a plain dowel, the same one a machine turns, and None also says not done yet.
        /// </summary>
        public Quality Result
        {
            get
            {
                if (Broken) return Quality.Scrap;
                if (!Done) return Quality.None;
                if (Torn > Radius.Length / 3) return Quality.Scrap;
                if (Torn > 0) return Quality.None;
                return Spread <= CleanBand ? Quality.Sanded : Quality.None;
            }
        }

        static float Clamp(float v, float low, float high) => v < low ? low : (v > high ? high : v);
    }
}
