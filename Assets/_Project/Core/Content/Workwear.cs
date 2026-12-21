namespace WoodWorkshop.Core.Content
{
    /// <summary>
    /// What the clothes do. An apron and a hat are the two things somebody wears, and each of
    /// them may carry one effect, so the whole workshop can be asked a short question: how many
    /// kilos does this person manage, how fast do their hands go.
    ///
    /// Only what the firm has earned counts. The look itself sits in the preferences of that
    /// computer, which nobody has to be stopped from editing, and a garment nobody earned is
    /// worn without doing anything.
    /// </summary>
    public static class Workwear
    {
        /// <summary>Kilos on top of what the person manages anyway.</summary>
        public const string Carry = "carry";

        /// <summary>A factor on hand work at the bench, the sawhorse and the lathe.</summary>
        public const string Hand = "hand";

        /// <summary>A factor on how long a bad stroke blocks the next one. Less is better.</summary>
        public const string Steady = "steady";

        /// <summary>A factor on what one swing of the axe takes out of a tree.</summary>
        public const string Fell = "fell";

        /// <summary>How many kilos more this person carries, from everything they wear.</summary>
        public static float Kilos(ContentDatabase content, CompanyState company, string packed)
        {
            float kilos = 0f;

            foreach (var def in Worn(content, company, packed))
                if (def.Effect == Carry) kilos += def.Value;

            return kilos;
        }

        /// <summary>
        /// The factor of one effect, everything worn taken together. One when nothing of this
        /// kind is on, because a factor of nought would stop the work altogether.
        /// </summary>
        public static float Factor(ContentDatabase content, CompanyState company, string packed,
                                   string effect)
        {
            float factor = 1f;

            foreach (var def in Worn(content, company, packed))
            {
                if (def.Effect != effect || def.Value <= 0f) continue;
                factor *= def.Value;
            }

            return factor;
        }

        /// <summary>The garments on this person that the firm has actually earned.</summary>
        public static System.Collections.Generic.List<CosmeticDef> Worn(
            ContentDatabase content, CompanyState company, string packed)
        {
            var worn = new System.Collections.Generic.List<CosmeticDef>();
            if (content == null || string.IsNullOrEmpty(packed)) return worn;

            var look = Look.Unpack(packed);
            Take(content, company, look.Apron, worn);
            Take(content, company, look.Hat, worn);

            return worn;
        }

        static void Take(ContentDatabase content, CompanyState company, string id,
                         System.Collections.Generic.List<CosmeticDef> into)
        {
            if (string.IsNullOrEmpty(id)) return;

            var def = content.Cosmetic(id);
            if (def == null || string.IsNullOrEmpty(def.Effect)) return;
            if (!Cosmetics.Earned(def, company)) return;

            into.Add(def);
        }

        /// <summary>
        /// What one garment does, as the editor says it. The number is worked out here so the
        /// table only holds the sentence and not the arithmetic.
        /// </summary>
        public static string Says(CosmeticDef def)
        {
            if (def == null || string.IsNullOrEmpty(def.Effect)) return "";

            switch (def.Effect)
            {
                case Carry: return Lang.T("wear.carry", Round(def.Value));
                case Hand: return Lang.T("wear.hand", Round((def.Value - 1f) * 100f));
                case Steady: return Lang.T("wear.steady", Round((1f - def.Value) * 100f));
                case Fell: return Lang.T("wear.fell", Round((def.Value - 1f) * 100f));
                default: return "";
            }
        }

        static string Round(float value) =>
            ((long)System.Math.Round(value)).ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
