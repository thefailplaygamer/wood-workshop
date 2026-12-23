using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Saves;
using WoodWorkshop.Core.Simulation;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// The board by the door. Offers come up on their own, a taken order has a deadline that
    /// means something, and both sides of that promise are money and reputation.
    /// </summary>
    public sealed class OrderTests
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
        public void DieTafelSagtWorausDieWareEntsteht()
        {
            var wood = Origin.Of(new ItemKey("firewood", "spruce"), _company, _content);
            Assert.AreEqual("offcut", wood.From.ItemId);
            Assert.AreEqual("sawhorse", wood.Bench);

            var plain = Origin.Of(new ItemKey("dowel_8x40", "spruce"), _company, _content);
            Assert.AreEqual("blank", plain.From.ItemId);
            Assert.AreEqual("lathe", plain.Bench);

            // Any other size takes a drive, and what is sanded in goes fluted out.
            var thick = Origin.Of(new ItemKey("dowel_10x50", "spruce"), _company, _content);
            Assert.AreEqual("lathe_semi", thick.Machine.Id);

            var fluted = Origin.Of(new ItemKey("dowel_10x50", "spruce", Quality.Fluted), _company, _content);
            Assert.AreEqual(new ItemKey("dowel_10x50", null, Quality.Sanded), fluted.From);

            Assert.IsNull(Origin.Of(new ItemKey("log", "spruce"), _company, _content));
        }

        [Test]
        public void JederAuftragLaesstSichErklaeren()
        {
            foreach (var kind in _content.OrderKinds.Values)
                Assert.IsNotNull(Origin.Of(new ItemKey(kind.Item, null, kind.Quality), _company, _content), kind.Id);
        }

        /// <summary>Nobody fells twenty trees for the first order on the board.</summary>
        [Test]
        public void DieFuhreBrennholzFaelltNebenbeiAb()
        {
            var load = _content.OrderKinds["firewood_load"];
            var split = _content.Recipe("split_firewood").Output[0].Count;
            var offcuts = 0;
            foreach (var part in _content.Recipe("saw_log_by_hand").Output)
                if (part.Item == "offcut") offcuts = part.Count;

            Assert.LessOrEqual(load.Count + load.Spread, 8 * offcuts * split);
        }

        /// <summary>Runs the board forward, a quarter hour of game time at a time.</summary>
        void Wait(int quarters)
        {
            for (int i = 0; i < quarters; i++)
            {
                _company.Orders.Refresh(_company, _content);
                _company.Clock.AdvanceSeconds(15 * 60);
            }

            _company.Orders.Refresh(_company, _content);
        }

        [Test]
        public void DieTafelHaengtNichtMehrAlsVierAngeboteAus()
        {
            Wait(20);

            int open = 0;
            foreach (var order in _company.Orders.All) if (!order.Taken) open++;

            Assert.AreEqual(OrderBoard.Slots, open, "Die Tafel ist nicht voll geworden");
            Assert.LessOrEqual(open, OrderBoard.Slots, "Es haengen mehr Angebote als Plaetze");
        }

        /// <summary>
        /// An offer only asks for wood the firm may work. Teak before the right to fell it
        /// would be an order nobody can take.
        /// </summary>
        [Test]
        public void EinAngebotFragtNurNachErlaubtemHolz()
        {
            Wait(20);

            foreach (var order in _company.Orders.All)
            {
                if (string.IsNullOrEmpty(order.WoodId)) continue;

                Assert.IsTrue(_company.UnlockedWoods.Contains(order.WoodId),
                              order.Id + " fragt nach " + order.WoodId);
            }
        }

        /// <summary>
        /// Delivering pays and lifts the reputation, and it takes the goods out of the box.
        /// Half an order is not a delivery.
        /// </summary>
        [Test]
        public void EinGelieferterAuftragZahltUndHebtDenRuf()
        {
            Wait(2);

            var order = _company.Orders.All[0];
            Assert.IsTrue(_company.Orders.Take(order.Id, _company.Clock), "Der Auftrag wurde nicht angenommen");

            // Not quite enough is not enough.
            _company.Store.Add(order.Key, order.Count - 1);
            Assert.IsFalse(OrderBoard.Ready(order, _company), "Zu wenig gilt als fertig");
            Assert.IsFalse(_company.Orders.Hand(order.Id, _company), "Zu wenig wurde abgenommen");

            _company.Store.Add(order.Key, 1);

            long purse = _company.Wallet.Balance.Cents;
            int ruf = _company.Reputation;

            Assert.IsTrue(_company.Orders.Hand(order.Id, _company), "Der fertige Auftrag ging nicht durch");
            Assert.AreEqual(purse + order.PayCents, _company.Wallet.Balance.Cents, "Es gab kein Geld");
            Assert.AreEqual(ruf + order.Reputation, _company.Reputation, "Der Ruf ist nicht gestiegen");
            Assert.AreEqual(0, _company.Store.CountOf(order.Key), "Die Ware liegt noch in der Kiste");
            Assert.IsNull(_company.Orders.Find(order.Id), "Der Auftrag haengt noch an der Tafel");
        }

        /// <summary>
        /// A missed deadline costs the reputation it would have paid. An offer nobody took
        /// costs nothing, it was never a promise.
        /// </summary>
        [Test]
        public void EineVersaeumteFristKostetRuf()
        {
            Wait(2);

            var taken = _company.Orders.All[0];
            _company.Orders.Take(taken.Id, _company.Clock);

            int cost = taken.Reputation;
            _company.Reputation = 10;

            _company.Clock.AdvanceSeconds(48 * 3600);
            _company.Orders.Refresh(_company, _content);

            Assert.AreEqual(10 - cost, _company.Reputation, "Die Frist war umsonst");
            Assert.IsNull(_company.Orders.Find(taken.Id), "Der verfallene Auftrag haengt noch da");
        }

        /// <summary>
        /// The better kinds of order need a name first. With no reputation nothing turns up
        /// that asks for waxed dowels.
        /// </summary>
        [Test]
        public void DieBesserenAuftraegeBrauchenEinenRuf()
        {
            Wait(30);

            foreach (var order in _company.Orders.All)
                Assert.AreNotEqual(Quality.Waxed, order.Grade,
                                   "Ein gewachster Auftrag kommt ohne Ruf");

            var known = new CompanyState(_content, Money.FromEuro(0)) { Reputation = 40 };
            for (int i = 0; i < 60; i++)
            {
                known.Orders.Refresh(known, _content);
                known.Clock.AdvanceSeconds(15 * 60);
            }

            bool better = false;
            foreach (var order in known.Orders.All)
                if (order.Grade != Quality.None || order.Item != "dowel_8x40") better = true;

            Assert.IsTrue(better, "Mit Ruf kommt nichts Besseres");
        }

        /// <summary>
        /// The board survives a save, deadline and all. An order that came back as a fresh
        /// offer would be a way to print money.
        /// </summary>
        [Test]
        public void DieTafelUeberlebtDenSpielstand()
        {
            Wait(4);
            var order = _company.Orders.All[0];
            _company.Orders.Take(order.Id, _company.Clock);
            _company.Reputation = 7;

            var back = SaveMapper.FromSave(SaveMapper.ToSave(_company), _content);
            var same = back.Orders.Find(order.Id);

            Assert.AreEqual(7, back.Reputation, "Der Ruf ist weg");
            Assert.IsNotNull(same, "Der Auftrag ist weg");
            Assert.IsTrue(same.Taken, "Er gilt nicht mehr als angenommen");
            Assert.AreEqual(order.Due, same.Due, "Die Frist ist eine andere");
            Assert.AreEqual(order.PayCents, same.PayCents, "Der Preis ist ein anderer");
            Assert.AreEqual(_company.Orders.All.Count, back.Orders.All.Count,
                            "Die Tafel haengt anders als vorher");
        }

        /// <summary>
        /// Two boards out of the same clock write the same offers. Anything else and a save
        /// would be a reroll.
        /// </summary>
        [Test]
        public void ZweiTafelnAusDerselbenUhrSindGleich()
        {
            var one = new CompanyState(_content, Money.FromEuro(0));
            var two = new CompanyState(_content, Money.FromEuro(0));

            for (int i = 0; i < 10; i++)
            {
                one.Orders.Refresh(one, _content);
                two.Orders.Refresh(two, _content);
                one.Clock.AdvanceSeconds(15 * 60);
                two.Clock.AdvanceSeconds(15 * 60);
            }

            Assert.AreEqual(one.Orders.All.Count, two.Orders.All.Count);

            for (int i = 0; i < one.Orders.All.Count; i++)
            {
                Assert.AreEqual(one.Orders.All[i].Item, two.Orders.All[i].Item);
                Assert.AreEqual(one.Orders.All[i].Count, two.Orders.All[i].Count);
                Assert.AreEqual(one.Orders.All[i].WoodId, two.Orders.All[i].WoodId);
            }
        }

        /// <summary>An order pays better than carrying the same goods to the stand.</summary>
        [Test]
        public void EinAuftragZahltBesserAlsDerStand()
        {
            Wait(2);

            foreach (var order in _company.Orders.All)
            {
                var plain = Pricing.ValueOf(order.Key, _content, order.Count);
                Assert.Greater(order.PayCents, plain.Cents, order.Id + " zahlt nicht besser als der Stand");
            }
        }
    }
}
