using System.Collections.Generic;
using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// Every surface in the workshop, built in code. The colour says what a thing is, the
    /// texture out of <see cref="Textures"/> says what it is made of, and the tiling is set per
    /// object so a six metre floor does not wear one stretched picture.
    ///
    /// Materials are shared. What differs per object is only the tiling, and that travels in a
    /// property block on the renderer, which is cheap and needs no second material.
    /// </summary>
    public static class Materials
    {
        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        static Shader _lit;

        static Shader Lit
        {
            get
            {
                if (_lit != null) return _lit;

                // Nothing in a build references a shader, because the world is built from code,
                // and Unity throws out what nobody references. One material asset holds the
                // shader in the build, and it is read here so the dependency is in plain sight.
                var anchor = Resources.Load<Material>("lit_vorlage");
                if (anchor != null) _lit = anchor.shader;

                if (_lit == null) _lit = Shader.Find("Universal Render Pipeline/Lit");
                if (_lit == null) _lit = Shader.Find("Standard");

                if (_lit == null) Debug.LogError("[Materials] Kein Shader, die Werkstatt bleibt grau");
                return _lit;
            }
        }

        public static Material Flat(string key, Color color, float smoothness = 0.1f, float metallic = 0f)
        {
            Material m;
            if (Cache.TryGetValue(key, out m) && m != null) return m;

            m = new Material(Lit) { name = "WW_" + key };
            m.SetColor("_BaseColor", color);
            m.color = color;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            Cache[key] = m;
            return m;
        }

        /// <summary>
        /// A material with a texture on it. Same cache as the flat ones, so asking twice gives
        /// the same material and not a second copy.
        /// </summary>
        public static Material Painted(string key, Texture2D texture, Color color,
                                       float smoothness = 0.1f, float metallic = 0f)
        {
            Material m;
            if (Cache.TryGetValue(key, out m) && m != null) return m;

            m = new Material(Lit) { name = "WW_" + key };

            // The texture already carries the colour, so the tint stays white: multiplying both
            // would make everything twice as dark as it was drawn.
            m.SetColor("_BaseColor", Color.white);
            m.color = Color.white;

            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", texture);
            m.mainTexture = texture;

            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);

            Cache[key] = m;
            return m;
        }

        /// <summary>
        /// Says how often the texture repeats on this one object, out of how big it is. The two
        /// largest sides decide it, because that is what a cube shows most of.
        /// </summary>
        public static void Tile(GameObject thing, Vector3 size, float perMetre = 1f)
        {
            if (thing == null) return;

            var renderer = thing.GetComponent<Renderer>();
            if (renderer == null) return;

            float x = Mathf.Abs(size.x);
            float y = Mathf.Abs(size.y);
            float z = Mathf.Abs(size.z);

            // Drop the smallest of the three: the thin side of a board shows almost nothing.
            float smallest = Mathf.Min(x, Mathf.Min(y, z));
            float first, second;

            if (smallest == z) { first = x; second = y; }
            else if (smallest == y) { first = x; second = z; }
            else { first = z; second = y; }

            float u = Mathf.Max(0.35f, first * perMetre);
            float v = Mathf.Max(0.35f, second * perMetre);

            var block = new MaterialPropertyBlock();
            block.SetVector("_BaseMap_ST", new Vector4(u, v, 0f, 0f));
            block.SetVector("_MainTex_ST", new Vector4(u, v, 0f, 0f));
            renderer.SetPropertyBlock(block);
        }

        /// <summary>One wood out of the content files, with grain in its own colour.</summary>
        public static Material FromHex(string key, string hex)
        {
            Color color;
            if (!ColorUtility.TryParseHtmlString(hex, out color)) color = new Color(0.78f, 0.63f, 0.41f);

            return Painted("hexwood_" + key, Textures.Wood(key, color, Seed(key)), color, 0.18f);
        }

        /// <summary>A colour out of the content on woven cloth, for whatever is worn.</summary>
        public static Material Woven(string key, string hex)
        {
            Color color;
            if (!ColorUtility.TryParseHtmlString(hex, out color)) color = Color.gray;

            return Painted("woven_" + key, Textures.Cloth("woven_" + key, color), Color.white, 0.05f);
        }

        /// <summary>A colour out of the content and nothing on it: skin, hair, a hard hat.</summary>
        public static Material Plain(string key, string hex)
        {
            Color color;
            if (!ColorUtility.TryParseHtmlString(hex, out color)) color = Color.gray;

            return Flat("plain_" + key, color, 0.12f);
        }

        /// <summary>A number out of a name, so every wood gets its own grain and keeps it.</summary>
        static int Seed(string key)
        {
            int seed = 17;
            for (int i = 0; i < key.Length; i++) seed = seed * 31 + key[i];

            return seed & 0xfff;
        }

        public static Material Concrete =>
            Painted("concrete", Textures.Concrete("hall", new Color(0.55f, 0.54f, 0.52f)), Color.white, 0.06f);

        /// <summary>The slab in the yard: the same concrete, darker and dirtier for standing
        /// out in the rain.</summary>
        public static Material Weathered =>
            Painted("weathered", Textures.Concrete("yard", new Color(0.47f, 0.46f, 0.43f)), Color.white, 0.04f);

        public static Material Plaster =>
            Painted("plaster", Textures.Plaster("wall", new Color(0.85f, 0.83f, 0.77f)), Color.white, 0.05f);

        public static Material Grass =>
            Painted("grass", Textures.Grass("meadow", new Color(0.36f, 0.48f, 0.23f)), Color.white, 0.03f);

        public static Material Metal =>
            Painted("metal", Textures.Metal("steel", new Color(0.58f, 0.60f, 0.63f)), Color.white, 0.55f, 0.85f);

        /// <summary>Corrugated sheet, for a roof and for anything out in the weather.</summary>
        public static Material Sheet =>
            Painted("sheet", Textures.Sheet("roof", new Color(0.56f, 0.58f, 0.60f)), Color.white, 0.4f, 0.6f);

        public static Material Wood =>
            Painted("wood", Textures.Wood("pine", new Color(0.80f, 0.62f, 0.38f), 7), Color.white, 0.2f);

        public static Material DarkWood =>
            Painted("darkwood", Textures.Wood("dark", new Color(0.47f, 0.32f, 0.19f), 23), Color.white, 0.2f);

        public static Material Bark =>
            Painted("bark", Textures.Bark(new Color(0.42f, 0.33f, 0.25f)), Color.white, 0.05f);

        public static Material Leaves =>
            Painted("leaves", Textures.Leaves("broad", new Color(0.26f, 0.40f, 0.19f)), Color.white, 0.05f);

        /// <summary>Needles are darker and bluer than leaves, which is most of what tells a
        /// fir from a beech at fifty metres.</summary>
        public static Material Needles =>
            Painted("needles", Textures.Leaves("fir", new Color(0.21f, 0.35f, 0.22f)), Color.white, 0.05f);

        /// <summary>
        /// Foliage in one of a handful of shades. A wood where every crown is the same green
        /// reads as wallpaper, and five shades are enough to break that up while still being
        /// five materials and not five hundred.
        /// </summary>
        public static Material Foliage(bool fir, int which)
        {
            int step = ((which % Shades) + Shades) % Shades;

            var tone = fir
                       ? new Color(0.17f + step * 0.022f, 0.30f + step * 0.030f, 0.20f + step * 0.014f)
                       : new Color(0.21f + step * 0.030f, 0.35f + step * 0.034f, 0.15f + step * 0.020f);

            string key = (fir ? "fir" : "broad") + step;
            return Painted("leaves_" + key, Textures.Leaves(key, tone), Color.white, 0.05f);
        }

        /// <summary>How many shades of green there are.</summary>
        public const int Shades = 5;

        /// <summary>
        /// Bark in one of a few shades, same reason. A birch beside a spruce beside an oak is
        /// three different browns, not one.
        /// </summary>
        public static Material BarkOf(int which)
        {
            int step = ((which % Shades) + Shades) % Shades;

            var tone = new Color(0.34f + step * 0.045f, 0.26f + step * 0.030f, 0.19f + step * 0.020f);
            return Painted("bark_" + step, Textures.Bark("bark" + step, tone), tone, 0.08f);
        }

        /// <summary>
        /// The bark of one kind of wood. Close up this is what says which tree it is: white
        /// with dashes is a birch, red a pine, smooth and grey a beech.
        /// </summary>
        public static Material BarkFor(string wood)
        {
            string key = "bark_of_" + wood;

            switch (wood)
            {
                case "spruce":
                    return Painted(key, Textures.Bark(key, new Color(0.40f, 0.28f, 0.21f),
                                   new Color(0.21f, 0.14f, 0.10f), 16f, 0.7f, 0.6f), Color.white, 0.05f);
                case "pine":
                    return Painted(key, Textures.Bark(key, new Color(0.74f, 0.41f, 0.22f),
                                   new Color(0.36f, 0.19f, 0.12f), 7f, 0.85f, 0.9f), Color.white, 0.05f);
                case "birch":
                    return Painted(key, Textures.BirchBark(), Color.white, 0.12f);
                case "beech":
                    return Painted(key, Textures.Bark(key, new Color(0.62f, 0.62f, 0.60f),
                                   new Color(0.50f, 0.50f, 0.48f), 5f, 0.35f, 0f), Color.white, 0.1f);
                case "oak":
                    return Painted(key, Textures.Bark(key, new Color(0.37f, 0.31f, 0.25f),
                                   new Color(0.12f, 0.10f, 0.08f), 9f, 1f, 0f), Color.white, 0.04f);
                case "ash":
                    return Painted(key, Textures.Bark(key, new Color(0.60f, 0.58f, 0.46f),
                                   new Color(0.32f, 0.31f, 0.24f), 11f, 0.85f, 1f), Color.white, 0.05f);
                case "walnut":
                    return Painted(key, Textures.Bark(key, new Color(0.27f, 0.21f, 0.18f),
                                   new Color(0.09f, 0.07f, 0.06f), 8f, 0.9f, 0.4f), Color.white, 0.05f);
                case "teak":
                    return Painted(key, Textures.Bark(key, new Color(0.69f, 0.56f, 0.40f),
                                   new Color(0.48f, 0.37f, 0.25f), 20f, 0.6f, 0f), Color.white, 0.06f);
                default:
                    return Bark;
            }
        }

        /// <summary>
        /// The leaves of one kind of wood, in a few shades around the colour that kind has.
        /// From across the yard this and the shape of the crown are all there is to go by.
        /// </summary>
        public static Material LeavesFor(string wood, int which)
        {
            Color tone;
            switch (wood)
            {
                case "spruce": tone = new Color(0.17f, 0.36f, 0.26f); break;
                case "pine": tone = new Color(0.30f, 0.43f, 0.30f); break;
                case "birch": tone = new Color(0.58f, 0.68f, 0.24f); break;
                case "beech": tone = new Color(0.28f, 0.52f, 0.19f); break;
                case "oak": tone = new Color(0.27f, 0.35f, 0.13f); break;
                case "ash": tone = new Color(0.34f, 0.55f, 0.36f); break;
                case "walnut": tone = new Color(0.47f, 0.50f, 0.15f); break;
                case "teak": tone = new Color(0.55f, 0.36f, 0.15f); break;
                default: return Foliage(false, which);
            }

            int step = ((which % 3) + 3) % 3;
            tone *= 0.9f + step * 0.1f;

            string key = "of_" + wood + step;
            return Painted("leaves_" + key, Textures.Leaves(key, tone), Color.white, 0.05f);
        }

        public static Material Planks =>
            Painted("planks", Textures.Planks("wall", new Color(0.66f, 0.48f, 0.30f)), Color.white, 0.12f);

        /// <summary>
        /// The bench top: beech, glued up out of a few strips the way a worktop is, and
        /// lighter than the frame under it so the working surface is what you see first.
        /// </summary>
        public static Material Worktop =>
            Painted("worktop", Textures.Planks("bench", new Color(0.82f, 0.64f, 0.40f), 4),
                    Color.white, 0.26f);

        public static Material Floorboards =>
            Painted("floorboards", Textures.Planks("floor", new Color(0.72f, 0.54f, 0.33f), 8),
                    Color.white, 0.18f);

        /// <summary>The belt itself: dark rubber, nearly smooth, worn down the middle.</summary>
        public static Material Rubber =>
            Painted("rubber", Textures.Belt(new Color(0.17f, 0.17f, 0.19f)), Color.white, 0.22f);

        /// <summary>The frame under the belt: painted steel, a shade lighter than the rubber.</summary>
        public static Material BeltFrame =>
            Painted("beltframe", Textures.Metal("beltframe", new Color(0.38f, 0.40f, 0.43f)),
                    Color.white, 0.35f, 0.6f);

        /// <summary>
        /// The mountains. Grey with a little brown in it, coarse, and never shiny: a wet
        /// looking rock face reads as plastic at this distance.
        /// </summary>
        public static Material Rock =>
            Painted("rock", Textures.Gravel("rock", new Color(0.40f, 0.38f, 0.36f)), Color.white, 0.02f);

        /// <summary>Snow on the tops, a touch blue in the shade.</summary>
        /// <summary>What a board you can pin something to is made of.</summary>
        public static Material Cork => Flat("cork", new Color(0.62f, 0.45f, 0.28f), 0.05f);

        public static Material Snow => Flat("snow", new Color(0.92f, 0.94f, 0.97f), 0.18f);

        public static Material Gravel =>
            Painted("gravel", Textures.Gravel("yard", new Color(0.55f, 0.52f, 0.47f)), Color.white, 0.04f);

        /// <summary>The awning over the stand: cloth in wide stripes, the way market stalls
        /// have looked for two hundred years.</summary>
        public static Material Awning =>
            Painted("awning", Textures.Stripes(new Color(0.78f, 0.24f, 0.2f), new Color(0.92f, 0.9f, 0.84f)),
                    Color.white, 0.05f);

        public static Material Cloth =>
            Painted("cloth", Textures.Cloth("blue", new Color(0.28f, 0.37f, 0.49f)), Color.white, 0.05f);

        /// <summary>
        /// Window glass. See through, a little green, and it does not take light from behind,
        /// which is the cheap way to make a pane look like a pane.
        /// </summary>
        public static Material Glass
        {
            get
            {
                Material found;
                if (Cache.TryGetValue("glass", out found) && found != null) return found;

                var m = new Material(Lit) { name = "WW_glass" };

                // Transparent, in the words the lit shader wants to hear.
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_ZWrite", 0f);
                m.SetFloat("_Smoothness", 0.92f);
                m.SetFloat("_Metallic", 0.1f);
                m.renderQueue = 3000;

                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);

                var tint = new Color(0.78f, 0.86f, 0.86f, 0.28f);
                m.SetColor("_BaseColor", tint);
                m.color = tint;

                Cache["glass"] = m;
                return m;
            }
        }

        /// <summary>
        /// What a thing looks like before it is built: see through, and green or red depending
        /// on whether it may stand there.
        /// </summary>
        public static Material Ghost(bool fits)
        {
            string key = fits ? "ghost_yes" : "ghost_no";

            Material found;
            if (Cache.TryGetValue(key, out found) && found != null) return found;

            var m = new Material(Lit) { name = "WW_" + key };

            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Smoothness", 0.3f);
            m.renderQueue = 3050;

            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);

            var tint = fits ? new Color(0.45f, 0.85f, 0.45f, 0.42f)
                            : new Color(0.9f, 0.35f, 0.3f, 0.42f);

            m.SetColor("_BaseColor", tint);
            m.color = tint;

            Cache[key] = m;
            return m;
        }

        /// <summary>
        /// A speck of dust: see through, lit from everywhere, and never in a shadow, which is
        /// what a mote in a sunbeam looks like.
        /// </summary>
        public static Material Mote
        {
            get
            {
                Material found;
                if (Cache.TryGetValue("mote", out found) && found != null) return found;

                var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ??
                             Shader.Find("Sprites/Default");

                var m = new Material(shader) { name = "WW_mote" };
                var warm = new Color(1f, 0.97f, 0.88f, 0.55f);

                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", warm);
                m.color = warm;

                if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
                if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 1f);

                m.renderQueue = 3100;

                Cache["mote"] = m;
                return m;
            }
        }

        /// <summary>A bulb, bright on its own so a lamp has something to look at.</summary>
        public static Material Glow
        {
            get
            {
                Material found;
                if (Cache.TryGetValue("glow", out found) && found != null) return found;

                var m = new Material(Lit) { name = "WW_glow" };
                var warm = new Color(1f, 0.95f, 0.82f);

                m.SetColor("_BaseColor", warm);
                m.color = warm;

                if (m.HasProperty("_EmissionColor"))
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", warm * 1.6f);
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }

                Cache["glow"] = m;
                return m;
            }
        }

        /// <summary>The shade of a lamp: green outside, the way they have hung since 1920.</summary>
        public static Material Enamel => Flat("enamel", new Color(0.13f, 0.27f, 0.22f), 0.62f);

        /// <summary>
        /// The painted housing of a machine. What it does decides the colour, so a hall full
        /// of them can be read from the door: saws green, turning and sanding blue, dipping
        /// and drying brown, packing grey.
        /// </summary>
        public static Material Housing(int stage)
        {
            if (stage <= 4) return Flat("housing_saw", new Color(0.20f, 0.34f, 0.27f), 0.42f);
            if (stage <= 7) return Flat("housing_turn", new Color(0.21f, 0.31f, 0.41f), 0.42f);
            if (stage <= 8) return Flat("housing_dip", new Color(0.42f, 0.32f, 0.23f), 0.42f);
            return Flat("housing_pack", new Color(0.42f, 0.43f, 0.41f), 0.42f);
        }

        /// <summary>The planed cast iron a machine table is made of.</summary>
        public static Material CastIron =>
            Painted("castiron", Textures.Metal("castiron", new Color(0.44f, 0.45f, 0.46f)), Color.white, 0.38f, 0.45f);

        /// <summary>Grass that stands up, a little lighter than the ground it stands on.</summary>
        public static Material Tuft(int which) =>
            Flat("tuft" + which % 3, new Color(0.30f + which % 3 * 0.045f, 0.43f + which % 3 * 0.035f, 0.17f), 0.02f);

        /// <summary>Brown board, for everything that is packed.</summary>
        public static Material Cardboard =>
            Painted("cardboard", Textures.Plaster("cardboard", new Color(0.66f, 0.50f, 0.33f)), Color.white, 0.04f);

        public static Material Skin => Flat("skin", new Color(0.86f, 0.68f, 0.55f), 0.1f);
        public static Material Boot => Flat("boot", new Color(0.16f, 0.13f, 0.11f), 0.15f);
        public static Material Hair => Flat("hair", new Color(0.24f, 0.17f, 0.12f), 0.08f);

        public static Material Denim =>
            Painted("denim", Textures.Cloth("denim", new Color(0.24f, 0.30f, 0.42f)), Color.white, 0.05f);

        public static Material Apron =>
            Painted("apron", Textures.Cloth("apron", new Color(0.54f, 0.38f, 0.23f)), Color.white, 0.06f);
    }
}
