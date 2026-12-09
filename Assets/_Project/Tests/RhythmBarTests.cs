using NUnit.Framework;
using WoodWorkshop.Core.Minigames;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// The timing bar sits behind the axe and the bench, so what it promises is checked here:
    /// harder after a hit, easier after a miss, and never stuck outside its own range.
    /// </summary>
    public sealed class RhythmBarTests
    {
        static void WalkTo(RhythmBar bar, bool inside)
        {
            for (int i = 0; i < 10000 && bar.InBand != inside; i++) bar.Advance(0.01f);
            Assert.AreEqual(inside, bar.InBand, "Der Marker kommt nie dahin");
        }

        [Test]
        public void AHitTightensAndAMissLoosens()
        {
            var bar = new RhythmBar();
            float wide = bar.Half;
            float slow = bar.Speed;

            WalkTo(bar, true);
            Assert.IsTrue(bar.Strike());

            Assert.AreEqual(1, bar.Level);
            Assert.Less(bar.Half, wide, "Das Band wird nicht enger");
            Assert.Greater(bar.Speed, slow, "Der Marker wird nicht schneller");

            WalkTo(bar, false);
            Assert.IsFalse(bar.Strike());

            Assert.AreEqual(0, bar.Level);
            Assert.AreEqual(wide, bar.Half, 0.0001f, "Nach dem Fehlschlag ist es nicht wieder leichter");
        }

        [Test]
        public void ItNeverGetsNarrowerThanAHumanCanHit()
        {
            var bar = new RhythmBar();
            for (int i = 0; i < 60; i++)
            {
                WalkTo(bar, true);
                bar.Strike();
            }

            Assert.AreEqual(bar.NarrowHalf, bar.Half, 0.0001f);
        }

        [Test]
        public void TheMissCannotPushTheLevelBelowNothing()
        {
            var bar = new RhythmBar();
            for (int i = 0; i < 5; i++)
            {
                WalkTo(bar, false);
                bar.Strike();
            }

            Assert.AreEqual(0, bar.Level);
        }

        [Test]
        public void TheMarkerStaysOnTheBar()
        {
            var bar = new RhythmBar();
            for (int i = 0; i < 5000; i++)
            {
                bar.Advance(0.033f);
                Assert.GreaterOrEqual(bar.Phase, 0f);
                Assert.LessOrEqual(bar.Phase, 1f);
            }
        }

        [Test]
        public void ShufflingMovesTheGreenButKeepsItReachable()
        {
            var bar = new RhythmBar();
            Assert.AreEqual(0.5f, bar.Centre);

            bool moved = false;
            for (int i = 0; i < 20; i++)
            {
                bar.Shuffle();
                if (System.Math.Abs(bar.Centre - 0.5f) > 0.01f) moved = true;

                Assert.GreaterOrEqual(bar.Centre, 0.1f);
                Assert.LessOrEqual(bar.Centre, 0.9f);
            }

            Assert.IsTrue(moved, "Das Band bleibt immer in der Mitte");
        }

        [Test]
        public void StandingStillChangesNothing()
        {
            var bar = new RhythmBar();
            float was = bar.Phase;

            bar.Advance(0f);
            bar.Advance(-1f);

            Assert.AreEqual(was, bar.Phase);
        }
    }
}
