using WoodWorkshop.Core.Content;

namespace WoodWorkshop.Core.Simulation
{
    /// <summary>
    /// What the workshop did while nobody was playing. Fully automatic machines keep running,
    /// transport keeps running, hired hands keep standing at their machines, and everything
    /// that needs the player stands still, exactly as it does during a game when nobody walks
    /// over. Wages run on through the night as well, because a shift is paid work.
    ///
    /// Eight hours is the cap. A workshop that pays out a whole week over night would turn the
    /// game into a thing you close, and the point is a day's work you come back to.
    /// </summary>
    public static class Shift
    {
        public const double MaxHours = 8.0;
        public const double MaxSeconds = MaxHours * 3600.0;

        /// <summary>What came out of a shift, for the line that tells the player.</summary>
        public struct Result
        {
            /// <summary>Seconds that were really run, after the cap.</summary>
            public double Seconds;

            /// <summary>Whole pieces that came out of the machines in that time.</summary>
            public int Made;

            public bool Ran => Seconds > 0.0 && Made > 0;
        }

        /// <summary>
        /// Runs the workshop forward. Away is how long nobody was here, in seconds; anything
        /// above the cap is simply gone, and that is the honest answer to a computer that was
        /// off for a week.
        /// </summary>
        public static Result Run(CompanyState company, ContentDatabase content, double away,
                                 Production.IBeltEnds ends = null)
        {
            var result = new Result();
            if (company == null || content == null || away <= 0.0) return result;

            double seconds = away > MaxSeconds ? MaxSeconds : away;
            long ticks = (long)(seconds * SimClock.TicksPerSecond);
            if (ticks < 1) return result;

            int before = Pieces(company);

            company.Factory.PowerSupply = company.PowerSupply;

            // The same loop a normal second takes: machines, then transport, one tick at a
            // time. A night that ran through a different path would be a different game.
            for (long i = 0; i < ticks; i++)
            {
                company.Hands.Step(company, content, 1);
                company.Landings.Step(company, content, 1);
                Economy.Shipping.Step(company, content, 1);
                company.Factory.Step(content, 1);
                company.Conveyors.Step(content, company.Factory, ends, 1);
            }

            company.Clock.AdvanceSeconds(seconds);
            company.Trees.Step(company.Clock.Tick);

            // The machines had this time, the people did not. No deadline runs out overnight.
            company.Orders.Pause(ticks);

            result.Seconds = seconds;
            result.Made = Pieces(company) - before;
            return result;
        }

        /// <summary>
        /// Everything lying in the machines, on the transport and in the box. Counted before
        /// and after, so the line the player reads is a real number and not an estimate.
        /// </summary>
        static int Pieces(CompanyState company)
        {
            int sum = company.Store.TotalItems;

            for (int i = 0; i < company.Factory.Count; i++)
            {
                var machine = company.Factory.At(i);
                sum += machine.Output.TotalItems;
            }

            foreach (var belt in company.Conveyors.All)
                for (int i = 0; i < belt.Load.Count; i++)
                    sum += belt.Load[i].Count;

            return sum;
        }
    }
}
