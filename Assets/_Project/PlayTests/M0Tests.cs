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

            _runtime = GameRuntime.Instance;
            Assert.IsNotNull(_runtime, "Bootstrap hat kein GameRuntime angelegt");

            _runtime.Persistence = false;
            _runtime.Company.Wallet.SetBalance(Money.Zero);
            _runtime.Company.Store.Clear();

            if (Bootstrap.Player != null && Bootstrap.Player.Carry.IsCarrying)
                Bootstrap.Player.Carry.Drop();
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
            Assert.IsNotNull(Object.FindFirstObjectByType<Crate>(), "Keine Kiste");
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
            Assert.Less(player.Controller.SpeedFactor, 0.5f, "Ein Stamm muss bremsen");
            Assert.IsFalse(player.Controller.CanJump, "Mit Stamm wird nicht gesprungen");
            yield return null;

            var crate = Object.FindFirstObjectByType<Crate>();
            Assert.IsTrue(crate.CanInteract(player));
            crate.Interact(player);
            yield return null;

            Assert.IsFalse(player.Carry.IsCarrying, "Der Stamm klebt noch an den Haenden");
            Assert.AreEqual(1, _runtime.Company.Store.TotalItems, "Der Stamm liegt nicht im Lager");
            Assert.AreEqual(1f, player.Controller.SpeedFactor, "Tempo wurde nicht zurueckgesetzt");

            var stand = Object.FindFirstObjectByType<SalesStand>();
            Assert.IsTrue(stand.CanInteract(player), "Volles Lager, aber nichts zu verkaufen");
            stand.Interact(player);
            yield return null;

            Assert.AreEqual(0, _runtime.Company.Store.TotalItems, "Lager nicht geleert");
            Assert.Greater(_runtime.Company.Wallet.Balance.Cents, 0, "Kein Geld fuer den Stamm");
        }

        [UnityTest]
        public IEnumerator DroppedThingsStayWhereTheyLand()
        {
            var player = Bootstrap.Player;
            var log = FindLog();
            player.Carry.TryPickUp(log);
            yield return null;

            player.Carry.Drop();
            yield return null;

            Assert.IsFalse(player.Carry.IsCarrying);
            Assert.IsNull(log.transform.parent, "Abgelegtes haengt noch am Spieler");
            Assert.Greater(log.transform.position.y, -1f, "Der Stamm ist durch den Boden gefallen");
        }

        [UnityTest]
        public IEnumerator LookingAtTheCrateShowsAPrompt()
        {
            var player = Bootstrap.Player;
            var crate = Object.FindFirstObjectByType<Crate>();

            Vector3 stand = crate.transform.position + new Vector3(0f, 0f, -1.6f);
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
            StringAssert.Contains("Kiste", prompt);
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

        static CarryableItem FindLog()
        {
            foreach (var item in Object.FindObjectsByType<CarryableItem>(FindObjectsSortMode.None))
                if (item.Key.ItemId == "log" && item.transform.parent == null) return item;
            foreach (var item in Object.FindObjectsByType<CarryableItem>(FindObjectsSortMode.None))
                if (item.Key.ItemId == "log") return item;
            return null;
        }
    }
}
