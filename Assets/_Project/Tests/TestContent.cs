using WoodWorkshop.Core.Content;

namespace WoodWorkshop.Tests
{
    /// <summary>The real content files, for tests that are about them and not about a stub.</summary>
    public static class TestContent
    {
        public static ContentDatabase Load() =>
            ContentLoader.LoadDirectory(
                System.IO.Path.Combine(TestPaths.ProjectRoot, "Assets", "StreamingAssets", "content")).Database;
    }
}
