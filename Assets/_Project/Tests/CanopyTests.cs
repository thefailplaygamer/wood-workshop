using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Production;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// The roofs in the yard. The whole point of the half metre grid is that two of them meet
    /// without a gap, so that is what is pinned down here: edge to edge counts as apart, a
    /// hand's width of overlap does not.
    /// </summary>
    [TestFixture]
    public class CanopyTests
    {
        static ContentDatabase Content()
        {
            var db = new ContentDatabase();

            db.Add(new CanopyDef { Id = "canopy_small", Name = "Klein", SizeX = 3f, SizeZ = 3f, PriceCents = 2200 });
            db.Add(new CanopyDef { Id = "canopy_large", Name = "Gross", SizeX = 6f, SizeZ = 4f, PriceCents = 5200 });

            return db;
        }

        [Test]
        public void AllesRastetAufDemHalbenMeter()
        {
            Assert.AreEqual(0f, Canopies.Snap(0.2f), 0.0001f);
            Assert.AreEqual(0.5f, Canopies.Snap(0.3f), 0.0001f);
            Assert.AreEqual(4.5f, Canopies.Snap(4.4f), 0.0001f);
            Assert.AreEqual(-2f, Canopies.Snap(-1.9f), 0.0001f);
        }

        [Test]
        public void EinDachLandetAufDemRaster()
        {
            var content = Content();
            var roofs = new Canopies();

            string note;
            var one = roofs.Put(content, "canopy_small", 2.37f, -5.11f, 0f, out note);

            Assert.IsNotNull(one, "Das Dach steht nicht: " + note);
            Assert.AreEqual(2.5f, one.X, 0.0001f);
            Assert.AreEqual(-5f, one.Z, 0.0001f);
        }

        [Test]
        public void KanteAnKanteGehtDurch()
        {
            var content = Content();
            var roofs = new Canopies();

            string note;
            Assert.IsNotNull(roofs.Put(content, "canopy_small", 0f, 0f, 0f, out note), note);

            // Three metres wide, so the next one starts exactly where this one ends.
            var next = roofs.Put(content, "canopy_small", 3f, 0f, 0f, out note);
            Assert.IsNotNull(next, "Kante an Kante wird abgewiesen: " + note);
            Assert.AreEqual(2, roofs.Count);

            // Half a metre closer and they lie on top of each other.
            Assert.IsNull(roofs.Put(content, "canopy_small", 5.5f, 0f, 0f, out note),
                          "Zwei Daecher stehen uebereinander");
            Assert.AreEqual("canopy.taken", note);
            Assert.AreEqual(2, roofs.Count);
        }

        [Test]
        public void NebeneinanderStoertNichts()
        {
            var content = Content();
            var roofs = new Canopies();

            string note;
            roofs.Put(content, "canopy_small", 0f, 0f, 0f, out note);

            Assert.IsNotNull(roofs.Put(content, "canopy_small", 0f, 3f, 0f, out note), note);
            Assert.IsNotNull(roofs.Put(content, "canopy_large", 4.5f, 3f, 0f, out note), note);
            Assert.AreEqual(3, roofs.Count);
        }

        [Test]
        public void DasDachDecktNurSeineFlaeche()
        {
            var content = Content();
            var roofs = new Canopies();

            string note;
            roofs.Put(content, "canopy_small", 0f, 0f, 0f, out note);

            Assert.IsTrue(roofs.Covers(content, 0f, 0f), "Die Mitte liegt nicht unter dem Dach");
            Assert.IsTrue(roofs.Covers(content, 1.4f, -1.4f), "Die Ecke liegt nicht unter dem Dach");
            Assert.IsFalse(roofs.Covers(content, 1.6f, 0f), "Neben dem Dach ist es trocken");
            Assert.IsFalse(roofs.Covers(content, 0f, 9f), "Neun Meter weiter ist es trocken");
        }

        [Test]
        public void EineVierteldrehungTauschtBreiteUndTiefe()
        {
            var content = Content();
            var def = content.Canopy("canopy_large");

            float wide, deep;
            Canopies.Span(def, 0f, out wide, out deep);
            Assert.AreEqual(6f, wide, 0.0001f);
            Assert.AreEqual(4f, deep, 0.0001f);

            Canopies.Span(def, 90f, out wide, out deep);
            Assert.AreEqual(4f, wide, 0.0001f);
            Assert.AreEqual(6f, deep, 0.0001f);
        }

        [Test]
        public void GekauftWirdMitGeldUndAbbauGibtDieHaelfteZurueck()
        {
            var content = Content();
            var company = new CompanyState(content, new Money(1000));

            string note;
            Assert.IsNull(company.Roof("canopy_small", 0f, 0f, 0f, out note), "Gekauft ohne Geld");
            Assert.AreEqual("canopy.poor", note);
            Assert.AreEqual(1000L, company.Wallet.Balance.Cents, "Das Geld ist trotzdem weg");

            company.Wallet.Earn(new Money(5000));
            var roof = company.Roof("canopy_small", 0f, 0f, 0f, out note);

            Assert.IsNotNull(roof, "Mit Geld geht es nicht: " + note);
            Assert.AreEqual(3800L, company.Wallet.Balance.Cents);

            Assert.IsTrue(company.Unroof(roof, out note), note);
            Assert.AreEqual(4900L, company.Wallet.Balance.Cents, "Der Abbau gibt nicht die Haelfte zurueck");
            Assert.AreEqual(0, company.Roofs.Count);
        }

        [Test]
        public void EinAbgewiesenesDachKostetNichts()
        {
            var content = Content();
            var company = new CompanyState(content, new Money(10000));

            string note;
            company.Roof("canopy_small", 0f, 0f, 0f, out note);
            long after = company.Wallet.Balance.Cents;

            Assert.IsNull(company.Roof("canopy_small", 0.5f, 0f, 0f, out note), "Zwei Daecher uebereinander");
            Assert.AreEqual(after, company.Wallet.Balance.Cents, "Das abgewiesene Dach wurde bezahlt");
        }

        [Test]
        public void DasNaechsteDachIstDasInReichweite()
        {
            var content = Content();
            var roofs = new Canopies();

            string note;
            var near = roofs.Put(content, "canopy_small", 0f, 0f, 0f, out note);
            var far = roofs.Put(content, "canopy_small", 0f, 9f, 0f, out note);

            Assert.AreSame(near, roofs.Nearest(1f, 1f, 6f));
            Assert.AreSame(far, roofs.Nearest(0f, 8f, 6f));
            Assert.IsNull(roofs.Nearest(0f, 30f, 6f), "Dreissig Meter weiter ist noch ein Dach in Reichweite");
        }
    }
}
