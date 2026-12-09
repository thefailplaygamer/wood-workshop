using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Saves;
using WoodWorkshop.Core.Simulation;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// The ramp. It is the end of a line that nobody has to stand at, which means it must pay
    /// less than the counter and must not pay for anything twice.
    /// </summary>
    public sealed class ShippingTests
    {
        ContentDatabase _content;
        CompanyState _company;

        [SetUp]
        public void SetUp()
        {
            var result = ContentLoader.LoadDirectory(
                System.IO.Path.Combine(TestPaths.ProjectRoot, "Assets", "StreamingAssets", "content"));

            Assert.IsFalse(result.HasErrors, string.Join(" | ", result.Issues));
            _content = result.Database;
            _company = new CompanyState(_content, Money.FromEuro(0));
        }

        void Build()
        {
            _company.UnlockedUpgrades.Add(CompanyState.RampUpgrade);
            _company.Fitting();
        }

        [Test]
        public void OhneRampeGehtNichtsRaus()
        {
            var key = new ItemKey("dowel_8x40", "spruce");
            _company.Ramp.Add(key, 10);

            Shipping.Step(_company, _content, 300);

            Assert.AreEqual(10, _company.Ramp.CountOf(key), "Es geht ohne Rampe etwas raus");
            Assert.AreEqual(0, _company.Wallet.Balance.Cents, "Es gab Geld ohne Rampe");
        }

        [Test]
        public void WasAufDerRampeLiegtGehtRausUndWirdBezahlt()
        {
            Build();

            var key = new ItemKey("dowel_8x40", "spruce");
            _company.Ramp.Add(key, 10);

            var due = Shipping.Waiting(_company, _content);
            Assert.Greater(due.Cents, 0, "Die Rampe zahlt nichts");

            Shipping.Step(_company, _content, 10 * Shipping.TicksPerPiece);

            Assert.AreEqual(0, _company.Ramp.TotalItems, "Es liegt noch etwas da");
            Assert.AreEqual(10, _company.Shipped, "Es wurde nicht mitgezaehlt");
            Assert.AreEqual(due.Cents, _company.Wallet.Balance.Cents, 10,
                            "Bezahlt wurde etwas anderes als angeschrieben");
            Assert.AreEqual(_company.Wallet.Balance.Cents, _company.ShippedCents, 10);
        }

        /// <summary>
        /// The ramp pays less than the counter. If it did not, nobody would ever walk to the
        /// counter again, and the counter is the first thing the game teaches.
        /// </summary>
        [Test]
        public void DieRampeZahltWenigerAlsDerStand()
        {
            Build();

            var key = new ItemKey("dowel_8x40", "oak", Quality.Sanded);

            var counter = _company.Market.Value(key, _content, _company.Clock, 50);
            var ramp = Shipping.Pay(_company, _content, key, 50);

            Assert.Less(ramp.Cents, counter.Cents, "Die Rampe zahlt nicht weniger");
            Assert.Greater(ramp.Cents, counter.Cents / 2, "Die Rampe zahlt lachhaft wenig");
        }

        /// <summary>
        /// Pieces leave at a rate. A line that makes more than the ramp takes has to pile up,
        /// or the ramp would be an infinite drain with a lorry drawn on it.
        /// </summary>
        [Test]
        public void DieRampeNimmtNachUndNach()
        {
            Build();

            var key = new ItemKey("dowel_8x40", "spruce");
            _company.Ramp.Add(key, 20);

            Shipping.Step(_company, _content, Shipping.TicksPerPiece * 5);
            Assert.AreEqual(15, _company.Ramp.CountOf(key), "Die Rampe nimmt alles auf einmal");

            Shipping.Step(_company, _content, 1);
            Assert.AreEqual(15, _company.Ramp.CountOf(key), "Ein Takt reicht fuer ein Stueck");
        }

        /// <summary>What goes out over the ramp gluts the market like any other sale.</summary>
        [Test]
        public void WasRausgehtDruecktDenPreis()
        {
            Build();

            var key = new ItemKey("dowel_8x40", "spruce");
            _company.Ramp.Add(key, 40);

            float before = _company.Market.Factor("dowel_8x40", _company.Clock);
            Shipping.Step(_company, _content, 40 * Shipping.TicksPerPiece);

            Assert.AreEqual(40, _company.Market.Glut("dowel_8x40"), "Der Handel merkt es nicht");
            Assert.Less(_company.Market.Factor("dowel_8x40", _company.Clock), before,
                        "Der Preis haelt trotz Lieferung");
        }

        /// <summary>The night shift ships too: that is what makes the line worth building.</summary>
        [Test]
        public void DieSchichtVerladetAuch()
        {
            Build();

            _company.Ramp.Add(new ItemKey("dowel_8x40", "spruce"), 60);
            Shift.Run(_company, _content, 600.0);

            Assert.AreEqual(0, _company.Ramp.TotalItems, "Die Nacht hat nichts verladen");
            Assert.Greater(_company.Wallet.Balance.Cents, 0, "Die Nacht hat nichts gebracht");
        }

        [Test]
        public void DieRampeUeberlebtDenSpielstand()
        {
            Build();

            var key = new ItemKey("dowel_8x40", "birch");
            _company.Ramp.Add(key, 7);
            _company.Shipped = 120;
            _company.ShippedCents = 45678;

            var back = SaveMapper.FromSave(SaveMapper.ToSave(_company), _content);

            Assert.AreEqual(7, back.Ramp.CountOf(key), "Was auf der Rampe lag, ist weg");
            Assert.AreEqual(120, back.Shipped);
            Assert.AreEqual(45678, back.ShippedCents);
        }
    }
}
