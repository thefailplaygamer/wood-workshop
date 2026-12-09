using System;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;

namespace WoodWorkshop.Tools
{
    /// <summary>
    /// What happens to the pace when four or six people play. More hands do not help past the
    /// point where everybody waits for the same machine, so this prints where that point is.
    ///
    /// The model is deliberately blunt: each step owns one station, a station serves one person
    /// at a time, and nobody stands around while there is work they could do. That is enough to
    /// find the wall, and the wall is what decides how many of each machine the shop needs.
    /// </summary>
    public static class CrewReport
    {
        const double LegworkFactor = 1.5;

        public static void Print(ContentDatabase db)
        {
            var split = db.Recipe("saw_log_by_hand");
            var cut = db.Recipe("cut_blank_by_hand");
            var lathe = db.Recipe("lathe_dowel");
            if (split == null || cut == null || lathe == null) return;

            int billets = CountOut(split, "billet");
            int blanks = CountOut(cut, "blank");
            int dowels = billets * blanks;

            // Seconds of work per log, by station.
            double atHorse = split.Seconds;
            double atBench = billets * cut.Seconds;
            double atLathe = dowels * lathe.Seconds;
            double byHand = (atHorse + atBench + atLathe) * LegworkFactor;

            double slowest = Math.Max(atHorse, Math.Max(atBench, atLathe));
            string bottleneck = slowest == atLathe ? "Drechselbank"
                              : (slowest == atBench ? "Werkbank" : "Saegebock");

            var dowelDef = db.Item("dowel_8x40");
            var spruce = db.Wood("spruce");
            var perLog = new Money((long)Math.Round(dowelDef.BaseValueCents * spruce.ValueFactor)) * dowels;

            Console.WriteLine("Tempo nach Mannschaftsgroesse, je eine Station von jeder Sorte:");
            Console.WriteLine();
            Console.WriteLine("  Leute  s pro Stamm  Staemme pro Stunde  Euro pro Stunde  Engstelle");

            foreach (int crew in new[] { 1, 2, 3, 4, 6, 10 })
            {
                double shared = byHand / crew;
                double real = Math.Max(shared, slowest);
                double logsPerHour = 3600.0 / real;
                double euroPerHour = perLog.Euro * logsPerHour;
                bool waiting = real > shared + 0.01;

                Console.WriteLine("  {0,5}  {1,11:0.0}  {2,18:0.0}  {3,15:0.00}  {4}",
                                  crew, real, logsPerHour, euroPerHour,
                                  waiting ? bottleneck + " voll" : "niemand wartet");
            }

            Console.WriteLine();
            Console.WriteLine("  Arbeit je Stamm: Saegebock {0:0} s, Werkbank {1:0} s, Drechselbank {2:0} s.",
                              atHorse, atBench, atLathe);
            Console.WriteLine("  Ab {0} Leuten bringt nur eine zweite {1} noch etwas.",
                              Math.Ceiling(byHand / slowest), bottleneck);
            Console.WriteLine();
        }

        static int CountOut(RecipeDef recipe, string itemId)
        {
            foreach (var amount in recipe.Output)
                if (amount.Item == itemId) return amount.Count;
            return 0;
        }
    }
}
