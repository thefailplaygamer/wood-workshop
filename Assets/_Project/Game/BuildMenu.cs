using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// What the workshop builds for itself: machines, conveyors and anything out in the wood.
    /// It opens on a key wherever you stand, because a factory is laid out while walking
    /// through it and not while standing at a board on the wall.
    ///
    /// It is not a second purse. Everything in here is paid out of the firm's money, the same
    /// one the board spends, and every purchase goes through the same intent.
    /// </summary>
    public static class BuildMenu
    {
        public static bool Open { get; private set; }
        public static string Notice { get; private set; }

        /// <summary>Which page the menu was left on, so it opens there again.</summary>
        public static int Tab;

        public static void Show()
        {
            if (Open) return;

            // Anything that already has the mouse keeps it.
            if (InputGate.Mode != InputGate.State.Play) return;
            if (Shop.Open != null || Crate.Open != null || SalesStand.Open != null) return;
            if (Noticeboard.Open != null || Lathe.Active != null) return;

            Open = true;
            Notice = null;
            InputGate.Mode = InputGate.State.Menu;
        }

        public static void Close()
        {
            if (!Open) return;

            Open = false;
            Notice = null;
            InputGate.Mode = InputGate.State.Play;
        }

        public static void Toggle()
        {
            if (Open) Close();
            else Show();
        }

        public static void Say(string line)
        {
            Notice = line;
        }

        /// <summary>
        /// Watches the key. One place, so the menu does not need a scene object of its own and
        /// cannot end up in a scene twice.
        /// </summary>
        public static void Watch()
        {
            if (Input.GetKeyDown(Keys.Build)) Toggle();
        }
    }
}
