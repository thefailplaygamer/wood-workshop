namespace WoodWorkshop.Game
{
    /// <summary>
    /// Who owns keyboard and mouse right now. The player controller and the interactor ask here
    /// instead of knowing about the console, the shop or a minigame.
    /// </summary>
    public static class InputGate
    {
        public enum State
        {
            /// <summary>Walking around. Cursor locked.</summary>
            Play,
            /// <summary>Console or shop. Cursor free so it can be clicked.</summary>
            Menu,
            /// <summary>Lathe. Movement off, but the cursor stays caught for the mouse travel.</summary>
            Minigame
        }

        public static State Mode = State.Play;

        public static bool Blocked => Mode != State.Play;
        public static bool CursorFree => Mode == State.Menu;
    }
}
