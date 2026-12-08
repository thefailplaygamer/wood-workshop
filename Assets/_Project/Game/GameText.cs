namespace WoodWorkshop.Game
{
    /// <summary>Small bits of German that would otherwise read wrong in the singular.</summary>
    public static class GameText
    {
        public static string Pieces(int count) => count == 1 ? "1 Teil" : count + " Teile";
    }
}
