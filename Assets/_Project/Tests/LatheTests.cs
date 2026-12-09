using NUnit.Framework;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Minigames;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// The turning minigame decides whether the whole game is fun, so its rules are checked here
    /// instead of by hand at the bench.
    /// </summary>
    public sealed class LatheTests
    {
        const float CursorSpeed = 0.028f;
        const float Removal = 0.021f;

        /// <summary>One pass of the chisel along the blank, as a steady mouse would do it.</summary>
        static void Sweep(LatheJob job, bool forward = true, float mousePerFrame = 3f, float coverage = 1f)
        {
            float from = forward ? -job.Overrun : 1f + job.Overrun;
            float to = forward ? 1f + job.Overrun : -job.Overrun;
            if (coverage < 1f) to = from + (to - from) * coverage;

            float step = mousePerFrame * CursorSpeed * (to > from ? 1f : -1f);
            for (float at = from; to > from ? at <= to : at >= to; at += step)
            {
                job.Cut(at, mousePerFrame * Removal);
                if (job.Broken || job.Done) return;
            }
        }

        /// <summary>Lower the chisel a little, take the wood above it off, repeat.</summary>
        static LatheJob Turn(float stepSize, int maxStrokes = 400)
        {
            var job = new LatheJob();
            float depth = job.Start;
            int strokes = 0;

            while (!job.Done && !job.Broken && strokes < maxStrokes)
            {
                depth -= stepSize;
                if (depth < job.Target) depth = job.Target;
                job.SetDepth(depth);

                for (int pass = 0; pass < 2 && !job.Done && !job.Broken; pass++, strokes++)
                    Sweep(job, pass % 2 == 0);
            }

            return job;
        }

        [Test]
        public void CarefulWorkGivesACleanDowel()
        {
            var job = Turn(0.06f);

            Assert.IsTrue(job.Done, "Der Duebel wird nicht fertig");
            Assert.IsFalse(job.Broken);
            Assert.AreEqual(0, job.Torn, "Sauberes Arbeiten darf nichts ausreissen");
            Assert.AreEqual(Quality.Sanded, job.Result);
            Assert.Greater(job.Evenness, 0.9f);
        }

        [Test]
        public void TooDeepABiteTearsTheWood()
        {
            var job = Turn(0.3f);

            Assert.Greater(job.Torn, 0, "So ein Span muss ausreissen");
            Assert.AreNotEqual(Quality.Sanded, job.Result);
        }

        /// <summary>
        /// The one rule that makes a straight dowel possible at all. Without it every pass eats
        /// further into whatever it touches and the blank can only get lumpier.
        /// </summary>
        [Test]
        public void TheChiselNeverCutsBelowItsDepth()
        {
            var job = new LatheJob();
            job.SetDepth(0.7f);

            for (int i = 0; i < 20; i++) Sweep(job, i % 2 == 0);

            for (int i = 0; i < job.Radius.Length; i++)
                Assert.GreaterOrEqual(job.Radius[i], 0.7f - 0.0001f,
                                      "Segment " + i + " liegt unter der Spantiefe");
            Assert.Less(job.Spread, 0.01f, "Bei festem Beitel muss es gerade werden");
        }

        [Test]
        public void BothEndsComeDownWithTheMiddle()
        {
            var job = new LatheJob();
            job.SetDepth(0.8f);
            Sweep(job);
            Sweep(job, false);

            int last = job.Radius.Length - 1;
            Assert.Less(job.Radius[0], 0.95f, "Das vordere Ende bleibt stehen");
            Assert.Less(job.Radius[last], 0.95f, "Das hintere Ende bleibt stehen");
        }

        [Test]
        public void PushingPastTheRedLineBreaksIt()
        {
            var job = new LatheJob();
            job.SetDepth(job.DeepestAllowed);

            for (int i = 0; i < 40 && !job.Broken; i++) Sweep(job, i % 2 == 0);

            Assert.IsTrue(job.Broken, "Unter der roten Linie muss der Rohling brechen");
            Assert.AreEqual(Quality.Scrap, job.Result);
        }

        [Test]
        public void TheDepthStaysInsideWhatTheToolCanDo()
        {
            var job = new LatheJob();

            job.SetDepth(-5f);
            Assert.AreEqual(job.DeepestAllowed, job.Depth);

            job.SetDepth(9f);
            Assert.AreEqual(job.Start, job.Depth);
        }

        [Test]
        public void NothingHappensWithoutMovement()
        {
            var job = new LatheJob();
            job.SetDepth(0.5f);

            for (int i = 0; i < 100; i++) job.Cut(0.5f, 0f);

            Assert.AreEqual(0f, job.Completion);
            Assert.AreEqual(0f, job.LastTaken);
            Assert.IsFalse(job.Done);
        }

        [Test]
        public void TheWarningComesBeforeTheTearing()
        {
            var job = new LatheJob();

            job.SetDepth(job.Start - job.MaxBite * 0.5f);
            Assert.IsFalse(job.TooDeepAt(0.5f), "Ein feiner Span darf nicht warnen");

            job.SetDepth(job.Start - job.MaxBite * 2f);
            Assert.IsTrue(job.TooDeepAt(0.5f), "Ein zu tiefer Span muss warnen");

            job.Cut(0.5f, 0.05f);
            Assert.Greater(job.Torn, 0);
        }

        [Test]
        public void CompletionGrowsWithWork()
        {
            var job = new LatheJob();
            job.SetDepth(0.85f);
            Sweep(job);
            float early = job.Completion;

            job.SetDepth(0.7f);
            Sweep(job, false);

            Assert.Greater(early, 0f);
            Assert.Greater(job.Completion, early);
            Assert.LessOrEqual(job.Completion, 1f);
        }

        [Test]
        public void StoppingHalfWayLeavesItUnfinished()
        {
            var job = new LatheJob();
            job.SetDepth(0.6f);
            Sweep(job);

            Assert.IsFalse(job.Done);
            Assert.AreEqual(Quality.None, job.Result);
        }
    }
}
