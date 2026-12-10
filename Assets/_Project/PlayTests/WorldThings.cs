using UnityEngine;
using WoodWorkshop.Game;

namespace WoodWorkshop.PlayTests
{
    /// <summary>
    /// Things in the hall, by name. There are two boxes once the shelves are bought, and both
    /// of them are a Crate, so asking for the first one found gives whichever Unity happens to
    /// hand over.
    /// </summary>
    public static class WorldThings
    {
        /// <summary>The box in the middle of the hall.</summary>
        public static Crate Box() => Box("crate");

        /// <summary>A box by its name on the wire: crate or shelves.</summary>
        public static Crate Box(string id)
        {
            foreach (var found in Object.FindObjectsByType<Crate>(FindObjectsSortMode.None))
                if (found.Id == id) return found;

            return null;
        }
    }
}
