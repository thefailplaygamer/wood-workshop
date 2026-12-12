using NUnit.Framework;
using WoodWorkshop.Core.Economy;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// The two numbers in the picture: how much the workshop finishes in an hour, and how much
    /// of that happens without anybody standing there.
    /// </summary>
    public class TallyTests
    {
        [Test]
        public void EineStundeArbeitErgibtDieStundenrate()
        {
            var tally = new Tally();

            for (int minute = 0; minute < 60; minute++)
                tally.Made(minute * 60.0, 5, false);

            Assert.AreEqual(300f, tally.PerHour(3599.0), 1f);
        }

        /// <summary>Ten minutes in, the hour is not over, and the rate still has to say something.</summary>
        [Test]
        public void EinKurzerLaufWirdAufDieStundeGerechnet()
        {
            var tally = new Tally();

            for (int minute = 0; minute < 10; minute++)
                tally.Made(minute * 60.0, 2, false);

            Assert.AreEqual(120f, tally.PerHour(599.0), 5f);
        }

        [Test]
        public void HandarbeitZaehltGegenDenAnteilOhneDich()
        {
            var tally = new Tally();

            tally.Made(10.0, 3, true);
            tally.Made(20.0, 1, false);

            Assert.AreEqual(4, tally.Total(30.0));
            Assert.AreEqual(0.25f, tally.Alone(30.0), 0.001f);
        }

        [Test]
        public void WasAelterIstAlsDasFensterFaelltRaus()
        {
            var tally = new Tally();
            tally.Made(0.0, 100, false);

            Assert.AreEqual(100, tally.Total(60.0));
            Assert.AreEqual(0, tally.Total(3700.0));
            Assert.IsFalse(tally.Any(3700.0));
        }

        /// <summary>A loaded save puts the clock back, and an hour of someone else's work would lie.</summary>
        [Test]
        public void EineUhrDieZurueckspringtWischtAlles()
        {
            var tally = new Tally();
            tally.Made(1800.0, 50, false);

            Assert.AreEqual(50, tally.Total(1800.0));
            Assert.AreEqual(0, tally.Total(60.0));
        }

        [Test]
        public void OhneArbeitGibtEsKeineRateUndKeinenAnteil()
        {
            var tally = new Tally();

            Assert.AreEqual(0f, tally.PerHour(500.0), 0.001f);
            Assert.AreEqual(0f, tally.Alone(500.0), 0.001f);
            Assert.IsFalse(tally.Any(500.0));
        }
    }
}
