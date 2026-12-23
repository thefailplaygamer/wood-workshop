namespace WoodWorkshop.Core.World
{
    /// <summary>
    /// The ground the works will one day stand on, bought or not. The world builds rooms from
    /// its own table; this is the same ground seen from the wood, so no patch of trees and no
    /// collection point is ever laid out where a hall goes up twenty hours later.
    /// </summary>
    public static class Plots
    {
        /// <summary>Middle x, middle z, width, depth. In step with the table of the world.</summary>
        public static readonly float[][] All =
        {
            new[] { 0f, 0f, 6.2f, 6.2f },
            new[] { 6.3f, 0f, 6f, 6.2f },
            new[] { 0f, 5.8f, 6.2f, 5f },
            new[] { 6.3f, 6.4f, 6f, 6f },
            new[] { -9.3f, 0f, 12f, 6.2f },
            new[] { 0f, 14.4f, 16f, 10f },
            new[] { 14f, 18.8f, 9f, 9.2f },
            new[] { 8.75f, 16.8f, 1.5f, 4f },
            new[] { 0f, -5.5f, 15f, 5f },
            new[] { 0f, 12.5f, 22f, 8f },
            new[] { 14.5f, 3f, 8f, 22f },

            // The drive. Deliveries come down here, and the first walk of the game goes along it.
            new[] { 0f, -14f, 9.2f, 13f }
        };

        /// <summary>Whether a spot lies on one of them, or closer to one than the margin.</summary>
        public static bool Covers(float x, float z, float margin)
        {
            for (int i = 0; i < All.Length; i++)
            {
                var plot = All[i];

                if (x > plot[0] - plot[2] / 2f - margin && x < plot[0] + plot[2] / 2f + margin &&
                    z > plot[1] - plot[3] / 2f - margin && z < plot[1] + plot[3] / 2f + margin)
                    return true;
            }

            return false;
        }
    }
}
