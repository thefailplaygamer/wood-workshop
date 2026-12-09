using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using WoodWorkshop.Core;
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

            Net.Close();
            Runtime.Company.Crew.ClearAll();
            Runtime.Company.Crew.Me.Seat = 0;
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
            StringAssert.Contains("Strohmann", crowd[0].Name);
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
            var crate = Object.FindFirstObjectByType<Crate>();

            crate.Interact(avatar.Actor);

            Assert.IsNull(Crate.Open, "Die Kiste des Hosts ist aufgegangen");
            Assert.AreEqual(InputGate.State.Play, InputGate.Mode, "Der Host sitzt im Menue fest");
        }

        [UnityTest]
        public IEnumerator EverySawhorseAndTreeHasAName()
        {
            Assert.IsNotNull(NetThings.Find("sawhorse"), "Der Saegebock heisst nicht sawhorse");
            Assert.IsNotNull(NetThings.Find("bench"), "Die Werkbank fehlt");
            Assert.IsNotNull(NetThings.Find("lathe"), "Die Drechselbank fehlt");
            Assert.IsNotNull(NetThings.Find("crate"), "Die Kiste fehlt");
            Assert.IsNotNull(NetThings.Find("baum1"), "Kein Baum traegt eine Nummer");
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
    }
}
