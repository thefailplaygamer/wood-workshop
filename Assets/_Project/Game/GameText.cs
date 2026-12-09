namespace WoodWorkshop.Game
{
    /// <summary>Small bits of text that would otherwise read wrong in the singular.</summary>
    public static class GameText
    {
        public static string Pieces(int count) =>
            count == 1 ? Core.Lang.T("count.one") : Core.Lang.T("count.many", count);
    }
}
