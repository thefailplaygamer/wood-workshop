using System.Collections.Generic;
using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// Textures made in code. Nothing is downloaded, nothing is drawn by hand in a program
    /// nobody else has, and every surface comes out the same on every machine, because the
    /// noise comes out of a number and not out of chance.
    ///
    /// They are built once on demand and kept. Two hundred and fifty six pixels square is
    /// enough for a surface you look at from two metres away, and it costs a quarter of a
    /// megabyte.
    /// </summary>
    public static class Textures
    {
        public const int Size = 256;

        static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        static Texture2D Keep(string key, Texture2D made)
        {
            made.name = "WW_" + key;
            made.wrapMode = TextureWrapMode.Repeat;
            made.filterMode = FilterMode.Bilinear;
            made.anisoLevel = 4;
            made.Apply(true);

            Cache[key] = made;
            return made;
        }

        static bool Known(string key, out Texture2D found)
        {
            return Cache.TryGetValue(key, out found) && found != null;
        }

        static Texture2D Fresh() => new Texture2D(Size, Size, TextureFormat.RGBA32, true);

        /// <summary>
        /// Wood: rings along one axis, a few darker lines where the grain is close, and a knot
        /// now and then. The colour comes in, so every wood in the content files can have its
        /// own and still look like wood.
        /// </summary>
        public static Texture2D Wood(string key, Color tone, int seed = 7)
        {
            Texture2D found;
            if (Known("wood_" + key, out found)) return found;

            var texture = Fresh();
            var pixels = new Color32[Size * Size];

            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    float v = y / (float)Size;

                    // The grain runs along x. Wide years and narrow years lie beside each
                    // other without a beat, or a table top looks like corrugated iron.
                    float bend = v + (Wave(u, v, 2, 3, seed) - 0.5f) * 0.05f;
                    bend -= Mathf.Floor(bend);
                    float rings = Wave(u, bend, 1, 11, seed + 3) * 0.6f + Wave(u, bend, 2, 37, seed + 4) * 0.4f;

                    float fibre = Wave(u, v, 64, 7, seed + 1) * 0.5f +
                                  Wave(u, v, 160, 18, seed + 2) * 0.25f;

                    float shade = 0.78f + rings * 0.22f + fibre * 0.16f;

                    // One faint knot. It repeats with the texture, so a strong one would turn
                    // every board into a leopard.
                    shade -= Knot(u, v, 0.62f, 0.31f, 0.012f) * 0.3f;

                    pixels[y * Size + x] = Shade(tone, shade);
                }

            texture.SetPixels32(pixels);
            return Keep("wood_" + key, texture);
        }

        /// <summary>
        /// Boards laid side by side: a dark gap every so often, and every board a shade of its
        /// own, which is what makes a wall of boards look built rather than printed.
        /// </summary>
        public static Texture2D Planks(string key, Color tone, int boards = 6)
        {
            Texture2D found;
            if (Known("planks_" + key, out found)) return found;

            var texture = Fresh();
            var pixels = new Color32[Size * Size];

            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    float v = y / (float)Size;

                    float across = v * boards;
                    int board = (int)across;
                    float inBoard = across - board;

                    // Every board a little lighter or darker than its neighbour.
                    float own = 0.9f + Spot(board, 3, 91) * 0.2f;

                    float grain = Wave(u, v, 48, boards * 3, 92) * 0.4f +
                                  Wave(u, v, 128, boards * 6, 93) * 0.2f;

                    float shade = own * (0.88f + grain * 0.22f);

                    // The gap between two boards, and the shadow along it.
                    if (inBoard < 0.035f || inBoard > 0.965f) shade *= 0.45f;
                    else if (inBoard < 0.09f || inBoard > 0.91f) shade *= 0.84f;

                    pixels[y * Size + x] = Shade(tone, shade);
                }

            texture.SetPixels32(pixels);
            return Keep("planks_" + key, texture);
        }

        /// <summary>A conveyor belt: dark rubber with a rib across it every so often.</summary>
        public static Texture2D Tread(Color tone)
        {
            Texture2D found;
            if (Known("tread", out found)) return found;

            var texture = Fresh();
            var pixels = new Color32[Size * Size];

            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    float v = y / (float)Size;

                    float rib = Mathf.Abs(Mathf.Sin(v * 4f * Mathf.PI));
                    float worn = Wave(u, v, 6, 6, 121) * 0.12f + Grain(x, y, 122) * 0.06f;

                    pixels[y * Size + x] = Shade(tone, 0.86f + rib * 0.3f + worn);
                }

            texture.SetPixels32(pixels);
            return Keep("tread", texture);
        }

        /// <summary>
        /// A conveyor belt as a factory floor has them: dark rubber, almost smooth, with a
        /// seam across it now and then and a lighter lane worn down the middle where everything
        /// has travelled. No cleats, because a parcel belt has none.
        /// </summary>
        public static Texture2D Belt(Color tone)
        {
            Texture2D found;
            if (Known("belt", out found)) return found;

            var texture = Fresh();
            var pixels = new Color32[Size * Size];

            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    float v = y / (float)Size;

                    // Two seams across the belt, where the rubber is joined.
                    float along = v * 2f;
                    float seam = Mathf.Abs(along - Mathf.Floor(along) - 0.5f);
                    float joint = seam > 0.47f ? 0.82f : 1f;

                    // The middle is polished by everything that has run over it.
                    float middle = 1f - Mathf.Abs(u - 0.5f) * 2f;
                    float worn = middle * middle * 0.1f;

                    float rough = Grain(x, y, 131) * 0.05f + Wave(u, v, 8, 8, 132) * 0.05f;

                    pixels[y * Size + x] = Shade(tone, (0.9f + worn + rough) * joint);
                }

            texture.SetPixels32(pixels);
            return Keep("belt", texture);
        }

        /// <summary>Wide stripes on cloth, for an awning.</summary>
        public static Texture2D Stripes(Color one, Color two, int count = 6)
        {
            Texture2D found;
            if (Known("stripes", out found)) return found;

            var texture = Fresh();
            var pixels = new Color32[Size * Size];

            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    float v = y / (float)Size;

                    bool first = ((int)(u * count)) % 2 == 0;
                    float weave = (((x / 5) + (y / 5)) % 2 == 0) ? 1.02f : 0.98f;

                    float dirt = Wave(u, v, 8, 8, 111) * 0.1f;

                    pixels[y * Size + x] = Shade(first ? one : two, weave * (0.95f + dirt));
                }

            texture.SetPixels32(pixels);
            return Keep("stripes", texture);
        }

        /// <summary>Gravel in a yard: stones of two sizes and the dust between them.</summary>
        public static Texture2D Gravel(string key, Color tone)
        {
            Texture2D found;
            if (Known("gravel_" + key, out found)) return found;

            var texture = Fresh();
            var pixels = new Color32[Size * Size];

            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    float v = y / (float)Size;

                    float stones = Wave(u, v, 24, 24, 101) * 0.6f + Wave(u, v, 48, 48, 102) * 0.4f;
                    float dust = Grain(x, y, 103) * 0.18f;

                    float shade = 0.72f + stones * 0.5f + dust;
                    if (stones > 0.78f) shade += 0.18f;

                    pixels[y * Size + x] = Shade(tone, shade);
                }

            texture.SetPixels32(pixels);
            return Keep("gravel_" + key, texture);
        }

        /// <summary>Bark: deep vertical grooves, rough and dark.</summary>
        public static Texture2D Bark(Color tone) => Bark("bark", tone);

        /// <summary>The same, in as many shades as the wood needs.</summary>
        public static Texture2D Bark(string key, Color tone)
        {
            Texture2D found;
            if (Known("bark_" + key, out found)) return found;

            var texture = Fresh();
            var pixels = new Color32[Size * Size];

            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    float v = y / (float)Size;

                    float groove = Mathf.Abs(Mathf.Sin((u * 14f + Wave(u, v, 4, 2, 11) * 2f)
                                                       * Mathf.PI));
                    float rough = Wave(u, v, 40, 40, 12) * 0.5f + Wave(u, v, 90, 90, 13) * 0.3f;

                    float shade = 0.55f + groove * 0.4f + rough * 0.25f;

                    pixels[y * Size + x] = Shade(tone, shade);
                }

            texture.SetPixels32(pixels);
            return Keep("bark_" + key, texture);
        }

        /// <summary>
        /// Bark with its own character: how many ridges run around the trunk, how deep they
        /// are, and how strongly they lean into each other. Many shallow ones are a beech, few
        /// deep ones an oak, and crossed ones an ash.
        /// </summary>
        public static Texture2D Bark(string key, Color tone, Color crack, float ridges, float deep,
                                     float crossed)
        {
            Texture2D found;
            if (Known("bark_" + key, out found)) return found;

            var texture = Fresh();
            var pixels = new Color32[Size * Size];

            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    float v = y / (float)Size;

                    float bend = Wave(u, v, 4, 3, 211) * 2f;
                    float one = Mathf.Abs(Mathf.Sin((u * ridges + bend) * Mathf.PI));
                    float two = Mathf.Abs(Mathf.Sin((u * ridges + v * ridges * crossed + bend) * Mathf.PI));
                    float ridge = Mathf.Min(one, crossed > 0f ? two : one);

                    float rough = Wave(u, v, 40, 40, 212) * 0.6f + Wave(u, v, 90, 90, 213) * 0.4f;
                    float open = Mathf.Clamp01((0.45f - ridge) / 0.45f) * deep;

                    var colour = Color.Lerp(tone, crack, open);
                    pixels[y * Size + x] = Shade(colour, 0.84f + rough * 0.32f);
                }

            texture.SetPixels32(pixels);
            return Keep("bark_" + key, texture);
        }

        /// <summary>A birch: white paper with dark dashes lying across the trunk.</summary>
        public static Texture2D BirchBark()
        {
            Texture2D found;
            if (Known("bark_birch", out found)) return found;

            var texture = Fresh();
            var pixels = new Color32[Size * Size];
            var paper = new Color(0.88f, 0.87f, 0.83f);
            var dash = new Color(0.13f, 0.12f, 0.11f);

            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    float v = y / (float)Size;

                    // Wide and flat patches, which is what makes them lie across.
                    float mark = Wave(u, v, 7, 44, 221) * 0.62f + Wave(u, v, 16, 90, 222) * 0.38f;
                    float scar = Wave(u, v, 5, 9, 223);

                    float dark = Mathf.Clamp01((mark - 0.63f) * 9f);
                    if (scar > 0.8f) dark = Mathf.Max(dark, Mathf.Clamp01((scar - 0.8f) * 9f));

                    pixels[y * Size + x] = Shade(Color.Lerp(paper, dash, dark * 0.92f),
                                                 0.94f + Wave(u, v, 30, 30, 224) * 0.1f);
                }

            texture.SetPixels32(pixels);
            return Keep("bark_birch", texture);
        }

        /// <summary>
        /// Concrete: a floor, so it needs the big blotches that a trowel leaves and the fine
        /// grit on top, and a crack or two to break the flatness.
        /// </summary>
        public static Texture2D Concrete(string key, Color tone)
        {
            Texture2D found;
            if (Known("concrete_" + key, out found)) return found;

            var texture = Fresh();
            var pixels = new Color32[Size * Size];

            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    float v = y / (float)Size;

                    float blotch = Wave(u, v, 4, 4, 21) * 0.6f + Wave(u, v, 11, 11, 22) * 0.3f;
                    float grit = Grain(x, y, 23) * 0.12f;

                    float shade = 0.9f + (blotch - 0.45f) * 0.3f + grit * 1.6f;

                    // Stones in the mix, and the joints the slab was poured in.
                    float stone = Wave(u, v, 30, 30, 25);
                    if (stone > 0.8f) shade += (stone - 0.8f) * 0.35f;

                    float jointU = Mathf.Abs(u - 0.5f);
                    float jointV = Mathf.Abs(v - 0.5f);
                    if (jointU < 0.004f || jointV < 0.004f) shade *= 0.8f;

                    pixels[y * Size + x] = Shade(tone, shade);
                }

            texture.SetPixels32(pixels);
            return Keep("concrete_" + key, texture);
        }

        /// <summary>Plaster on a wall: fine, almost even, with a trowel's sweep in it.</summary>
        public static Texture2D Plaster(string key, Color tone)
        {
            Texture2D found;
            if (Known("plaster_" + key, out found)) return found;

            var texture = Fresh();
            var pixels = new Color32[Size * Size];

            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    float v = y / (float)Size;

                    float sweep = Wave(u, v, 3, 9, 31) * 0.5f;
                    float fine = Grain(x, y, 32) * 0.08f + Wave(u, v, 50, 50, 33) * 0.1f;

                    pixels[y * Size + x] = Shade(tone, 0.94f + (sweep - 0.25f) * 0.1f + fine);
                }

            texture.SetPixels32(pixels);
            return Keep("plaster_" + key, texture);
        }

        /// <summary>Grass seen from above: tufts, bare patches, and a few darker clumps.</summary>
        public static Texture2D Grass(string key, Color tone)
        {
            Texture2D found;
            if (Known("grass_" + key, out found)) return found;

            var texture = Fresh();
            var pixels = new Color32[Size * Size];

            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    float v = y / (float)Size;

                    float meadow = Wave(u, v, 3, 3, 40) * 0.34f;
                    float clump = Wave(u, v, 6, 6, 41) * 0.3f + Wave(u, v, 13, 13, 42) * 0.18f;
                    float blade = Grain(x, y, 43) * 0.18f;

                    // Quiet on purpose. The picture repeats every two metres, and from the
                    // roof anything that stands out in it turns the meadow into a chessboard.
                    float shade = 0.86f + (meadow + clump) * 0.12f + blade * 1.2f;
                    var colour = Shade(tone, shade);

                    pixels[y * Size + x] = colour;
                }

            texture.SetPixels32(pixels);
            return Keep("grass_" + key, texture);
        }

        /// <summary>Brushed metal: fine streaks one way, a dull shine, nothing shiny.</summary>
        public static Texture2D Metal(string key, Color tone)
        {
            Texture2D found;
            if (Known("metal_" + key, out found)) return found;

            var texture = Fresh();
            var pixels = new Color32[Size * Size];

            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    float v = y / (float)Size;

                    float streak = Wave(u, v, 200, 2, 51) * 0.5f + Wave(u, v, 600, 3, 52) * 0.2f;
                    float stain = Wave(u, v, 5, 5, 53) * 0.2f;

                    pixels[y * Size + x] = Shade(tone, 0.9f + (streak - 0.35f) * 0.18f + stain * 0.1f);
                }

            texture.SetPixels32(pixels);
            return Keep("metal_" + key, texture);
        }

        /// <summary>Cloth: a weave, which only has to be felt rather than seen.</summary>
        public static Texture2D Cloth(string key, Color tone)
        {
            Texture2D found;
            if (Known("cloth_" + key, out found)) return found;

            var texture = Fresh();
            var pixels = new Color32[Size * Size];

            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float warp = (x % 8) < 4 ? 1.03f : 0.97f;
                    float weft = (y % 8) < 4 ? 1.02f : 0.98f;
                    float fuzz = Grain(x, y, 61) * 0.06f;

                    pixels[y * Size + x] = Shade(tone, warp * weft + fuzz - 0.03f);
                }

            texture.SetPixels32(pixels);
            return Keep("cloth_" + key, texture);
        }

        /// <summary>Corrugated sheet for a roof: ridges, rust in the low spots.</summary>
        public static Texture2D Sheet(string key, Color tone)
        {
            Texture2D found;
            if (Known("sheet_" + key, out found)) return found;

            var texture = Fresh();
            var pixels = new Color32[Size * Size];

            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    float v = y / (float)Size;

                    float ridge = Mathf.Sin(u * 16f * Mathf.PI) * 0.5f + 0.5f;
                    float rust = Wave(u, v, 5, 5, 71) * 0.6f + Wave(u, v, 13, 13, 72) * 0.4f;
                    float dirt = Wave(u, v, 3, 3, 73);

                    var colour = Shade(tone, 0.8f + ridge * 0.26f - dirt * 0.08f);

                    // Rust creeps along the seams, in streaks and not in ticks.
                    if (rust > 0.88f)
                    {
                        float strength = (rust - 0.88f) / 0.12f * 0.35f;
                        colour = Shade(Color.Lerp(tone, new Color(0.5f, 0.32f, 0.2f), strength),
                                       0.82f + ridge * 0.24f);
                    }

                    pixels[y * Size + x] = colour;
                }

            texture.SetPixels32(pixels);
            return Keep("sheet_" + key, texture);
        }

        /// <summary>Leaves in a mass: light and dark patches, no single leaf.</summary>
        public static Texture2D Leaves(string key, Color tone)
        {
            Texture2D found;
            if (Known("leaves_" + key, out found)) return found;

            var texture = Fresh();
            var pixels = new Color32[Size * Size];

            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    float v = y / (float)Size;

                    float mass = Wave(u, v, 12, 12, 81) * 0.5f + Wave(u, v, 28, 28, 82) * 0.4f;
                    float speck = Grain(x, y, 83) * 0.2f;

                    pixels[y * Size + x] = Shade(tone, 0.68f + mass * 0.6f + speck * 0.2f);
                }

            texture.SetPixels32(pixels);
            return Keep("leaves_" + key, texture);
        }

        // ---- the small maths underneath ---------------------------------------------

        static Color32 Shade(Color tone, float shade)
        {
            if (shade < 0f) shade = 0f;
            if (shade > 1.6f) shade = 1.6f;

            return new Color32((byte)(Mathf.Clamp01(tone.r * shade) * 255f),
                               (byte)(Mathf.Clamp01(tone.g * shade) * 255f),
                               (byte)(Mathf.Clamp01(tone.b * shade) * 255f),
                               255);
        }

        /// <summary>A dark round patch that fades out, for a knot in a board.</summary>
        static float Knot(float u, float v, float atU, float atV, float size)
        {
            float du = u - atU;
            float dv = v - atV;
            float away = du * du + dv * dv;

            if (away > size) return 0f;

            return 1f - away / size;
        }

        /// <summary>
        /// Smooth noise between zero and one that meets itself at the edge. The lattice wraps
        /// at the given count of cells, so a texture can be laid next to itself without a seam,
        /// which is the whole reason the frequencies here are whole numbers.
        /// </summary>
        static float Wave(float u, float v, int acrossX, int acrossY, int seed)
        {
            if (acrossX < 1) acrossX = 1;
            if (acrossY < 1) acrossY = 1;

            float x = u * acrossX;
            float y = v * acrossY;

            int x0 = Mathf.FloorToInt(x);
            int y0 = Mathf.FloorToInt(y);

            float fx = x - x0;
            float fy = y - y0;

            // Smoothstep, so the grid does not show as a lattice.
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);

            int x1 = (x0 + 1) % acrossX;
            int y1 = (y0 + 1) % acrossY;
            x0 %= acrossX;
            y0 %= acrossY;

            float a = Spot(x0, y0, seed);
            float b = Spot(x1, y0, seed);
            float c = Spot(x0, y1, seed);
            float d = Spot(x1, y1, seed);

            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        /// <summary>Grit: a value per pixel, no smoothing.</summary>
        static float Grain(int x, int y, int seed) => Spot(x, y, seed);

        static float Spot(int x, int y, int seed)
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);

            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;

            return (h & 0xffffff) / (float)0xffffff;
        }
    }
}
