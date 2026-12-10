using System.Collections.Generic;

namespace WoodWorkshop.Core.Content
{
    /// <summary>
    /// Something to wear. Nothing it does changes the work: it is what the firm has to show
    /// for itself, and the only thing it costs is having got there.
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

        public string Display => Lang.Of("cosmetic." + Id, Name);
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
