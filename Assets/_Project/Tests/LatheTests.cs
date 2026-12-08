using NUnit.Framework;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Minigames;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// The lathe is the centre of the game, so its rules get tested without Unity in the way.
    /// Sweep is a stand in for the player: it runs the chisel from end to end, and overshoots a
    /// little at both ends because the real cursor is clamped there too.
    /// </summary>
    public sealed class LatheTests
    {
        static void Sweep(LatheJob job, float amount, int steps, bool easeOff = false, int maxPasses = 4000)
        {
            for (int pass = 0; pass < maxPasses && !job.Done && !job.Broken; pass++)
            {
                for (int i = 0; i <= steps; i++)
                {
                    float t = -job.Overrun + (1f + 2f * job.Overrun) * i / steps;
                    float bite = easeOff && job.Completion > 0.8f ? amount * 0.2f : amount;
                    job.Cut(pass % 2 == 0 ? t : 1f - t, bite);
                    if (job.Done || job.Broken) return;
                }
            }
        }

        [Test]
        public void SmoothSweepsGiveACleanDowel()
        {
            var job = new LatheJob();
            Sweep(job, 0.004f, 40);

            Assert.IsTrue(job.Done, "Der Rohling wird nicht fertig");
            Assert.IsFalse(job.Broken);
            Assert.AreEqual(Quality.Sanded, job.Result, "Ruhige Zuege sollten sauber werden");
        }

        [Test]
        public void CoarseSweepsGiveAPlainDowel()
        {
            var job = new LatheJob();
            Sweep(job, 0.016f, 10);

            Assert.IsTrue(job.Done);
            Assert.IsFalse(job.Broken);
            Assert.AreEqual(Quality.Raw, job.Result, "Grobe Zuege werden nicht sauber");
        }

        /// <summary>
        /// A high spot gets a deeper bite than its neighbours, so a lumpy blank can be worked
        /// straight again instead of staying lumpy forever.
        /// </summary>
        [Test]
        public void TheChiselEvensOutALump()
        {
            var job = new LatheJob();
            for (int i = 0; i < 30; i++) job.Cut(0.3f, 0.01f);
            float before = job.Spread;

            Sweep(job, 0.004f, 40);

            Assert.IsFalse(job.Broken);
            Assert.Less(job.Spread, before, "Die Delle bleibt bestehen");
        }

        [Test]
        public void DiggingIntoOneSpotBreaksIt()
        {
            var job = new LatheJob();
            for (int i = 0; i < 400 && !job.Broken; i++) job.Cut(0.5f, 0.02f);

            Assert.IsTrue(job.Broken, "Immer auf dieselbe Stelle muss schiefgehen");
            Assert.AreEqual(Quality.Scrap, job.Result);
        }

        [Test]
        public void JerkySweepsRuinTheBlank()
        {
            var job = new LatheJob();
            Sweep(job, 0.06f, 3);

            Assert.IsTrue(job.Broken, "Grosse Spruenge muessen schiefgehen");
        }

        [Test]
        public void NothingHappensWithoutMovement()
        {
            var job = new LatheJob();
            job.Cut(0.5f, 0f);

            Assert.AreEqual(0f, job.Completion);
            Assert.IsFalse(job.Done);
        }

        [Test]
        public void CompletionGrowsWithWork()
        {
            var job = new LatheJob();
            float before = job.Completion;
            job.Cut(0.5f, 0.05f);

            Assert.Greater(job.Completion, before);
            Assert.Less(job.Completion, 1f);
        }
    }
}
