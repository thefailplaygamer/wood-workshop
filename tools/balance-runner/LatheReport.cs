using System;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Minigames;

namespace WoodWorkshop.Tools
{
    /// <summary>
    /// Turns dowels without a mouse, to see whether the minigame can be played at all. Cheaper
    /// than finding out in the editor, and it catches the case that matters most: can a careful
    /// player get a straight dowel.
    /// </summary>
    public static class LatheReport
    {
        /// <summary>Mouse travel one unit of position costs, same number as the lathe uses.</summary>
        const float CursorSpeed = 0.028f;
        const float Removal = 0.021f;

        public static void Print()
        {
            Console.WriteLine("Drechseln");
            Console.WriteLine();
            Console.WriteLine("  Spanschritt  Schritt  Striche  Weg     Ergebnis   gleichmaessig");

            foreach (float step in new[] { 0.04f, 0.07f, 0.09f, 0.12f, 0.2f, 0.4f })
                Line(step, 3f, step.ToString("0.00"));

            Console.WriteLine();
            Console.WriteLine("  Grobes Ziehen, halbe Laenge je Strich");
            Line(0.09f, 3f, "halbe Bahn", 0.5f);

            Console.WriteLine();
            Console.WriteLine("  Zu weit gesenkt");
            Deep();
            Console.WriteLine();
        }

        static void Line(float step, float mousePerFrame, string label, float coverage = 1f)
        {
            var job = new LatheJob();
            float depth = job.Start;
            int strokes = 0;
            float travel = 0f;

            while (!job.Done && !job.Broken && strokes < 400)
            {
                depth -= step;
                if (depth < job.Target) depth = job.Target;
                job.SetDepth(depth);

                // Two passes per setting, so the wood at this depth is really gone.
                for (int pass = 0; pass < 2 && !job.Done && !job.Broken; pass++)
                {
                    travel += Sweep(job, mousePerFrame, pass % 2 == 0, coverage);
                    strokes++;
                }
            }

            Console.WriteLine("  {0,-12} {1,7:0.00} {2,8} {3,7:0} {4,-10} {5,5:0} %",
                              label, step, strokes, travel, job.Broken ? "gebrochen" : job.Result.ToString(),
                              job.Evenness * 100f);
        }

        /// <summary>One pass along the blank. Returns the mouse travel it took.</summary>
        static float Sweep(LatheJob job, float mousePerFrame, bool forward, float coverage)
        {
            float from = forward ? -job.Overrun : 1f + job.Overrun;
            float to = forward ? 1f + job.Overrun : -job.Overrun;

            if (coverage < 1f)
            {
                // A player who never quite reaches one end.
                float span = (to - from) * coverage;
                to = from + span;
            }

            float stepSize = mousePerFrame * CursorSpeed * (to > from ? 1f : -1f);
            float travel = 0f;

            for (float at = from; to > from ? at <= to : at >= to; at += stepSize)
            {
                job.Cut(at, mousePerFrame * Removal);
                travel += mousePerFrame;
                if (job.Broken || job.Done) break;
            }

            return travel;
        }

        static void Deep()
        {
            var job = new LatheJob();
            job.SetDepth(job.Target - job.Tolerance * 1.5f);

            int strokes = 0;
            while (!job.Broken && !job.Done && strokes < 40)
            {
                Sweep(job, 3f, strokes % 2 == 0, 1f);
                strokes++;
            }

            Console.WriteLine("  Beitel unter die rote Linie: {0} nach {1} Strichen, {2} Stellen ausgerissen",
                              job.Broken ? "gebrochen" : job.Result.ToString(), strokes, job.Torn);
        }
    }
}
