using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// Carrying together. Somebody at the other end of the trunk doubles what a person manages,
    /// and that is the whole rule: no handles, no ropes, just two people standing close enough
    /// to each other to take one thing between them.
    /// </summary>
    public sealed class ShoulderTests
    {
        ContentDatabase _content;

        [SetUp]
        public void SetUp()
        {
            var result = ContentLoader.LoadDirectory(
                System.IO.Path.Combine(TestPaths.ProjectRoot, "Assets", "StreamingAssets", "content"));

            Assert.IsFalse(result.HasErrors, string.Join(" | ", result.Issues));
            _content = result.Database;
        }

        static void Stand(CompanyState company, CrewMember one, float ax, float az,
                          CrewMember two, float bx, float bz)
        {
            company.Shoulders(new[] { one, two }, new[] { ax, bx }, new[] { az, bz });
        }

        /// <summary>Alone is one pair of hands, and one pair is what the pack was built for.</summary>
        [Test]
        public void AlleinTraegtManDasEinfache()
        {
            var company = new CompanyState(_content, Money.Zero);
            var me = company.Crew.Me;
            float alone = company.LimitFor(me);

            var guest = company.Crew.Make("guest", "Jana");
            guest.Seat = 1;

            Stand(company, me, 0f, 0f, guest, 20f, 0f);

            Assert.AreEqual(0, me.Helpers, "Jemand zwanzig Meter weiter fasst mit an");
            Assert.AreEqual(alone, company.LimitFor(me), 0.01f, "Die Last stimmt nicht mehr");
        }

        /// <summary>Within reach, the two of them carry twice as much.</summary>
        [Test]
        public void ZuZweitTraegtManDasDoppelte()
        {
            var company = new CompanyState(_content, Money.Zero);
            var me = company.Crew.Me;
            float alone = company.LimitFor(me);

            var guest = company.Crew.Make("guest", "Jana");
            guest.Seat = 1;

            Stand(company, me, 0f, 0f, guest, 1.5f, 0f);

            Assert.AreEqual(1, me.Helpers, "Niemand fasst mit an");
            Assert.AreEqual(1, guest.Helpers, "Es hilft nur einer von beiden");
            Assert.AreEqual(alone * 2f, company.LimitFor(me), 0.01f, "Zu zweit ist es nicht mehr");
        }

        /// <summary>
        /// A trunk weighs ten kilos and a fresh pack holds twelve, so the second trunk is the
        /// one that needs somebody else. That is the whole point of the rule.
        /// </summary>
        [Test]
        public void DerZweiteStammGehtNurZuZweit()
        {
            var company = new CompanyState(_content, Money.Zero);
            var me = company.Crew.Me;
            var log = new ItemKey("log", "spruce");

            Assert.AreEqual(0, company.PickUp(me, log, 1), "Der erste Stamm geht nicht");
            Assert.AreEqual(1, company.PickUp(me, log, 1), "Der zweite Stamm geht allein");

            var guest = company.Crew.Make("guest", "Jana");
            guest.Seat = 1;
            Stand(company, me, 0f, 0f, guest, 1f, 1f);

            Assert.AreEqual(0, company.PickUp(me, log, 1), "Zu zweit geht der zweite Stamm nicht");
        }

        /// <summary>A hired hand standing there takes the other end too.</summary>
        [Test]
        public void EinGeselleFasstAuchMitAn()
        {
            var company = new CompanyState(_content, Money.Zero);
            var me = company.Crew.Me;

            var def = _content.Crew("apprentice");
            Assert.IsNotNull(def, "apprentice fehlt in crew.json");

            company.Wallet.Earn(new Money(def.HirePriceCents));
            var hired = company.Hands.Hire(def, company);
            Assert.IsNotNull(hired, "Niemand angestellt");

            hired.X = 1f;
            hired.Z = 0f;

            company.Shoulders(new[] { me }, new[] { 0f }, new[] { 0f });
            Assert.AreEqual(1, me.Helpers, "Der Geselle steht daneben und tut nichts");

            hired.X = 9f;
            company.Shoulders(new[] { me }, new[] { 0f }, new[] { 0f });
            Assert.AreEqual(0, me.Helpers, "Der Geselle hilft quer durch die Halle");
        }

        /// <summary>Somebody who is not in the workshop at all helps nobody.</summary>
        [Test]
        public void WerNichtDaIstHilftNicht()
        {
            var company = new CompanyState(_content, Money.Zero);
            var me = company.Crew.Me;

            var gone = company.Crew.Make("gone", "Keno");
            gone.Seat = -1;

            Stand(company, me, 0f, 0f, gone, 0.5f, 0.5f);

            Assert.AreEqual(0, me.Helpers, "Ein Abwesender fasst mit an");
        }
    }
}
