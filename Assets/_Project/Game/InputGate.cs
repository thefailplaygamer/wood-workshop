namespace WoodWorkshop.Game
{
    /// <summary>
    /// Set while the debug console or a menu has the keyboard. The player controller checks this
    /// instead of knowing about either of them.
    /// </summary>
    public static class InputGate
    {
        public static bool Blocked;
    }
}
