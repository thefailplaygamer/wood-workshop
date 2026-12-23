using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Production;

namespace WoodWorkshop.Core.Economy
{
    /// <summary>
    /// The last step to a ware: what goes in and where. An order names a ware, and somebody who
    /// has never made it has to be able to read off the board how to start.
    /// </summary>
    public sealed class Origin
    {
        /// <summary>What goes in, in the right size and grade.</summary>
        public ItemKey From;

        /// <summary>The bench it happens at, null when it takes a machine.</summary>
        public string Bench;

        /// <summary>The machine it happens in, null at a bench.</summary>
        public MachineDef Machine;

        public string Place => Machine != null ? Machine.Display : Lang.T("station." + Bench);

        /// <summary>
        /// By hand where that goes, then the simplest machine the firm owns, then the simplest
        /// one there is. Null for what nobody makes, like a log.
        /// </summary>
        public static Origin Of(ItemKey ware, CompanyState company, ContentDatabase content)
        {
            var item = content != null ? content.Item(ware.ItemId) : null;
            if (item == null) return null;

            Origin best = null;
            int rank = int.MaxValue;

            foreach (var pair in content.Recipes)
            {
                var recipe = pair.Value;
                if (recipe.Input.Count == 0) continue;

                if (recipe.MinLevel == AutomationLevel.Hand)
                {
                    // A bench only makes the one size its recipe names.
                    if (rank == 0 || !Gives(content, recipe, ware, null)) continue;

                    best = new Origin { From = Part(content, recipe, null), Bench = recipe.Station };
                    rank = 0;
                    continue;
                }

                if (rank == 0 || !Gives(content, recipe, ware, item.Size)) continue;

                foreach (var kind in content.Machines)
                {
                    var def = kind.Value;
                    if (!def.Recipes.Contains(recipe.Id) || recipe.MinLevel > def.Level) continue;
                    if (!Factory.Allows(content, def, item.Size)) continue;

                    int here = (Owns(company, def.Id) ? 100 : 200) + (int)def.Level;
                    if (here >= rank) continue;

                    best = new Origin { From = Part(content, recipe, item.Size), Machine = def };
                    rank = here;
                }
            }

            return best;
        }

        static bool Gives(ContentDatabase content, RecipeDef recipe, ItemKey ware, string size)
        {
            for (int i = 0; i < recipe.Output.Count; i++)
            {
                var part = recipe.Output[i];
                if (Factory.InSize(content, part.Item, size) != ware.ItemId) continue;
                if (part.KeepsGrade || part.Quality == ware.Quality) return true;
            }

            return false;
        }

        static ItemKey Part(ContentDatabase content, RecipeDef recipe, string size)
        {
            var part = recipe.Input[0];
            return new ItemKey(Factory.InSize(content, part.Item, size), null, part.Quality);
        }

        static bool Owns(CompanyState company, string kind)
        {
            if (company == null) return false;

            foreach (var machine in company.Factory.All)
                if (machine.KindId == kind) return true;

            return false;
        }
    }
}
