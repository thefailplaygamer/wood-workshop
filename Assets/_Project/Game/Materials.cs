using System.Collections.Generic;
using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// Placeholder materials built in code. Real wood and metal come from assets later, this only
    /// has to tell the eye which thing is which.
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

        public static Material FromHex(string key, string hex)
        {
            Color color;
            if (!ColorUtility.TryParseHtmlString(hex, out color)) color = new Color(0.78f, 0.63f, 0.41f);
            return Flat(key, color, 0.15f);
        }

        public static Material Concrete => Flat("concrete", new Color(0.62f, 0.60f, 0.57f), 0.05f);
        public static Material Plaster => Flat("plaster", new Color(0.86f, 0.84f, 0.79f), 0.05f);
        public static Material Grass => Flat("grass", new Color(0.33f, 0.45f, 0.22f), 0.03f);
        public static Material Metal => Flat("metal", new Color(0.55f, 0.57f, 0.60f), 0.65f, 0.9f);
        public static Material Wood => Flat("wood", new Color(0.78f, 0.60f, 0.36f), 0.2f);
        public static Material DarkWood => Flat("darkwood", new Color(0.45f, 0.31f, 0.18f), 0.2f);
        public static Material Leaves => Flat("leaves", new Color(0.24f, 0.38f, 0.18f), 0.05f);
        public static Material Cloth => Flat("cloth", new Color(0.26f, 0.35f, 0.47f), 0.05f);
        public static Material Skin => Flat("skin", new Color(0.86f, 0.68f, 0.55f), 0.1f);
        public static Material Hair => Flat("hair", new Color(0.24f, 0.17f, 0.12f), 0.08f);
        public static Material Denim => Flat("denim", new Color(0.22f, 0.28f, 0.40f), 0.05f);
        public static Material Apron => Flat("apron", new Color(0.52f, 0.36f, 0.22f), 0.06f);
    }
}
