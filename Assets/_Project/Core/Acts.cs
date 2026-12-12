using System.Collections.Generic;
using WoodWorkshop.Core.Content;

namespace WoodWorkshop.Core
{
    /// <summary>Where one goal of an act stands right now.</summary>
    public struct GoalState
    {
        public GoalDef Def;
        public int Have;
        public int Need;

        public bool Done => Have >= Need;

        /// <summary>From zero to one, for a bar that is worth drawing.</summary>
        public float Part => Need <= 0 ? 1f : (Have >= Need ? 1f : (float)Have / Need);
    }

    /// <summary>
    /// The chapters of the workshop. Which act is running comes out of what the firm has, not
    /// out of a flag in the save, so a player who was given everything by the console is in the
    /// act their workshop deserves.
    /// </summary>
    public static class Acts
    {
        /// <summary>The act being worked on: the first one that is not finished.</summary>
        public static ActDef Current(ContentDatabase content, CompanyState company)
        {
            if (content == null || company == null) return null;

            ActDef last = null;

            foreach (var act in content.Acts)
            {
                last = act;
                if (!Done(act, content, company)) return act;
            }

            return last;
        }

        public static bool Done(ActDef act, ContentDatabase content, CompanyState company)
        {
            if (act == null) return true;

            for (int i = 0; i < act.Goals.Count; i++)
                if (Have(act.Goals[i], content, company) < act.Goals[i].Need) return false;

            return true;
        }

        /// <summary>Every goal of an act with the number the workshop has reached.</summary>
        public static List<GoalState> Of(ActDef act, ContentDatabase content, CompanyState company)
        {
            var states = new List<GoalState>();
            if (act == null) return states;

            for (int i = 0; i < act.Goals.Count; i++)
            {
                var goal = act.Goals[i];
                states.Add(new GoalState
                {
                    Def = goal,
                    Have = Have(goal, content, company),
                    Need = goal.Need
                });
            }

            return states;
        }

        /// <summary>How far through an act the firm is, counted in whole goals.</summary>
        public static float Part(ActDef act, ContentDatabase content, CompanyState company)
        {
            if (act == null || act.Goals.Count == 0) return 1f;

            float sum = 0f;
            for (int i = 0; i < act.Goals.Count; i++)
            {
                var goal = act.Goals[i];
                int have = Have(goal, content, company);
                sum += goal.Need <= 0 ? 1f : (have >= goal.Need ? 1f : (float)have / goal.Need);
            }

            return sum / act.Goals.Count;
        }

        /// <summary>What the workshop has of the thing a goal asks for.</summary>
        public static int Have(GoalDef goal, ContentDatabase content, CompanyState company)
        {
            if (goal == null || company == null) return 0;

            switch (goal.Kind)
            {
                case "machines": return company.Factory.Count;
                case "kind": return OfKind(company, goal.Value);
                case "belts": return company.Conveyors.Count;
                case "sold": return Capped(company.DowelsSold);
                case "made": return Capped(company.DowelsMade);
                case "unlock": return company.IsUnlocked(goal.Value) ? 1 : 0;
                case "wood": return company.UnlockedWoods.Contains(goal.Value) ? 1 : 0;
                case "woods": return company.UnlockedWoods.Count;
                case "power": return (int)company.Factory.PowerSupply;
                case "hands": return company.Hands.Count;
                case "reputation": return company.Reputation;
                default: return 0;
            }
        }

        static int OfKind(CompanyState company, string kindId)
        {
            if (string.IsNullOrEmpty(kindId)) return 0;

            int found = 0;
            foreach (var machine in company.Factory.All)
                if (machine.KindId == kindId) found++;

            return found;
        }

        static int Capped(long value) => value > int.MaxValue ? int.MaxValue : (int)value;
    }
}
