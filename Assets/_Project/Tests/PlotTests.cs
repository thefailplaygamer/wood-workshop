using NUnit.Framework;
using WoodWorkshop.Core.World;

namespace WoodWorkshop.Tests
{
    public sealed class PlotTests
    {
        [Test]
        public void KeinSammelplatzLiegtAufDemGelaende()
        {
            var content = TestContent.Load();

            for (int seed = 1; seed <= 300; seed++)
            {
                var forest = Forest.Lay(seed, content);

                foreach (var stand in forest.Stands)
                    Assert.IsFalse(Plots.Covers(stand.X, stand.Z, Forest.Clearance),
                                   "Saat " + seed + ": " + stand.Id + " bei " + stand.X + ", " + stand.Z);
            }
        }
    }
}
