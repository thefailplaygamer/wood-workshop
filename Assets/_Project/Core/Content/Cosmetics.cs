using System.Collections.Generic;

namespace WoodWorkshop.Core.Content
{
    /// <summary>
    /// Something to wear. What it costs is having got there, and what it gives is small: an
    /// apron with pockets takes a few kilos more, a hard hat makes nobody swing an axe twice
    /// as fast. Clothes are the reward, the effect is the reason to put them on.
    /// </summary>
    public sealed class CosmeticDef
    {
        public string Id;

        /// <summary>apron or hat. Two slots, because a third one nobody would ever fill.</summary>
        public string Kind;

        public string Name;

        /// <summary>What has to have happened: none, dowels, reputation or trees.</summary>
        public string Need = "none";

        public long Amount;

        /// <summary>What wearing it does: carry, hand, steady, fell, or nothing at all.</summary>
        public string Effect = "";

        /// <summary>
        /// The number that belongs to the effect. Kilos for carry, a factor for the rest, so
        /// one and a tenth is a tenth faster and a half is half as long.
        /// </summary>
        public float Value;

        public string Display => Lang.Of("cosmetic." + Id, Name);

        /// <summary>One line for the editor, or nothing when this one only looks good.</summary>
        public string Says => string.IsNullOrEmpty(Effect) ? "" : Workwear.Says(this);
    }

    /// <summary>
    /// Which clothes a workshop has earned. The milestones are the firm's own numbers, so a
    /// guest in somebody else's workshop wears what that workshop has reached.
    /// </summary>
    public static class Cosmetics
    {
        public static bool Earned(CosmeticDef def, CompanyState company)
        {
            if (def == null) return false;
            if (company == null) return def.Need == "none";

            switch (def.Need)
            {
                case "dowels": return company.DowelsSold >= def.Amount;
                case "reputation": return company.Reputation >= def.Amount;
                case "trees": return company.TreesFelled >= def.Amount;
                default: return true;
            }
        }

        /// <summary>Everything of one kind the firm may wear, in the order of the file.</summary>
        public static List<CosmeticDef> Open(ContentDatabase content, CompanyState company, string kind)
        {
            var list = new List<CosmeticDef>();
            if (content == null) return list;

            foreach (var pair in content.Cosmetics)
            {
                var def = pair.Value;
                if (def.Kind != kind) continue;
                if (!Earned(def, company)) continue;

                list.Add(def);
            }

            return list;
        }

        /// <summary>
        /// Whether this person may wear this. An empty slot is allowed, a garment of the wrong
        /// kind is not, and neither is one the firm has not got to yet.
        /// </summary>
        public static bool Allowed(ContentDatabase content, CompanyState company, string id,
                                   string kind)
        {
            if (string.IsNullOrEmpty(id)) return true;

            var def = content != null ? content.Cosmetic(id) : null;
            return def != null && def.Kind == kind && Earned(def, company);
        }

        /// <summary>
        /// The same look with what nobody earned taken off. A template may name a master's
        /// apron, and a workshop that has not earned one wears the rest of it.
        /// </summary>
        public static Look Fit(ContentDatabase content, CompanyState company, Look look)
        {
            var fitted = look != null ? look.Copy() : new Look();

            if (!Allowed(content, company, fitted.Apron, "apron")) fitted.Apron = "";
            if (!Allowed(content, company, fitted.Hat, "hat")) fitted.Hat = "";

            return fitted;
        }

        /// <summary>One template, ready to wear in this workshop.</summary>
        public static Look Of(ContentDatabase content, CompanyState company, LookDef preset)
        {
            if (preset == null) return new Look();
            return Fit(content, company, Look.Unpack(preset.Line));
        }

        /// <summary>What is still to come, so the editor can say what it is for.</summary>
        public static List<CosmeticDef> Locked(ContentDatabase content, CompanyState company, string kind)
        {
            var list = new List<CosmeticDef>();
            if (content == null) return list;

            foreach (var pair in content.Cosmetics)
            {
                var def = pair.Value;
                if (def.Kind != kind) continue;
                if (Earned(def, company)) continue;

                list.Add(def);
            }

            return list;
        }
    }
}
