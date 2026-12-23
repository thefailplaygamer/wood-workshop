using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Dev;
using WoodWorkshop.Game;

namespace WoodWorkshop.PlayTests
{
    /// <summary>
    /// Plays through what M0 promises: stand in the workshop, pick a log up, put it in the crate,
    /// sell it, and reach the same things from the console.
    /// </summary>
    public class M0Tests
    {
        GameRuntime _runtime;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // Give the bootstrap a frame to build the world.
            yield return null;
            yield return null;

            // The title screen is in front of the world on a real start. A test wants the
            // workshop, not the menu.
            GameFlow.Begin();

            _runtime = GameRuntime.Instance;
            Assert.IsNotNull(_runtime, "Bootstrap hat kein GameRuntime angelegt");

            _runtime.Persistence = false;
            _runtime.Company.Wallet.SetBalance(Money.Zero);
            _runtime.Company.Store.Clear();
            _runtime.Company.Stand.Clear();
            _runtime.Company.Pack.Items.Clear();
            _runtime.Company.Pack.BaseLimit = 12f;
            _runtime.Company.Pack.Selected = 0;
            // Upgrades and tools carry over otherwise, and then one test changes another one's
            // walking speed or its prices.
            _runtime.Company.UnlockedUpgrades.Clear();

            // Windows are static, so one test must not leave another one locked out.
            if (Crate.Open != null) Crate.Open.Close();
            if (SalesStand.Open != null) SalesStand.Open.Close();
            InputGate.Mode = InputGate.State.Play;
        }

        [Test]
        public void ContentLoadsWithoutErrors()
        {
            foreach (var issue in _runtime.LoadResult.Issues)
                Debug.Log("[Content] " + issue);

            Assert.IsFalse(_runtime.LoadResult.HasErrors, "Die JSON-Dateien haben Fehler");
            Assert.Greater(_runtime.Content.Woods.Count, 0);
            Assert.IsNotNull(_runtime.Content.Item("dowel_8x40"));
        }

        [Test]
        public void WorkshopAndPlayerExist()
        {
            Assert.IsNotNull(Bootstrap.Player, "Kein Spieler");
            Assert.IsNotNull(Bootstrap.Player.Head, "Kein Kopf, also keine Kamera");
            Assert.IsNotNull(WorldThings.Box(), "Keine Kiste");
            Assert.IsNotNull(Object.FindFirstObjectByType<SalesStand>(), "Kein Verkaufsstand");
            Assert.Greater(Object.FindObjectsByType<CarryableItem>(FindObjectsSortMode.None).Length, 0,
                "Nichts zum Aufheben in der Welt");
        }

        [UnityTest]
        public IEnumerator CarryALogIntoTheCrateAndSellIt()
        {
            var player = Bootstrap.Player;
            var log = FindLog();
            Assert.IsNotNull(log, "Kein Stamm in der Welt");

            Assert.IsTrue(player.Carry.TryPickUp(log), "Aufheben ging nicht");
            Assert.IsTrue(player.Carry.IsCarrying);
            yield return null;

            Assert.Less(player.Controller.SpeedFactor, 0.6f, "Ein Stamm muss bremsen");
            Assert.IsFalse(player.Controller.CanJump, "Mit Stamm wird nicht gesprungen");

            var crate = WorldThings.Box();
            Assert.IsTrue(crate.CanInteract(player));
            crate.Interact(player);
            Assert.AreSame(crate, Crate.Open, "Die Kiste geht nicht auf");
            crate.Close();

            Crate.Store(_runtime);
            yield return null;

            Assert.IsFalse(player.Carry.IsCarrying, "Der Stamm klebt noch an den Haenden");
            Assert.AreEqual(1, _runtime.Company.Store.TotalItems, "Der Stamm liegt nicht im Lager");
            Assert.AreEqual(1f, player.Controller.SpeedFactor, "Tempo wurde nicht zurueckgesetzt");

            // Out of the store, onto the counter, and only then is it for sale.
            Assert.IsTrue(Crate.Take(new ItemKey("log", log.Key.WoodId)), "Entnahme ging nicht");

            var stand = Object.FindFirstObjectByType<SalesStand>();
            Assert.AreEqual(0, SalesStand.Value(_runtime).Cents, "Der Stand hat etwas, das nie ausgelegt wurde");

            stand.Interact(player);
            stand.Close();
            SalesStand.Lay(_runtime);
            yield return null;

            Assert.Greater(SalesStand.Value(_runtime).Cents, 0, "Nichts auf dem Stand gelandet");
            Assert.Greater(SalesStand.Sell().Cents, 0, "Der Verkauf bringt nichts");
            Assert.Greater(_runtime.Company.Wallet.Balance.Cents, 0, "Kein Geld fuer den Stamm");
            Assert.AreEqual(0, _runtime.Company.Stand.TotalItems, "Der Stand ist nicht leer");
        }

        [UnityTest]
        public IEnumerator DroppedThingsStayWhereTheyLand()
        {
            var player = Bootstrap.Player;
            var log = FindLog();
            var key = log.Key;
            player.Carry.TryPickUp(log);
            yield return null;

            player.Carry.Drop();

            // Dropped things are loose props now, so give the physics a moment to settle them.
            for (int i = 0; i < 30; i++) yield return new WaitForFixedUpdate();

            Assert.IsFalse(player.Carry.IsCarrying);

            CarryableItem lying = null;
            foreach (var item in Object.FindObjectsByType<CarryableItem>(FindObjectsSortMode.None))
            {
                if (!item.Key.Equals(key)) continue;
                float distance = Vector3.Distance(item.transform.position, player.transform.position);
                if (distance < 4f) lying = item;
            }

            Assert.IsNotNull(lying, "Das Abgelegte liegt nirgends in der Naehe");
            Assert.Greater(lying.transform.position.y, -1f, "Durch den Boden gefallen");
            Assert.Less(lying.transform.position.y, 1.6f, "Haengt in der Luft");
        }

        [UnityTest]
        public IEnumerator LookingAtTheCrateShowsAPrompt()
        {
            var player = Bootstrap.Player;

            var crate = WorldThings.Box();
            Assert.IsNotNull(crate, "Keine Kiste in der Halle");

            // A machine may be standing on any one side of the box, and then the player ends up
            // on top of it instead of in front of it. Take a spot that is free, corners
            // included, because the hall fills up as the firm buys things.
            Vector3 stand = crate.transform.position;
            bool found = false;

            foreach (var side in new[] { new Vector3(0f, 0f, -1.6f), new Vector3(0f, 0f, 1.6f),
                                         new Vector3(-1.6f, 0f, 0f), new Vector3(1.6f, 0f, 0f),
                                         new Vector3(-1.2f, 0f, -1.2f), new Vector3(-1.2f, 0f, 1.2f),
                                         new Vector3(1.2f, 0f, -1.2f), new Vector3(1.2f, 0f, 1.2f) })
            {
                var at = crate.transform.position + side;

                // Inside the hall. Out in the yard the wall stands between the eyes and the
                // box, and then it is the wall that is doing its job and not the box failing
                // at its own.
                if (Mathf.Abs(at.x) > WorldBuilder.HallHalf - 0.5f ||
                    Mathf.Abs(at.z) > WorldBuilder.HallHalf - 0.5f) continue;

                if (Physics.CheckBox(at + new Vector3(0f, 0.9f, 0f), new Vector3(0.36f, 0.85f, 0.36f)))
                    continue;

                stand = at;
                found = true;
                break;
            }

            Assert.IsTrue(found, "Um die Kiste herum ist alles zugestellt");

            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.transform.position = stand;
            body.enabled = true;

            // The controller writes the head rotation every frame, so hold the input back while
            // the test aims by hand. The crate sits well below eye level.
            InputGate.Mode = InputGate.State.Minigame;
            player.Head.rotation = Quaternion.LookRotation(crate.transform.position - player.Head.position);

            yield return null;
            yield return null;

            string prompt = Interactor.Prompt;
            InputGate.Mode = InputGate.State.Play;

            Assert.IsNotNull(prompt, "Die Kiste meldet sich nicht, obwohl man sie ansieht");
            StringAssert.Contains("crate", prompt);
        }

        [Test]
        public void ConsoleCommandsReachTheCompany()
        {
            var console = DebugConsole.Instance;
            Assert.IsNotNull(console, "Keine Debug-Konsole im Spiel");

            console.Execute("money 500");
            Assert.AreEqual(50000, _runtime.Company.Wallet.Balance.Cents);
            Assert.IsTrue(_runtime.Company.Cheated, "Konsolenzugriff wurde nicht vermerkt");

            console.Execute("give dowel_8x40 beech 50");
            Assert.AreEqual(50, _runtime.Company.Store.CountOf(new ItemKey("dowel_8x40", "beech")));

            // The first word behind the command is the first argument, in every one of them.
            var company = _runtime.Company;
            int stood = company.Factory.Count, lay = company.Ground.Count;
            console.Execute("maschine tablesaw");
            Assert.AreEqual(stood + 1, company.Factory.Count, "maschine stellt keine Maschine hin");
            console.Execute("maschine weg");
            console.Execute("lose log 2");
            Assert.AreEqual(lay + 1, company.Ground.Count, "lose legt nichts hin");
            console.Execute("baeume");

            int laid = company.Conveyors.Count;
            console.Execute("band kette");
            Assert.Greater(company.Conveyors.Count, laid, "band kette legt kein Band");

            console.Execute("timescale 100");
            Assert.AreEqual(100.0, _runtime.Company.Clock.TimeScale, 0.001);
            console.Execute("timescale 1");

            console.Execute("unlock all");
            Assert.AreEqual(_runtime.Content.Upgrades.Count, _runtime.Company.UnlockedUpgrades.Count);
        }

        [UnityTest]
        public IEnumerator TheClockRunsWhileThePlayerStands()
        {
            long before = _runtime.Company.Clock.Tick;
            _runtime.Company.Clock.TimeScale = 50.0;

            // Frames in a batch run can be far shorter than a tick, so wait for the clock
            // instead of counting frames.
            float waited = 0f;
            while (_runtime.Company.Clock.Tick == before && waited < 5f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            _runtime.Company.Clock.TimeScale = 1.0;
            Assert.Greater(_runtime.Company.Clock.Tick, before, "Die Uhr steht");
        }

        /// <summary>A log lying in the world, never the one shown in the player's hand.</summary>
        static CarryableItem FindLog()
        {
            var player = Bootstrap.Player;
            foreach (var item in Object.FindObjectsByType<CarryableItem>(FindObjectsSortMode.None))
            {
                if (item.Key.ItemId != "log") continue;
                if (player != null && item.transform.IsChildOf(player.transform)) continue;
                return item;
            }
            return null;
        }
    }
}
