using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Production;
using WoodWorkshop.Core.Saves;
using WoodWorkshop.Core.Simulation;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// Hired hands. One of them standing at a half automatic machine is the difference between
    /// a machine that waits for the player and a machine that runs, and the wage is what keeps
    /// that from being free.
    /// </summary>
    public sealed class HandsTests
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
            _company = new CompanyState(_content, Money.FromEuro(500));
        }

        Machine Press()
        {
            string note;
            var machine = _company.Factory.Place(_content, "briquette_press", 0f, 0f, 0f, out note);
            Assert.IsNotNull(machine, note);
            return machine;
        }

        void Run(int ticks)
        {
            for (int i = 0; i < ticks; i++)
            {
                _company.Hands.Step(_company, _content, 1);
                _company.Factory.Step(_content, 1);
            }
        }

        [Test]
        public void EinLehrlingHaeltDieHalbautomatischeMaschineAmLaufen()
        {
            var press = Press();
            _company.Store.Add(new ItemKey("sawdust"), 200);

            Run(200);
            Assert.AreEqual(0, _company.Store.CountOf(new ItemKey("briquette")),
                            "Die Presse arbeitet, obwohl niemand da ist");
            Assert.AreEqual(MachineStop.NoInput, press.Stop, "Die Presse holt sich selbst etwas");

            var hand = _company.Hands.Hire(_content.Crew("apprentice"), _company);
            Assert.IsNotNull(hand, "Niemand angestellt");
            Assert.IsTrue(_company.Hands.Post(hand.Id, 0, _company), "Nicht an die Maschine gestellt");

            Run(300);

            Assert.AreNotEqual(MachineStop.NoHand, press.Stop, "Die Presse wartet weiter auf eine Hand");
            Assert.Greater(_company.Store.CountOf(new ItemKey("briquette")), 0,
                           "Es kommt nichts in die Kiste");
        }

        /// <summary>
        /// The hand fetches out of the box and puts back into the box. That is the work a player
        /// would be doing, and it is the reason to pay somebody.
        /// </summary>
        [Test]
        public void EinLehrlingHoltUndBringtSelbst()
        {
            var press = Press();
            _company.Store.Add(new ItemKey("sawdust"), 100);

            var hand = _company.Hands.Hire(_content.Crew("journeyman"), _company);
            _company.Hands.Post(hand.Id, 0, _company);

            Run(2);
            Assert.Greater(press.Input.CountOf(new ItemKey("sawdust")), 0, "Er holt nichts");
            Assert.Less(_company.Store.CountOf(new ItemKey("sawdust")), 100, "Die Kiste ist unberuehrt");

            Run(400);
            Assert.AreEqual(0, press.Output.TotalItems, "Er bringt nichts zurueck");
            Assert.Greater(_company.Store.CountOf(new ItemKey("briquette")), 0, "Nichts in der Kiste");
        }

        /// <summary>A cheap hand spoils pieces, a dear one hardly any.</summary>
        [Test]
        public void DerBilligeVerschneidetMehr()
        {
            Press();
            _company.Store.Add(new ItemKey("sawdust"), 400);

            var cheap = _company.Hands.Hire(_content.Crew("apprentice"), _company);
            _company.Hands.Post(cheap.Id, 0, _company);
            Run(600);

            var dear = new CompanyState(_content, Money.FromEuro(500));
            string note;
            dear.Factory.Place(_content, "briquette_press", 0f, 0f, 0f, out note);
            dear.Store.Add(new ItemKey("sawdust"), 400);

            var good = dear.Hands.Hire(_content.Crew("journeyman"), dear);
            dear.Hands.Post(good.Id, 0, dear);

            for (int i = 0; i < 600; i++)
            {
                dear.Hands.Step(dear, _content, 1);
                dear.Factory.Step(_content, 1);
            }

            Assert.Greater(cheap.Spoiled, 0, "Der Lehrling verschneidet nie etwas");
            Assert.Greater(cheap.Spoiled, good.Spoiled, "Der Geselle verschneidet nicht weniger");
        }

        /// <summary>
        /// Wages are due by the hour, and an hour of standing around costs the same as an hour
        /// of work. Without money somebody walks out, and the workshop is told.
        /// </summary>
        [Test]
        public void OhneLohnGehtErWieder()
        {
            var def = _content.Crew("apprentice");
            _company.Wallet.SetBalance(new Money(def.HirePriceCents + def.WageCentsPerHour));

            var hand = _company.Hands.Hire(def, _company);
            Assert.IsNotNull(hand);

            // The first hour is paid, the second is not.
            _company.Hands.Step(_company, _content, 3600 * SimClock.TicksPerSecond);
            Assert.AreEqual(1, _company.Hands.Count, "Die erste Stunde wurde nicht bezahlt");
            Assert.AreEqual(0, _company.Wallet.Balance.Cents, "Der Lohn ging nicht ab");

            _company.Hands.Step(_company, _content, 3600 * SimClock.TicksPerSecond);
            Assert.AreEqual(0, _company.Hands.Count, "Er bleibt ohne Lohn");
            Assert.AreEqual(1, _company.Unpaid, "Dass jemand ging, steht nirgends");
        }

        [Test]
        public void ZweiStehenNichtAnDerselbenMaschine()
        {
            Press();

            var one = _company.Hands.Hire(_content.Crew("apprentice"), _company);
            var two = _company.Hands.Hire(_content.Crew("apprentice"), _company);

            _company.Hands.Post(one.Id, 0, _company);
            _company.Hands.Post(two.Id, 0, _company);

            Assert.AreEqual(-1, one.Post, "Der erste steht noch da");
            Assert.AreEqual(0, two.Post);
            Assert.AreSame(two, _company.Hands.At(0));

            // A machine that does not exist is not a post.
            Assert.IsFalse(_company.Hands.Post(one.Id, 7, _company), "Er steht an einer Maschine ohne Platz");
        }

        /// <summary>
        /// Somebody let go stops being a pair of hands at once. A machine that kept running on
        /// a hand that left would pay for itself in ghosts.
        /// </summary>
        [Test]
        public void WerGehtHaeltNichtsMehrAmLaufen()
        {
            var press = Press();
            _company.Store.Add(new ItemKey("sawdust"), 200);

            var hand = _company.Hands.Hire(_content.Crew("apprentice"), _company);
            _company.Hands.Post(hand.Id, 0, _company);
            Run(50);

            Assert.IsTrue(press.Helper || press.Stop != MachineStop.NoHand, "Er stand nie da");
            Assert.IsTrue(_company.Hands.Fire(hand.Id), "Er laesst sich nicht gehen");

            Run(5);
            Assert.IsFalse(press.Helper, "Die Maschine haelt an einer Hand fest, die weg ist");
            Assert.AreEqual(MachineStop.NoHand, press.Stop, "Sie laeuft ohne jemanden weiter");
        }

        [Test]
        public void DieMannschaftUeberlebtDenSpielstand()
        {
            Press();

            var hand = _company.Hands.Hire(_content.Crew("journeyman"), _company);
            _company.Hands.Post(hand.Id, 0, _company);
            hand.Spoiled = 3;
            hand.Handled = 150;

            var back = SaveMapper.FromSave(SaveMapper.ToSave(_company), _content);
            var same = back.Hands.Find(hand.Id);

            Assert.IsNotNull(same, "Er ist weg");
            Assert.AreEqual("journeyman", same.Kind);
            Assert.AreEqual(0, same.Post, "Er steht nicht mehr an seiner Maschine");
            Assert.AreEqual(3, same.Spoiled, "Was er verschnitten hat, ist vergessen");
            Assert.AreEqual(hand.Name, same.Name);
        }

        /// <summary>
        /// The night shift is what hands are really for: eight hours at a machine that would
        /// otherwise wait for the player.
        /// </summary>
        [Test]
        public void DieSchichtLaeuftMitEinerBezahltenHand()
        {
            Press();
            _company.Store.Add(new ItemKey("sawdust"), 2000);

            var hand = _company.Hands.Hire(_content.Crew("journeyman"), _company);
            _company.Hands.Post(hand.Id, 0, _company);

            var shift = Shift.Run(_company, _content, 3600.0);

            Assert.AreEqual(3600.0, shift.Seconds, "Die Schicht lief nicht die Stunde");
            Assert.Greater(_company.Store.CountOf(new ItemKey("briquette")), 0,
                           "Die bezahlte Hand hat nichts gemacht");
        }
    }
}
