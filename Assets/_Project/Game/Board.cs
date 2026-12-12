using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// The notice on the wall: which act is running, what it still takes, and the whole ladder
    /// of what can be had, locked ones included. It opens anywhere, because the question it
    /// answers comes up anywhere.
    /// </summary>
    public static class Board
    {
        public static bool Open { get; private set; }

        public static void Show()
        {
            if (Open) return;

            // Anything that already has the mouse keeps it.
            if (InputGate.Mode != InputGate.State.Play) return;
            if (Shop.Open != null || Crate.Open != null || SalesStand.Open != null) return;
            if (Noticeboard.Open != null || Lathe.Active != null) return;
            if (BuildMenu.Open) return;

            Open = true;
            InputGate.Mode = InputGate.State.Menu;
        }

        public static void Close()
        {
            if (!Open) return;

            Open = false;
            InputGate.Mode = InputGate.State.Play;
        }

        public static void Toggle()
        {
            if (Open) Close();
            else Show();
        }

        /// <summary>Watches the key, in one place, like the build menu does.</summary>
        public static void Watch()
        {
            if (Input.GetKeyDown(Keys.Board)) Toggle();
        }
    }
}
