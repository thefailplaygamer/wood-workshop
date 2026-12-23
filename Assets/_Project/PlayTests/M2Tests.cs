using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Game;
using WoodWorkshop.Net;

namespace WoodWorkshop.PlayTests
{
    /// <summary>
    /// The lobby inside the running game. A guest here is a real guest: it says hello, gets a
    /// seat and a body, and everything it does goes through the host.
    /// </summary>
    public class M2Tests
    {
        GameRuntime Runtime => GameRuntime.Instance;
        NetGame Net => NetGame.Instance;

        [UnitySetUp]
        public IEnumerator Prepare()
        {
            yield return null;
            Assert.IsNotNull(Runtime, "Das Spiel ist nicht gestartet");
            Assert.IsNotNull(Net, "Das Netz haengt nicht am Spiel");

            // The title screen is in front of the world on a real start. A test wants the
            // workshop, not the menu.
            GameFlow.Begin();

            Net.Close();
            Runtime.Company.Crew.ClearAll();
            Runtime.Company.Crew.Me.Seat = 0;
            Runtime.Company.Pack.Items.Clear();
            yield return null;
        }

        [TearDown]
        public void Pack()
        {
            if (Net != null) Net.Close();
        }

        /// <summary>
        /// Waits out a few network ticks. Counted in seconds and not in frames, because in
        /// batch mode a frame takes no time at all and ten hertz stay ten hertz.
        /// </summary>
        IEnumerator Beats(int count)
        {
            yield return new WaitForSeconds(count * 0.15f);
        }

        [UnityTest]
        public IEnumerator AGuestGetsABodyAndANameTag()
        {
            Net.HostInHere("Meister");
            Net.AddFakes(1);
            yield return Beats(3);

            var crowd = Object.FindObjectsByType<RemoteAvatar>(FindObjectsSortMode.None);
            Assert.AreEqual(1, crowd.Length, "Der Gast hat keinen Koerper");
            Assert.AreEqual(2, Runtime.Company.Crew.Online, "Die Mannschaft zaehlt falsch");
            StringAssert.Contains("Dummy", crowd[0].Name);
            Assert.IsNotNull(crowd[0].Actor, "Der Gast kann nichts anfassen");
            Assert.IsNotNull(crowd[0].Member, "Dem Gast gehoert kein Rucksack");
        }

        [UnityTest]
        public IEnumerator AGuestWalksAroundInsteadOfStandingStill()
        {
            Net.HostInHere("Meister");
            Net.AddFakes(1);
            yield return Beats(3);

            var avatar = Object.FindFirstObjectByType<RemoteAvatar>();
            Vector3 was = avatar.transform.position;
            yield return Beats(6);

            Assert.Greater((avatar.transform.position - was).magnitude, 0.2f,
                           "Der Gast steht wie angewurzelt");
        }

        /// <summary>
        /// The point of the whole thing: what a guest earns lands in the guest's pack, not in
        /// the host's. Two packs, two people.
        /// </summary>
        [UnityTest]
        public IEnumerator WhatAGuestPicksUpIsTheGuestsOwn()
        {
            Net.HostInHere("Meister");
            Net.AddFakes(1);
            yield return Beats(3);

            var avatar = Object.FindFirstObjectByType<RemoteAvatar>();
            int mine = Runtime.Company.Pack.Items.TotalItems;

            Assert.AreEqual(0, avatar.Actor.Carry.Add(new ItemKey("log", "spruce"), 1),
                            "Der Gast kann nichts tragen");

            Assert.AreEqual(1, avatar.Member.Pack.Items.TotalItems, "Der Stamm liegt woanders");
            Assert.AreEqual(mine, Runtime.Company.Pack.Items.TotalItems,
                            "Der Stamm ist im Rucksack des Hosts gelandet");
        }

        [UnityTest]
        public IEnumerator TheHostDoesWhatAGuestAsksFor()
        {
            Net.HostInHere("Meister");
            Net.AddFakes(1);
            yield return Beats(3);

            var avatar = Object.FindFirstObjectByType<RemoteAvatar>();
            var world = (IHostWorld)Net;

            world.Apply(avatar.Seat, new NetIntent(IntentKind.Select, null, 4));
            Assert.AreEqual(4, avatar.Member.Pack.Selected, "Die Hand hat nicht gewechselt");

            world.Apply(avatar.Seat, new NetIntent(IntentKind.HoldBegin, "sawhorse"));
            yield return null;
            world.Apply(avatar.Seat, new NetIntent(IntentKind.HoldEnd, "sawhorse"));
            yield return null;
        }

        /// <summary>A guest never opens a window on the host's screen.</summary>
        [UnityTest]
        public IEnumerator AGuestCannotOpenTheHostsCrate()
        {
            Net.HostInHere("Meister");
            Net.AddFakes(1);
            yield return Beats(3);

            if (Crate.Open != null) Crate.Open.Close();
            var avatar = Object.FindFirstObjectByType<RemoteAvatar>();
            var crate = WorldThings.Box();

            crate.Interact(avatar.Actor);

            Assert.IsNull(Crate.Open, "Die Kiste des Hosts ist aufgegangen");
            Assert.AreEqual(InputGate.State.Play, InputGate.Mode, "Der Host sitzt im Menue fest");
        }

        /// <summary>
        /// A guest without a fake behind it, standing exactly where the test wants it. The
        /// wandering straw men are no good for this, they walk out of reach mid-test.
        /// </summary>
        RemoteAvatar Guest(Vector3 at, int seat = 5)
        {
            var world = (IHostWorld)Net;
            world.Accept(seat, "jonas", "Jonas", "");
            world.Place(seat, new PlayerFrame { Id = seat, X = at.x, Y = at.y, Z = at.z });

            var all = Object.FindObjectsByType<RemoteAvatar>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
                if (all[i].Seat == seat)
                {
                    all[i].transform.position = at;

                    // Jonas was here in the test before, and kept what he had.
                    all[i].Member.Pack.Items.Clear();
                    return all[i];
                }

            return null;
        }

        [UnityTest]
        public IEnumerator AGuestPutsThingsInTheCrateByAsking()
        {
            Net.HostInHere("Meister");
            var crate = WorldThings.Box();
            var guest = Guest(crate.transform.position + new Vector3(0f, 0f, 1.2f));
            yield return null;

            guest.Member.Pack.Items.AddAt(0, new ItemKey("log", "spruce"), 1);
            int store = Runtime.Company.Store.TotalItems;

            // Out of slot zero of the pack, into slot three of the crate.
            int move = ((int)Holder.Pack << 24) | (0 << 16) | ((int)Holder.Store << 8) | 3;
            ((IHostWorld)Net).Apply(guest.Seat, new NetIntent(IntentKind.Shift, null, move, 0));

            Assert.AreEqual(store + 1, Runtime.Company.Store.TotalItems, "Der Stamm kam nicht an");
            Assert.AreEqual(1, Runtime.Company.Store.Slot(3).Count, "Er liegt im falschen Fach");
            Assert.AreEqual(0, guest.Member.Pack.Items.TotalItems, "Der Gast hat ihn noch");
        }

        /// <summary>A message costs nothing to send, so reach is checked where it matters.</summary>
        [UnityTest]
        public IEnumerator NobodyFillsTheCrateFromAcrossTheForest()
        {
            Net.HostInHere("Meister");
            var guest = Guest(new Vector3(0f, 0f, 40f));
            yield return null;

            guest.Member.Pack.Items.AddAt(0, new ItemKey("log", "spruce"), 1);
            int store = Runtime.Company.Store.TotalItems;

            int move = ((int)Holder.Pack << 24) | (0 << 16) | ((int)Holder.Store << 8) | 3;
            ((IHostWorld)Net).Apply(guest.Seat, new NetIntent(IntentKind.Shift, null, move, 0));

            Assert.AreEqual(store, Runtime.Company.Store.TotalItems, "Aus vierzig Metern eingelagert");
            Assert.AreEqual(1, guest.Member.Pack.Items.TotalItems, "Dem Gast fehlt sein Stamm");
        }

        [UnityTest]
        public IEnumerator AGuestBuysItsOwnAxe()
        {
            Net.HostInHere("Meister");
            var guest = Guest(Vector3.zero);
            yield return null;

            Runtime.Company.UnlockedUpgrades.Clear();
            Runtime.Company.Wallet.Earn(Money.FromEuro(50.0));
            int mine = Runtime.Company.Pack.Items.TotalItems;

            ((IHostWorld)Net).Apply(guest.Seat, new NetIntent(IntentKind.Buy, "sharp_axe"));

            Assert.AreEqual(1, guest.Member.Pack.Items.TotalItems, "Der Gast hat keine Axt");
            Assert.AreEqual("axe", guest.Member.Pack.Items.Slot(0).Key.ItemId);
            Assert.AreEqual(mine, Runtime.Company.Pack.Items.TotalItems,
                            "Die Axt liegt im Rucksack des Hosts");
        }

        /// <summary>
        /// The whole point of the lathe over the wire: a guest turns, the host cuts, and the
        /// host's own screen never notices.
        /// </summary>
        [UnityTest]
        public IEnumerator AGuestTurnsAtTheHostsLathe()
        {
            Net.HostInHere("Meister");
            var lathe = Object.FindFirstObjectByType<Lathe>();
            var guest = Guest(lathe.transform.position + new Vector3(0f, 0f, 1.2f));
            yield return null;

            guest.Member.Pack.Items.AddAt(0, new ItemKey("blank", "spruce"), 1);
            guest.Member.Pack.Selected = 0;

            var world = (IHostWorld)Net;
            world.Apply(guest.Seat, new NetIntent(IntentKind.Use, "lathe"));

            Assert.IsNotNull(lathe.Job, "Der Rohling liegt nicht auf der Bank");
            Assert.AreEqual(guest.Seat, lathe.Seat, "Die Bank gehoert dem Falschen");
            Assert.IsNull(Lathe.Active, "Das Minispiel ist beim Host aufgegangen");
            Assert.AreEqual(InputGate.State.Play, InputGate.Mode, "Der Host sitzt im Minispiel fest");
            Assert.AreEqual(0, guest.Member.Pack.Items.TotalItems, "Der Rohling ist noch im Rucksack");

            world.Apply(guest.Seat, new NetIntent(IntentKind.Wheel, "lathe", 1));
            Assert.Less(lathe.Job.Depth, lathe.Job.Start, "Das Mausrad des Gastes tut nichts");

            float before = lathe.Job.Radius[12];
            world.Apply(guest.Seat, new NetIntent(IntentKind.Guide, "lathe", 50000, 40000));
            Assert.Less(lathe.Job.Radius[12], before, "Der Gast nimmt kein Holz ab");

            // Nobody else may drive this piece.
            float mid = lathe.Job.Radius[12];
            world.Apply(9, new NetIntent(IntentKind.Guide, "lathe", 50000, 40000));
            Assert.AreEqual(mid, lathe.Job.Radius[12], "Ein Fremder drechselt mit");

            world.Apply(guest.Seat, new NetIntent(IntentKind.HoldEnd, "lathe"));
            Assert.IsNull(lathe.Job, "Die Bank bleibt belegt");
            Assert.AreEqual(1, guest.Member.Pack.Items.TotalItems, "Der Rohling kam nicht zurueck");
        }

        static Lathe Bench(string netId)
        {
            foreach (var bench in Object.FindObjectsByType<Lathe>(FindObjectsSortMode.None))
                if (bench.NetId == netId) return bench;

            return null;
        }

        /// <summary>
        /// The point of the second bench: two people turning at the same time, each on their
        /// own piece, and neither of them freeing the other one's bench.
        /// </summary>
        [UnityTest]
        public IEnumerator ZweiLeuteDrechselnNebeneinander()
        {
            Net.HostInHere("Meister");

            Runtime.Company.Wallet.Earn(Money.FromEuro(40.0));
            Assert.IsTrue(Shop.Buy("second_lathe"), "Der Kauf geht nicht durch");
            yield return null;

            var first = Bench("lathe");
            var second = Bench("lathe2");
            Assert.IsNotNull(second, "Keine zweite Bank");

            var guest = Guest(second.transform.position + new Vector3(0f, 0f, 1.2f));
            yield return null;

            guest.Member.Pack.Items.AddAt(0, new ItemKey("blank", "spruce"), 1);
            guest.Member.Pack.Selected = 0;

            Runtime.Company.Pack.Items.AddAt(0, new ItemKey("blank", "spruce"), 1);
            Runtime.Company.Pack.Selected = 0;
            Bootstrap.Player.transform.position = first.transform.position + new Vector3(0f, 0f, 1.2f);

            var world = (IHostWorld)Net;
            world.Apply(guest.Seat, new NetIntent(IntentKind.Use, "lathe2"));
            first.Begin(Bootstrap.Player);
            yield return null;

            Assert.IsNotNull(first.Job, "Die erste Bank ist leer");
            Assert.IsNotNull(second.Job, "Die zweite Bank ist leer");
            Assert.AreEqual(0, first.Seat, "Die erste Bank gehoert dem Falschen");
            Assert.AreEqual(guest.Seat, second.Seat, "Die zweite Bank gehoert dem Falschen");

            // The guest drives its own bench and leaves the other one alone.
            float before = first.Job.Radius[12];
            world.Apply(guest.Seat, new NetIntent(IntentKind.Wheel, "lathe2", 1));
            world.Apply(guest.Seat, new NetIntent(IntentKind.Guide, "lathe2", 50000, 40000));

            Assert.Less(second.Job.Radius[12], 1f, "Der Gast nimmt nichts ab");
            Assert.AreEqual(before, first.Job.Radius[12], "Der Gast drechselt am fremden Stueck");

            // One bench going free must not declare the workshop idle.
            world.Apply(guest.Seat, new NetIntent(IntentKind.HoldEnd, "lathe2"));
            Assert.IsNull(second.Job, "Die zweite Bank bleibt belegt");
            Assert.IsTrue(Lathe.Busy, "Die erste Bank zaehlt nicht mehr als Arbeit");

            first.Give();
            Assert.IsNull(first.Job, "Die erste Bank bleibt belegt");
            Assert.IsFalse(Lathe.Busy, "Die Werkstatt steht und meldet Arbeit");

            Runtime.Company.UnlockedUpgrades.Clear();
            Bootstrap.Rebuild();
            yield return null;
        }

        /// <summary>
        /// Whoever drops out leaves nothing locked: the piece goes back into their pack, and
        /// the machine they pushed can be pushed by somebody else.
        /// </summary>
        [UnityTest]
        public IEnumerator WerRausfliegtGibtAllesFrei()
        {
            Net.HostInHere("Meister");
            var lathe = Bench("lathe");
            var guest = Guest(lathe.transform.position + new Vector3(0f, 0f, 1.2f));
            yield return null;

            var member = guest.Member;
            member.Pack.Items.AddAt(0, new ItemKey("blank", "spruce"), 1);
            member.Pack.Selected = 0;

            var world = (IHostWorld)Net;
            world.Apply(guest.Seat, new NetIntent(IntentKind.Use, "lathe"));
            Assert.IsNotNull(lathe.Job);

            world.Forget(guest.Seat);
            Assert.IsNull(lathe.Job, "Die Bank bleibt fuer immer belegt");
            Assert.AreEqual(1, member.Pack.Items.TotalItems, "Der Rohling ist verloren");
            yield return null;
        }

        /// <summary>Two pairs of hands at one saw do not saw twice as fast, the second waits.</summary>
        [UnityTest]
        public IEnumerator AmSaegebockArbeitetNurEiner()
        {
            Net.HostInHere("Meister");
            var horse = (HandStation)NetThings.Find("sawhorse");
            var guest = Guest(horse.transform.position + new Vector3(0f, 0f, 1.2f));
            yield return null;

            guest.Member.Pack.Items.AddAt(0, new ItemKey("log", "spruce"), 1);
            guest.Member.Pack.Selected = 0;
            Runtime.Company.Pack.Items.Clear();
            Runtime.Company.Pack.Items.AddAt(0, new ItemKey("log", "spruce"), 1);
            Runtime.Company.Pack.Selected = 0;

            var world = (IHostWorld)Net;
            world.Apply(guest.Seat, new NetIntent(IntentKind.HoldBegin, "sawhorse"));
            Assert.AreEqual(guest.Seat, horse.Seat, "Der Gast steht nicht am Bock");
            Assert.IsFalse(horse.CanInteract(Bootstrap.Player), "Der Host saegt im selben Stamm");
            Assert.IsFalse(horse.Mine, "Der Host sieht den Takt des Gastes");

            // Two pulls in one message. The guest says they were a third of a second apart.
            float before = horse.Progress;
            world.Apply(guest.Seat, new NetIntent(IntentKind.Stroke, "sawhorse", -1, 351));
            world.Apply(guest.Seat, new NetIntent(IntentKind.Stroke, "sawhorse", 1, 351));
            Assert.IsFalse(horse.Stuck, "Die Saege verkantet, weil das Netz buendelt");
            Assert.Greater(horse.Progress, before);

            world.Forget(guest.Seat);
            Assert.AreEqual(-1, horse.Seat, "Der Bock bleibt belegt");
            Assert.IsTrue(horse.CanInteract(Bootstrap.Player));
            Runtime.Company.Pack.Items.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator EverySawhorseAndTreeHasAName()
        {
            Assert.IsNotNull(NetThings.Find("sawhorse"), "Der Saegebock heisst nicht sawhorse");
            Assert.IsNotNull(NetThings.Find("bench"), "Die Werkbank fehlt");
            Assert.IsNotNull(NetThings.Find("lathe"), "Die Drechselbank fehlt");
            Assert.IsNotNull(NetThings.Find("crate"), "Die Kiste fehlt");
            Assert.IsNotNull(NetThings.Find(GameRuntime.Instance.Company.Forest.Spots[0].Id), "Kein Baum traegt eine Nummer");
            yield return null;
        }

        [UnityTest]
        public IEnumerator LeavingTakesTheBodiesWithIt()
        {
            Net.HostInHere("Meister");
            Net.AddFakes(2);
            yield return Beats(3);

            Assert.AreEqual(2, Object.FindObjectsByType<RemoteAvatar>(FindObjectsSortMode.None).Length);

            Net.Close();
            yield return null;
            yield return null;

            Assert.AreEqual(0, Object.FindObjectsByType<RemoteAvatar>(FindObjectsSortMode.None).Length,
                            "Es stehen noch Leute herum");
            Assert.AreEqual(1, Runtime.Company.Crew.Online, "Die Mannschaft ist nicht gegangen");
        }

        /// <summary>
        /// The board hangs beside the door, it fills itself while the game runs, and an order
        /// the box can cover really turns into money.
        /// </summary>
        [UnityTest]
        public IEnumerator DieTafelNimmtEinenAuftragAnUndZahltIhnAus()
        {
            var board = Object.FindAnyObjectByType<Noticeboard>();
            Assert.IsNotNull(board, "Keine Tafel in der Halle");

            // A quarter hour of game time is one offer, and the runtime is what puts it up.
            Runtime.Company.Clock.AdvanceSeconds(15 * 60);
            Runtime.Advance(1);
            yield return null;

            Assert.Greater(Runtime.Company.Orders.All.Count, 0, "Die Tafel bleibt leer");
            StringAssert.Contains("[E]", board.Prompt(Bootstrap.Player));

            var order = Runtime.Company.Orders.All[0];
            Assert.IsTrue(Noticeboard.Take(order.Id), "Der Auftrag wurde nicht angenommen");

            Runtime.Company.Store.Add(order.Key, order.Count);
            long purse = Runtime.Company.Wallet.Balance.Cents;

            Assert.IsTrue(Noticeboard.Hand(order.Id), "Der fertige Auftrag ging nicht durch");
            Assert.AreEqual(purse + order.PayCents, Runtime.Company.Wallet.Balance.Cents,
                            "Es gab kein Geld");
            Assert.Greater(Runtime.Company.Reputation, 0, "Der Ruf ist nicht gestiegen");

            yield return null;
        }

        /// <summary>
        /// The ramp is built the moment it is bought, it stands in the yard, and what is laid
        /// on it leaves while the game runs.
        /// </summary>
        [UnityTest]
        public IEnumerator DieRampeStehtImHofUndVerladet()
        {
            Assert.IsNull(Object.FindAnyObjectByType<ShippingRamp>(), "Die Rampe steht ungekauft da");

            Runtime.Company.UnlockedUpgrades.Add(Core.CompanyState.RampUpgrade);
            Runtime.Company.Fitting();
            WorldBuilder.Fit(Runtime);
            yield return null;

            var ramp = Object.FindAnyObjectByType<ShippingRamp>();
            Assert.IsNotNull(ramp, "Die Rampe wurde nicht gebaut");
            Assert.Greater(ramp.transform.position.x, 2f, "Sie steht nicht im Hof");

            Runtime.Company.Ramp.Add(new ItemKey("dowel_8x40", "spruce"), 5);
            StringAssert.Contains("[E]", ramp.Prompt(Bootstrap.Player));

            Runtime.Advance(5 * Core.Economy.Shipping.TicksPerPiece);
            yield return null;

            Assert.AreEqual(0, Runtime.Company.Ramp.TotalItems, "Es liegt noch etwas auf der Rampe");
            Assert.Greater(Runtime.Company.Wallet.Balance.Cents, 0, "Die Rampe hat nichts gebracht");
        }

        /// <summary>
        /// A hired hand gets a body, the body stands where the core says the person stands, and
        /// it goes away again when the person does.
        /// </summary>
        [UnityTest]
        public IEnumerator EinLehrlingBekommtEinenKoerper()
        {
            var hand = Runtime.Company.Hands.Hire(Runtime.Content.Crew("apprentice"), Runtime.Company);
            Assert.IsNotNull(hand, "Niemand angestellt");

            hand.X = 1.4f;
            hand.Z = -1.2f;

            yield return null;
            yield return null;

            var body = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
            Transform mine = null;
            foreach (var thing in body) if (thing.name == "Hand " + hand.Id) mine = thing;

            Assert.IsNotNull(mine, "Der Lehrling hat keinen Koerper");
            Assert.Less((mine.position - new Vector3(1.4f, 0f, -1.2f)).magnitude, 0.6f,
                        "Der Koerper steht woanders als der Lehrling");

            Assert.IsTrue(Runtime.Company.Hands.Fire(hand.Id, Runtime.Company));
            yield return null;
            yield return null;

            body = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
            foreach (var thing in body)
                Assert.AreNotEqual("Hand " + hand.Id, thing.name, "Der Koerper steht noch da");
        }
    }
}
