using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Production;
using WoodWorkshop.Core.Saves;
using WoodWorkshop.Core.Simulation;
using WoodWorkshop.Core.World;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// The wood: where it stands, who may work it, and the chain that gets logs out of it
    /// without anybody walking. The seed is the whole contract, so most of this is about one
    /// number giving the same forest twice.
    /// </summary>
    public sealed class ForestTests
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

        [Test]
        public void DieselbeSaatGibtDenselbenWald()
        {
            var one = Forest.Lay(7, _content);
            var two = Forest.Lay(7, _content);

            Assert.AreEqual(one.Count, two.Count, "Verschieden viele Stücke");

            for (int i = 0; i < one.Count; i++)
            {
                Assert.AreEqual(one.At(i).Id, two.At(i).Id, "Andere Kennung");
                Assert.AreEqual(one.At(i).X, two.At(i).X, 0.0001f, "Andere Stelle");
                Assert.AreEqual(one.At(i).Z, two.At(i).Z, 0.0001f, "Andere Stelle");
                Assert.AreEqual(one.At(i).Trees, two.At(i).Trees, "Andere Zahl Bäume");
            }
        }

        [Test]
        public void EineAndereSaatGibtEinenAnderenWald()
        {
            var one = Forest.Lay(7, _content);
            var two = Forest.Lay(8, _content);

            bool moved = false;
            for (int i = 0; i < one.Count && i < two.Count; i++)
                if (System.Math.Abs(one.At(i).X - two.At(i).X) > 0.5f) moved = true;

            Assert.IsTrue(moved, "Der Wald steht bei jeder Saat gleich");
        }

        [Test]
        public void JedesStueckLiegtInSeinemBand()
        {
            var forest = Forest.Lay(3, _content);
            Assert.Greater(forest.Count, 3, "Zu wenige Stücke Wald");

            for (int i = 0; i < forest.Count; i++)
            {
                var stand = forest.At(i);
                var band = _content.Sector(stand.SectorId);

                Assert.IsNotNull(band, "Stück ohne Band: " + stand.Id);
                Assert.GreaterOrEqual(stand.Away, band.Inner - 0.01f, stand.Id + " liegt zu nah");
                Assert.LessOrEqual(stand.Away, band.Outer + 0.01f, stand.Id + " liegt zu weit");
                Assert.Greater(stand.Woods.Count, 0, stand.Id + " hat kein Holz");
            }
        }

        [Test]
        public void KeinStueckLiegtInDerZufahrt()
        {
            for (int seed = 1; seed < 12; seed++)
            {
                var forest = Forest.Lay(seed, _content);

                for (int i = 0; i < forest.Count; i++)
                {
                    var stand = forest.At(i);
                    bool inLane = stand.Z < 0f && stand.Z > -16f && stand.X > -9f && stand.X < 9f;

                    Assert.IsFalse(inLane, "Saat " + seed + ": " + stand.Id + " steht in der Zufahrt");
                }
            }
        }

        [Test]
        public void OhneRechtKeinSammelplatz()
        {
            var stand = Locked();
            Assert.IsNotNull(stand, "Kein Stück Wald braucht ein Recht");

            _company.Wallet.Earn(Money.FromEuro(5000));

            string note;
            Assert.IsFalse(_company.BuildLanding(stand.Id, out note), "Gebaut ohne Recht");
            Assert.AreEqual("forest.noright", note);
        }

        [Test]
        public void MitRechtUndGeldStehtDerSammelplatz()
        {
            var stand = _company.Forest.At(0);

            _company.Wallet.Earn(Money.FromEuro(5000));

            string note;
            Assert.IsTrue(_company.BuildLanding(stand.Id, out note), note);
            Assert.IsNotNull(_company.Landings.Of(stand.Id), "Kein Sammelplatz");

            Assert.IsFalse(_company.BuildLanding(stand.Id, out note), "Zweimal gebaut");
            Assert.AreEqual("forest.hasland", note);
        }

        [Test]
        public void OhneSammelplatzKeinHarvester()
        {
            var stand = _company.Forest.At(0);
            _company.Wallet.Earn(Money.FromEuro(5000));

            string note;
            Assert.IsFalse(_company.BuyHarvester(stand.Id, out note), "Harvester ohne Platz");
            Assert.AreEqual("forest.noland", note);
        }

        [Test]
        public void DerHarvesterLegtStaemmeAufDenPlatz()
        {
            var landing = Working();

            int perLog = Forestry.TicksPerLog(_content);
            Run(perLog * 3);

            Assert.AreEqual(3, landing.Store.TotalItems, "Falsche Zahl Stämme");
            Assert.AreEqual(3, _company.TreesFelled, "Nicht mitgezählt");
        }

        [Test]
        public void EinVollerPlatzHaeltDenHarvesterAn()
        {
            var landing = Working();

            // Far more time than the landing has room for.
            Run(Forestry.TicksPerLog(_content) * 400);

            int room = Forestry.Slots * 99;
            Assert.LessOrEqual(landing.Store.TotalItems, room, "Mehr als Platz ist");

            int before = landing.Store.TotalItems;
            Run(Forestry.TicksPerLog(_content) * 10);

            Assert.AreEqual(before, landing.Store.TotalItems, "Läuft weiter, obwohl voll");
        }

        [Test]
        public void OhneHarvesterPassiertNichts()
        {
            var stand = _company.Forest.At(0);
            _company.Wallet.Earn(Money.FromEuro(5000));

            string note;
            _company.BuildLanding(stand.Id, out note);

            Run(Forestry.TicksPerLog(_content) * 5);

            Assert.AreEqual(0, _company.Landings.Of(stand.Id).Store.TotalItems, "Holz aus dem Nichts");
        }

        [Test]
        public void DerPlatzUeberstehtDenSpielstand()
        {
            var landing = Working();
            Run(Forestry.TicksPerLog(_content) * 2);

            _company.Reseed(5);
            var stand = _company.Forest.At(1);

            string note;
            _company.Wallet.Earn(Money.FromEuro(5000));
            _company.BuildLanding(stand.Id, out note);

            var data = SaveMapper.ToSave(_company);
            var back = SaveMapper.FromSave(data, _content);

            Assert.AreEqual(5, back.WorldSeed, "Saat verloren");
            Assert.AreEqual(_company.Landings.Count, back.Landings.Count, "Plätze verloren");

            var there = back.Landings.Of(stand.Id);
            Assert.IsNotNull(there, "Der Platz ist weg");

            _ = landing;
        }

        [Test]
        public void EinAlterSpielstandBekommtDieErsteSaat()
        {
            var data = SaveMapper.ToSave(_company);
            data.WorldSeed = 0;

            var back = SaveMapper.FromSave(data, _content);
            Assert.AreEqual(1, back.WorldSeed, "Keine erste Saat");
        }

        /// <summary>A patch whose band needs a right nobody bought.</summary>
        Stand Locked()
        {
            var forest = _company.Forest;

            for (int i = 0; i < forest.Count; i++)
            {
                var stand = forest.At(i);
                if (!string.IsNullOrEmpty(stand.Right) && !_company.IsUnlocked(stand.Right)) return stand;
            }

            return null;
        }

        /// <summary>A landing with a harvester on it, paid for.</summary>
        Landing Working()
        {
            var stand = _company.Forest.At(0);
            _company.Wallet.Earn(Money.FromEuro(5000));

            string note;
            Assert.IsTrue(_company.BuildLanding(stand.Id, out note), note);
            Assert.IsTrue(_company.BuyHarvester(stand.Id, out note), note);

            return _company.Landings.Of(stand.Id);
        }

        void Run(int ticks)
        {
            for (int i = 0; i < ticks; i++)
            {
                _company.Clock.Advance(1);
                _company.Landings.Step(_company, _content, 1);
            }
        }
    }
}
