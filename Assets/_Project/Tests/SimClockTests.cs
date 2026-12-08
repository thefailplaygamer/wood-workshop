using NUnit.Framework;
using WoodWorkshop.Core.Simulation;

namespace WoodWorkshop.Tests
{
    public class SimClockTests
    {
        [Test]
        public void ManySmallFramesEqualOneBigOne()
        {
            var a = new SimClock();
            var b = new SimClock();

            for (int i = 0; i < 600; i++) a.Advance(1.0 / 60.0);
            b.Advance(600.0 / 60.0);

            Assert.AreEqual(b.Tick, a.Tick);
            Assert.AreEqual(100, a.Tick);
        }

        [Test]
        public void TimeScaleMultipliesSteps()
        {
            var clock = new SimClock { TimeScale = 100.0 };
            clock.Advance(1.0);
            Assert.AreEqual(1000, clock.Tick);
        }

        [Test]
        public void ZeroScaleStopsTheFactory()
        {
            var clock = new SimClock { TimeScale = 0.0 };
            Assert.AreEqual(0, clock.Advance(5.0));
            Assert.AreEqual(0, clock.Tick);
        }

        [Test]
        public void OddFrameTimesDoNotLoseSteps()
        {
            var clock = new SimClock();
            double[] frames = { 0.0163, 0.0171, 0.0088, 0.0334, 0.0159 };
            double total = 0.0;

            for (int i = 0; i < 2000; i++)
            {
                double dt = frames[i % frames.Length];
                total += dt;
                clock.Advance(dt);
            }

            Assert.AreEqual((long)(total * SimClock.TicksPerSecond), clock.Tick);
        }

        [Test]
        public void ShiftRunsPastTheFrameCap()
        {
            var clock = new SimClock { MaxTicksPerAdvance = 100 };
            Assert.AreEqual(28800, clock.AdvanceSeconds(2880.0));
        }

        [Test]
        public void BurstIsCappedSoTheGameCannotFreeze()
        {
            var clock = new SimClock { TimeScale = 10000.0, MaxTicksPerAdvance = 500 };
            Assert.AreEqual(500, clock.Advance(10.0));
        }
    }
}
