using System;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// Whether somebody is actually working or still standing in front of the title. The world
    /// is built either way, the menu only sits in front of it.
    ///
    /// The flag lives here and not in the menu so a test can get the menu out of the way
    /// without knowing that there is a menu.
    /// </summary>
    public static class GameFlow
    {
        /// <summary>False as long as the title is up.</summary>
        public static bool Started { get; private set; }

        /// <summary>Set by the menu, so anybody can shut it without reaching into the interface.</summary>
        public static Action Dismiss;

        /// <summary>
        /// Set by the menu as well: opens one of its pages by name. The console uses it, and
        /// that way the console does not need to know the interface.
        /// </summary>
        public static Func<string, bool> OpenPage;

        /// <summary>Into the workshop. Closes whatever is in front of it.</summary>
        public static void Begin()
        {
            Started = true;

            // The person at this computer takes their own face into the workshop, whether they
            // host it or walk into somebody else's.
            var runtime = GameRuntime.Instance;
            if (runtime != null && runtime.Company != null && runtime.Company.Crew.Me != null)
                runtime.Company.Crew.Me.Appearance = Settings.Look.Pack();

            var close = Dismiss;
            if (close != null) close();
        }

        /// <summary>Back to the title, for the menu itself and for a test that wants it there.</summary>
        public static void BackToTitle()
        {
            Started = false;
        }
    }
}
