using System;
using WoodWorkshop.Core.Content;

namespace WoodWorkshop.Core.Minigames
{
    /// <summary>
    /// The turning of one blank into one dowel, as pure numbers. The blank is a row of segments
    /// along its length, each with a radius. Cutting removes material around the chisel, and the
    /// chisel only removes while it moves, which is what makes a fast even sweep the right move.
    ///
    /// Lives in Core so the rules can be tested and tuned without Unity. The view only feeds in
    /// where the chisel is and how far it travelled.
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
        /// <summary>A blank this even comes off the lathe already smooth.</summary>
        public float CleanBand => Tolerance * 0.15f;

        /// <summary>Lumpier than this and the dowel is only good for the offcut bin.</summary>
        public float RoughBand => Tolerance * 0.75f;

        /// <summary>How wide the chisel reaches, as a share of the whole length.</summary>
        public float Reach = 0.13f;

        /// <summary>
        /// How much harder the chisel bites into a spot that stands higher than its neighbours.
        /// A real tool rides at a set depth and shaves the high spots first, which is what lets
        /// a lumpy blank be worked back into a straight one.
        /// </summary>
        public float Levelling = 1.2f;

        public bool Broken { get; private set; }
        public bool Done { get; private set; }
        public float Travelled { get; private set; }

        public LatheJob(int segments = 24, float start = 1f, float target = 0.45f, float tolerance = 0.07f)
        {
            if (segments < 4) segments = 4;
            Radius = new float[segments];
            for (int i = 0; i < segments; i++) Radius[i] = start;
            Start = start;
            Target = target;
            Tolerance = tolerance;
        }

        /// <summary>
        /// Moves the chisel to a point along the blank and removes material there. The amount is
        /// what the caller computed from travel speed, sharpness and wood hardness.
        ///
        /// Position may run past both ends by <see cref="Reach"/>, because the chisel leaves the
        /// wood there. Without that the ends would get half the bite of the middle and an even
        /// sweep could never come out even.
        /// </summary>
        public void Cut(float position, float amount)
        {
            if (Broken || Done || amount <= 0f) return;

            Travelled += amount;

            int count = Radius.Length;
            float span = Reach * count;
            if (span < 1f) span = 1f;
            float centre = Clamp(position, -1f, 2f) * (count - 1);

            int from = (int)Math.Floor(centre - span);
            int to = (int)Math.Ceiling(centre + span);
            if (from < 0) from = 0;
            if (to > count - 1) to = count - 1;

            float weightSum = 0f;
            float radiusSum = 0f;
            for (int i = from; i <= to; i++)
            {
                float distance = Math.Abs(i - centre);
                if (distance > span) continue;
                float w = 1f - distance / span;
                weightSum += w;
                radiusSum += w * Radius[i];
            }
            if (weightSum <= 0f) return;
            float mean = radiusSum / weightSum;

            for (int i = from; i <= to; i++)
            {
                float distance = Math.Abs(i - centre);
                if (distance > span) continue;

                float bias = 1f + Levelling * (Radius[i] - mean) / Tolerance;
                bias = Clamp(bias, 0.25f, 1.9f);
                Radius[i] -= amount * (1f - distance / span) * bias;

                if (Radius[i] < BreakRadius)
                {
                    Radius[i] = BreakRadius;
                    Broken = true;
                    return;
                }
            }

            Done = IsWithinBand();
        }

        /// <summary>How far past each end the chisel may travel, in the same units as position.</summary>
        public float Overrun => Reach;

        bool IsWithinBand()
        {
            for (int i = 0; i < Radius.Length; i++)
                if (Radius[i] > Target + Tolerance) return false;
            return true;
        }

        /// <summary>Zero at the start, one when the last segment reaches the band.</summary>
        public float Completion
        {
            get
            {
                float total = 0f;
                float needed = Start - (Target + Tolerance);
                if (needed <= 0f) return 1f;

                for (int i = 0; i < Radius.Length; i++)
                {
                    float cut = Start - Radius[i];
                    if (cut > needed) cut = needed;
                    total += cut / needed;
                }
                return total / Radius.Length;
            }
        }

        /// <summary>
        /// Difference between the thickest and the thinnest spot. The work ends the moment the
        /// last segment reaches the band, so what separates a good dowel from a lumpy one is
        /// evenness, not how close the whole thing sits to the target number.
        /// </summary>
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
                float value = 1f - Spread / Tolerance;
                return value < 0f ? 0f : (value > 1f ? 1f : value);
            }
        }

        /// <summary>
        /// Broken blanks are scrap. An even piece comes off the lathe smooth enough to skip the
        /// sanding step, which is the reward for a steady hand.
        /// </summary>
        public Quality Result
        {
            get
            {
                if (Broken) return Quality.Scrap;
                if (!Done) return Quality.None;
                if (Spread <= CleanBand) return Quality.Sanded;
                return Spread <= RoughBand ? Quality.Raw : Quality.Scrap;
            }
        }

        static float Clamp(float v, float low, float high) => v < low ? low : (v > high ? high : v);
    }
}
