using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Saves;
using WoodWorkshop.Core.Simulation;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// Moving prices. They have to move enough to be worth looking at, stay inside their frame,
    /// and come out of the clock alone, because a save that rerolled them would be a slot
    /// machine.
    /// </summary>
    public sealed class MarketTests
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
        public void DerPreisBleibtInSeinemRahmen()
        {
            foreach (var pair in _content.Items)
                for (long round = 0; round < 200; round++)
                {
                    float factor = Market.Mood(pair.Key, round);

                    Assert.GreaterOrEqual(factor, Market.Low, pair.Key + " faellt unter den Rahmen");
                    Assert.LessOrEqual(factor, Market.High, pair.Key + " steigt ueber den Rahmen");
                }
        }

        /// <summary>
        /// Two runs of the same round give the same price, and a new round gives a different
        /// one. A market that never moved would be a fixed price with extra words.
        /// </summary>
        [Test]
        public void DerselbeTaktGibtDenselbenPreis()
        {
            for (long round = 0; round < 50; round++)
                Assert.AreEqual(Market.Mood("dowel_8x40", round), Market.Mood("dowel_8x40", round),
                                "Derselbe Takt gibt zwei Preise");

            int moved = 0;
            for (long round = 1; round < 50; round++)
                if (Market.Mood("dowel_8x40", round) != Market.Mood("dowel_8x40", round - 1)) moved++;

            Assert.Greater(moved, 40, "Der Preis bewegt sich kaum");
        }

        /// <summary>Two kinds do not move together: the trade is not one mood.</summary>
        [Test]
        public void ZweiWarenBewegenSichNichtGleich()
        {
            int same = 0;
            for (long round = 0; round < 50; round++)
                if (Market.Mood("dowel_8x40", round) == Market.Mood("board", round)) same++;

            Assert.Less(same, 5, "Alle Waren haben denselben Preis");
        }

        /// <summary>
        /// Dumping the same thing pushes its price down, and only its own. That is the choice
        /// the market is there for.
        /// </summary>
        [Test]
        public void WerAllesAufEinmalAbgibtBekommtWeniger()
        {
            var market = _company.Market;
            float before = market.Factor("dowel_8x40", _company.Clock);
            float other = market.Factor("board", _company.Clock);

            market.Took("dowel_8x40", Market.GlutPieces);

            Assert.Less(market.Factor("dowel_8x40", _company.Clock), before, "Der Preis haelt");
            Assert.AreEqual(before / 2f, market.Factor("dowel_8x40", _company.Clock), 0.01f,
                            "Die Haelfte ist nicht die Haelfte");
            Assert.AreEqual(other, market.Factor("board", _company.Clock), "Das Brett wird mitgezogen");

            market.Took("dowel_8x40", Market.GlutPieces * 100);
            Assert.GreaterOrEqual(market.Factor("dowel_8x40", _company.Clock), Market.Floor,
                                  "Der Preis faellt unter den Boden");
        }

        /// <summary>A glutted price comes back by itself if the pile is left alone.</summary>
        [Test]
        public void DerPreisErholtSichVonAllein()
        {
            var market = _company.Market;
            market.Took("dowel_8x40", Market.GlutPieces * 4);

            int sold = market.Glut("dowel_8x40");

            for (int i = 0; i < 4; i++)
            {
                _company.Clock.AdvanceSeconds(Market.RoundSeconds);
                market.Refresh(_company.Clock);
            }

            Assert.Less(market.Glut("dowel_8x40"), sold, "Die Menge steht noch");
            Assert.AreEqual(sold / 16, market.Glut("dowel_8x40"), 1, "Sie faellt nicht je Runde um die Haelfte");

            for (int i = 0; i < 12; i++)
            {
                _company.Clock.AdvanceSeconds(Market.RoundSeconds);
                market.Refresh(_company.Clock);
            }

            Assert.AreEqual(0, market.Glut("dowel_8x40"), "Der Handel vergisst nie");
        }

        /// <summary>
        /// A hundred pieces are worth a hundred times one piece, because rounding happens once
        /// at the end and not per piece.
        /// </summary>
        [Test]
        public void HundertStueckSindHundertmalEins()
        {
            var key = new ItemKey("dowel_8x40", "spruce");

            var one = _company.Market.Value(key, _content, _company.Clock, 1);
            var lot = _company.Market.Value(key, _content, _company.Clock, 100);

            Assert.AreEqual(one.Cents * 100, lot.Cents, 100, "Das Runden frisst Geld");
            Assert.AreEqual(Money.Zero.Cents, _company.Market.Value(key, _content, _company.Clock, 0).Cents);
        }

        [Test]
        public void DerHandelUeberlebtDenSpielstand()
        {
            _company.Market.Took("dowel_8x40", 900);
            _company.Clock.AdvanceSeconds(Market.RoundSeconds * 3);
            _company.Market.Refresh(_company.Clock);

            var back = SaveMapper.FromSave(SaveMapper.ToSave(_company), _content);

            Assert.AreEqual(_company.Market.Round, back.Market.Round, "Die Runde ist weg");
            Assert.AreEqual(_company.Market.Glut("dowel_8x40"), back.Market.Glut("dowel_8x40"),
                            "Was abgenommen wurde, ist vergessen");
            Assert.AreEqual(_company.Market.Factor("dowel_8x40", _company.Clock),
                            back.Market.Factor("dowel_8x40", back.Clock),
                            "Der Preis ist nach dem Laden ein anderer");
        }

        /// <summary>
        /// A round is two hours, and the price stands for all of it. Prices that changed every
        /// minute would be noise.
        /// </summary>
        [Test]
        public void EineRundeStehtZweiStunden()
        {
            float start = _company.Market.Factor("dowel_8x40", _company.Clock);

            _company.Clock.AdvanceSeconds(Market.RoundSeconds - 60.0);
            Assert.AreEqual(start, _company.Market.Factor("dowel_8x40", _company.Clock),
                            "Der Preis bewegt sich mitten in der Runde");

            _company.Clock.AdvanceSeconds(120.0);
            Assert.AreEqual(1, Market.RoundOf(_company.Clock), "Die naechste Runde faengt nicht an");
        }
    }
}
