using System;
using WoodWorkshop.Core.Minigames;

namespace WoodWorkshop.Tools
{
    /// <summary>
    /// Plays the lathe the way a person would and prints what comes out. Steps per pass stands
    /// for how smoothly the mouse is moved: many small steps is a calm hand, few large ones is
    /// a jerky one.
    /// </summary>
    public static class LatheReport
    {
        public static void Print()
        {
            Console.WriteLine();
            Console.WriteLine("Drechselbank, simulierte Zuege:");
            Console.WriteLine("  Schritte  Biss   Schluss   Zuege  Ergebnis    gleichmaessig");

            Run(40, 0.004f, false);
            Run(40, 0.004f, true);
            Run(20, 0.008f, true);
            Run(10, 0.016f, true);
            Run(6, 0.030f, true);
            Run(3, 0.060f, true);
        }

        /// <summary>
        /// easeOff stands for a hand that slows down once the shape is nearly there, which is
        /// what separates a clean dowel from a passable one.
        /// </summary>
        static void Run(int steps, float bite, bool easeOff)
        {
            var job = new LatheJob();
            int passes = 0;

            for (; passes < 4000 && !job.Done && !job.Broken; passes++)
            {
                for (int i = 0; i <= steps; i++)
                {
                    float t = -job.Overrun + (1f + 2f * job.Overrun) * i / steps;
                    float use = easeOff && job.Completion > 0.8f ? bite * 0.2f : bite;
                    job.Cut(passes % 2 == 0 ? t : 1f - t, use);
                    if (job.Done || job.Broken) break;
                }
            }

            string outcome = job.Broken ? "gebrochen" : (job.Done ? job.Result.ToString() : "nie fertig");
            Console.WriteLine("  " + steps.ToString().PadRight(10) + bite.ToString("0.000").PadRight(7) +
                              (easeOff ? "langsam" : "gleich ").PadRight(10) +
                              passes.ToString().PadRight(7) + outcome.PadRight(12) +
                              (job.Evenness * 100f).ToString("0") + " %");
        }
    }
}
