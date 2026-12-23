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
    /// Hired hands. One of them at a half automatic machine is the difference between a machine
    /// that waits for the player and a machine that runs, the wage is what keeps that from being
    /// free, and the walking is what keeps it from being free of thought.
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

        Machine Press(float x = 0f, float z = 0f)
        {
            string note;
            var machine = _company.Factory.Place(_content, "briquette_press", x, z, 0f, out note);
            Assert.IsNotNull(machine, note);
            return machine;
        }

        Apprentice Posted(string kind = "apprentice", int machine = 0)
        {
            var hand = _company.Hands.Hire(_content.Crew(kind), _company);
            Assert.IsNotNull(hand, "Niemand angestellt");
            Assert.IsTrue(_company.Hands.Post(hand.Id, machine, _company), "Nicht an die Maschine gestellt");
            return hand;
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
        public void OhneJemandenArbeitetDieHalbautomatischeMaschineNicht()
        {
            var press = Press();
            _company.Store.Add(new ItemKey("sawdust"), 200);

            Run(300);

            Assert.AreEqual(0, _company.Store.CountOf(new ItemKey("briquette")),
                            "Die Presse arbeitet, obwohl niemand da ist");
            Assert.AreEqual(MachineStop.NoInput, press.Stop, "Die Presse holt sich selbst etwas");
        }

        /// <summary>
        /// The frame in the yard is a store of its own, so a hand at the saw goes out there for
        /// a log and leaves the box alone.
        /// </summary>
        [Test]
        public void EinLehrlingHoltStaemmeVomStapelImHof()
        {
            string note;
            var saw = _company.Factory.Place(_content, "log_bandsaw", 0f, 0f, 0f, out note);
            Assert.IsNotNull(saw, note);

            _company.Pile.Add(new ItemKey("log", "spruce"), 6);
            Posted();

            Run(1200);

            Assert.Less(_company.Pile.TotalItems, 6, "Vom Stapel holt niemand etwas");
            Assert.Greater(_company.Store.TotalItems + saw.Output.TotalItems, 0,
                           "Aus den Staemmen vom Stapel wird nichts");
            Assert.AreEqual(0, _company.Store.CountOf(new ItemKey("log", "spruce")),
                            "Staemme vom Stapel landen in der Kiste");
        }

        /// <summary>
        /// The whole round: walk to the box, carry the dust over, put it in, be the hand the
        /// press waits for, and carry the briquettes back.
        /// </summary>
        [Test]
        public void EinLehrlingLaeuftHinUndHerUndDieMaschineLaeuft()
        {
            var press = Press();
            _company.Store.Add(new ItemKey("sawdust"), 300);

            var hand = Posted();

            bool stood = false;
            bool fetched = false;

            for (int i = 0; i < 2000; i++)
            {
                _company.Hands.Step(_company, _content, 1);

                // The hand is only on the machine between the two steps: the factory clears it
                // again at the end of its own tick.
                if (press.Helper) stood = true;

                _company.Factory.Step(_content, 1);

                if (press.Input.TotalItems > 0) fetched = true;
            }

            Assert.IsTrue(stood, "Er stand nie an der Presse");
            Assert.IsTrue(fetched, "Er hat nie etwas hergebracht");
            Assert.Less(_company.Store.CountOf(new ItemKey("sawdust")), 300, "Die Kiste ist unberuehrt");
            Assert.Greater(_company.Store.CountOf(new ItemKey("briquette")), 0, "Nichts kommt zurueck");
            Assert.Greater(hand.Handled, 0, "Er hat nichts angefasst");
        }

        /// <summary>
        /// While somebody is away fetching, the machine is on its own. That is the reason a
        /// machine fed by a belt is worth more than a machine fed by a person.
        /// </summary>
        [Test]
        public void WerUnterwegsIstHaeltNichtsAmLaufen()
        {
            var press = Press();
            _company.Store.Add(new ItemKey("sawdust"), 300);

            Posted();

            int away = 0;
            for (int i = 0; i < 1200; i++)
            {
                _company.Hands.Step(_company, _content, 1);
                if (!press.Helper) away++;

                _company.Factory.Step(_content, 1);
            }

            Assert.Greater(away, 0, "Er ist nie unterwegs, er steht nur da");
            Assert.Less(away, 1200, "Er kommt nie an der Presse an");
        }

        /// <summary>A cheap hand spoils pieces, a dear one hardly any.</summary>
        [Test]
        public void DerBilligeVerschneidetMehr()
        {
            Press();
            _company.Store.Add(new ItemKey("sawdust"), 2000);

            var cheap = Posted();
            Run(4000);

            var dear = new CompanyState(_content, Money.FromEuro(500));
            string note;
            dear.Factory.Place(_content, "briquette_press", 0f, 0f, 0f, out note);
            dear.Store.Add(new ItemKey("sawdust"), 2000);

            var good = dear.Hands.Hire(_content.Crew("journeyman"), dear);
            dear.Hands.Post(good.Id, 0, dear);

            for (int i = 0; i < 4000; i++)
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

        /// <summary>
        /// What somebody carries belongs to the firm. Whoever leaves puts it down in the box
        /// instead of taking it home.
        /// </summary>
        [Test]
        public void WerGehtLegtAbWasErTraegt()
        {
            Press();
            _company.Store.Add(new ItemKey("sawdust"), 100);

            var hand = Posted();

            int safety = 0;
            while (hand.Carried == 0 && safety++ < 2000) Run(1);

            Assert.Greater(hand.Carried, 0, "Er hat nie etwas in den Armen");

            int carried = hand.Carried;
            int inStore = _company.Store.CountOf(hand.Load);

            Assert.IsTrue(_company.Hands.Fire(hand.Id, _company), "Er laesst sich nicht gehen");
            Assert.AreEqual(inStore + carried, _company.Store.CountOf(hand.Load),
                            "Was er trug, ist mit ihm verschwunden");
        }

        [Test]
        public void ZweiStehenNichtAnDerselbenMaschine()
        {
            Press();

            var one = Posted();
            var two = Posted();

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
            _company.Store.Add(new ItemKey("sawdust"), 300);

            var hand = Posted();

            int safety = 0;
            bool stood = false;

            while (!stood && safety++ < 2000)
            {
                _company.Hands.Step(_company, _content, 1);
                stood = press.Helper;
                _company.Factory.Step(_content, 1);
            }

            Assert.IsTrue(stood, "Er stand nie an der Presse");
            Assert.IsTrue(_company.Hands.Fire(hand.Id, _company), "Er laesst sich nicht gehen");

            _company.Hands.Step(_company, _content, 1);
            Assert.IsFalse(press.Helper, "Die Maschine haelt an einer Hand fest, die weg ist");
        }

        [Test]
        public void DieMannschaftUeberlebtDenSpielstand()
        {
            Press();

            var hand = Posted("journeyman");
            hand.Spoiled = 3;
            hand.Handled = 150;
            hand.X = 1.5f;
            hand.Z = -2.5f;
            hand.Load = new ItemKey("sawdust");
            hand.Carried = 11;

            var back = SaveMapper.FromSave(SaveMapper.ToSave(_company), _content);
            var same = back.Hands.Find(hand.Id);

            Assert.IsNotNull(same, "Er ist weg");
            Assert.AreEqual("journeyman", same.Kind);
            Assert.AreEqual(0, same.Post, "Er steht nicht mehr an seiner Maschine");
            Assert.AreEqual(3, same.Spoiled, "Was er verschnitten hat, ist vergessen");
            Assert.AreEqual(hand.Name, same.Name);
            Assert.AreEqual(1.5f, same.X, 0.01f, "Er steht woanders");
            Assert.AreEqual(11, same.Carried, "Was er trug, ist weg");
            Assert.AreEqual("sawdust", same.Load.ItemId);
        }

        /// <summary>
        /// The night shift is what hands are really for: eight hours at a machine that would
        /// otherwise wait for the player.
        /// </summary>
        [Test]
        public void DieSchichtLaeuftMitEinerBezahltenHand()
        {
            Press();
            _company.Store.Add(new ItemKey("sawdust"), 4000);

            Posted("journeyman");

            var shift = Shift.Run(_company, _content, 3600.0);

            Assert.AreEqual(3600.0, shift.Seconds, "Die Schicht lief nicht die Stunde");
            Assert.Greater(_company.Store.CountOf(new ItemKey("briquette")), 0,
                           "Die bezahlte Hand hat nichts gemacht");
        }

        /// <summary>
        /// A machine further from the box is served more slowly, because the way is longer.
        /// That is the whole reason the walking exists.
        /// </summary>
        [Test]
        public void DerWegKostetZeit()
        {
            var near = Press(1.0f, 1.0f);
            _company.Store.Add(new ItemKey("sawdust"), 400);
            var one = Posted();

            int closeTicks = 0;
            while (near.Input.TotalItems == 0 && closeTicks++ < 4000) Run(1);

            var far = new CompanyState(_content, Money.FromEuro(500));
            string note;
            var away = far.Factory.Place(_content, "briquette_press", -2.0f, 4.5f, 0f, out note);
            Assert.IsNotNull(away, note);

            far.Store.Add(new ItemKey("sawdust"), 400);
            var two = far.Hands.Hire(_content.Crew("apprentice"), far);
            far.Hands.Post(two.Id, 0, far);

            int farTicks = 0;
            while (away.Input.TotalItems == 0 && farTicks++ < 4000)
            {
                far.Hands.Step(far, _content, 1);
                far.Factory.Step(_content, 1);
            }

            Assert.Less(closeTicks, 4000, "Die nahe Presse wurde nie beliefert");
            Assert.Less(farTicks, 4000, "Die ferne Presse wurde nie beliefert");
            Assert.Greater(farTicks, closeTicks, "Der weitere Weg kostet nichts");
        }
    }
}
