using System.IO;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// Finds the project root from wherever the test runner happens to start, so the same test
    /// works inside Unity and under dotnet test.
    /// </summary>
    public static class TestPaths
    {
        public static string ProjectRoot
        {
            get
            {
                var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
                while (dir != null)
                {
                    if (Directory.Exists(Path.Combine(dir.FullName, "Assets", "StreamingAssets")))
                        return dir.FullName;
                    dir = dir.Parent;
                }
                return Directory.GetCurrentDirectory();
            }
        }
    }
}
