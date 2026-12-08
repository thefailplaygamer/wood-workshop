using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Minigames;
using WoodWorkshop.Game;

namespace WoodWorkshop.PlayTests
{
    /// <summary>
    /// The chain of M1 in the running game: tree, sawhorse, bench, lathe, catalogue. The hold
    /// stations are driven through their own interface because a test cannot press a key.
    /// </summary>
    public sealed class M1Tests
    {
        PlayerActor Player => Bootstrap.Player;
        GameRuntime Runtime => GameRuntime.Instance;

        [UnitySetUp]
        public IEnumerator Prepare()
        {
            yield return null;
            yield return null;

            Assert.IsNotNull(Runtime, "Kein GameRuntime, das Spiel startet nicht");
            Runtime.Persistence = false;
            Runtime.Company.Wallet.SetBalance(new Money(0));
            Runtime.Company.Store.Clear();
            Runtime.Company.UnlockedUpgrades.Clear();

            if (Player.Carry.IsCarrying) Player.Carry.Consume();
            InputGate.Mode = InputGate.State.Play;
        }

        static HandStation Station(string id)
        {
            foreach (var station in Object.FindObjectsByType<HandStation>(FindObjectsSortMode.None))
                if (station.StationId == id) return station;
            return null;
        }

        static int CountInWorld(string itemId)
        {
            int found = 0;
            foreach (var item in Object.FindObjectsByType<CarryableItem>(FindObjectsSortMode.None))
                if (item.Key.ItemId == itemId && item.gameObject.activeInHierarchy) found++;
            return found;
        }

        IEnumerator Work(HandStation station, ItemKey input)
        {
            var piece = ItemFactory.Spawn(input, Player.transform.position + Vector3.up, null);
            Assert.IsTrue(Player.Carry.TryPickUp(piece), "Der Spieler nimmt nichts auf");
            Assert.IsTrue(station.CanInteract(Player), "Die Station nimmt " + input.ItemId + " nicht an");

            station.BeginHold(Player);
            for (int i = 0; i < 2000 && Player.Carry.IsCarrying; i++)
                station.Hold(Player, 0.05f);
            station.EndHold(Player);

            yield return null;
        }

        [UnityTest]
        public IEnumerator TheSawhorseTurnsALogIntoBillets()
        {
            var station = Station("sawhorse");
            Assert.IsNotNull(station, "Kein Sägebock in der Werkstatt");

            int before = CountInWorld("billet");
            yield return Work(station, new ItemKey("log", "spruce"));

            Assert.AreEqual(before + 2, CountInWorld("billet"), "Aus einem Stamm werden zwei Kanthoelzer");
            Assert.Greater(Runtime.Company.Store.TotalItems, 0, "Die Schwarten gehoeren ins Lager");
        }

        /// <summary>
        /// The first version threw finished pieces at the north wall, where they were gone for
        /// good. Everything a station makes has to land where someone can pick it up.
        /// </summary>
        [UnityTest]
        public IEnumerator FinishedPiecesLandInsideTheWorkshop()
        {
            yield return Work(Station("bench"), new ItemKey("billet", "birch"));

            int seen = 0;
            foreach (var item in Object.FindObjectsByType<CarryableItem>(FindObjectsSortMode.None))
            {
                if (item.Key.ItemId != "blank") continue;
                seen++;

                Vector3 at = item.transform.position;
                Assert.Less(Mathf.Abs(at.x), 2.9f, "Rohling steckt in der Wand bei x " + at.x);
                Assert.Less(Mathf.Abs(at.z), 2.9f, "Rohling steckt in der Wand bei z " + at.z);
                Assert.Less(at.y, 1.5f, "Rohling haengt in der Luft bei y " + at.y);
            }

            Assert.Greater(seen, 0, "Die Werkbank liefert nichts ab");
        }

        [UnityTest]
        public IEnumerator TheCrateGivesThingsBackOut()
        {
            var crate = Object.FindFirstObjectByType<Crate>();
            Assert.IsNotNull(crate, "Keine Kiste");

            var oakBillet = new ItemKey("billet", "oak");
            Runtime.Company.Store.Add(oakBillet, 2);

            Assert.IsTrue(crate.CanInteract(Player), "Die Kiste laesst sich nicht oeffnen");
            crate.Interact(Player);
            Assert.AreSame(crate, Crate.Open);
            Assert.AreEqual(InputGate.State.Menu, InputGate.Mode);
            crate.Close();
            Assert.AreEqual(InputGate.State.Play, InputGate.Mode);

            Assert.IsTrue(Crate.Take(oakBillet), "Die Entnahme geht nicht");
            Assert.IsTrue(Player.Carry.IsCarrying, "Das Teil kommt nicht in die Hand");
            Assert.AreEqual("billet", Player.Carry.Held.Key.ItemId);
            Assert.AreEqual("oak", Player.Carry.Held.Key.WoodId, "Die Holzart geht verloren");
            Assert.AreEqual(1, Runtime.Company.Store.CountOf(oakBillet), "Das Lager wird nicht abgebucht");

            Assert.IsFalse(Crate.Take(oakBillet), "Mit vollen Haenden darf nichts gehen");
            Assert.AreEqual(1, Runtime.Company.Store.CountOf(oakBillet), "Der Fehlversuch kostet trotzdem");

            Player.Carry.Consume();
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheBenchTurnsABilletIntoBlanks()
        {
            var station = Station("bench");
            Assert.IsNotNull(station, "Keine Werkbank in der Werkstatt");

            int before = CountInWorld("blank");
            yield return Work(station, new ItemKey("billet", "spruce"));

            Assert.AreEqual(before + 3, CountInWorld("blank"));
        }

        [UnityTest]
        public IEnumerator TheLatheMakesADowel()
        {
            var lathe = Object.FindFirstObjectByType<Lathe>();
            Assert.IsNotNull(lathe, "Keine Drechselbank");

            var blank = ItemFactory.Spawn(new ItemKey("blank", "spruce"), Player.transform.position + Vector3.up, null);
            Player.Carry.TryPickUp(blank);
            lathe.Begin(Player);

            Assert.IsNotNull(lathe.Job, "Das Minispiel startet nicht");
            Assert.IsFalse(Player.Carry.IsCarrying, "Der Rohling bleibt in der Hand");
            Assert.AreEqual(InputGate.State.Minigame, InputGate.Mode);

            var job = lathe.Job;
            for (int pass = 0; pass < 500 && !job.Done && !job.Broken; pass++)
                for (int i = 0; i <= 40; i++)
                {
                    float t = -job.Overrun + (1f + 2f * job.Overrun) * i / 40f;
                    job.Cut(pass % 2 == 0 ? t : 1f - t, 0.004f);
                }

            Assert.IsTrue(job.Done, "Der Rohling wird nicht fertig");
            yield return null;

            Assert.IsNull(Lathe.Active, "Das Minispiel laeuft weiter");
            Assert.AreEqual(InputGate.State.Play, InputGate.Mode, "Der Spieler bleibt eingesperrt");
            Assert.AreEqual(1, Runtime.Company.DowelsMade);
            Assert.Greater(Runtime.Company.Store.TotalItems, 0, "Kein Duebel im Lager");
        }

        [UnityTest]
        public IEnumerator ChoppingFellsATreeAndLeavesLogs()
        {
            var tree = Object.FindFirstObjectByType<FellableTree>();
            Assert.IsNotNull(tree, "Kein Baum im Wald");

            int before = CountInWorld("log");
            long felled = Runtime.Company.TreesFelled;

            tree.Health = 5f;
            tree.Interact(Player);

            float waited = 0f;
            while (waited < 6f && CountInWorld("log") <= before)
            {
                waited += Time.deltaTime;
                yield return null;
            }

            Assert.Greater(CountInWorld("log"), before, "Der gefaellte Baum laesst nichts liegen");
            Assert.AreEqual(felled + 1, Runtime.Company.TreesFelled);
        }

        [UnityTest]
        public IEnumerator TheCatalogueSellsToolsAndChecksTheWallet()
        {
            Assert.IsFalse(Shop.Buy("sharp_axe"), "Ohne Geld darf nichts gekauft werden");
            Assert.IsFalse(Runtime.Company.IsUnlocked("sharp_axe"));

            Runtime.Company.Wallet.Earn(Money.FromEuro(30));
            Assert.IsTrue(Shop.Buy("sharp_axe"), "Mit Geld muss es gehen");
            Assert.IsTrue(Runtime.Company.IsUnlocked("sharp_axe"));
            Assert.AreEqual(2000, Runtime.Company.Wallet.Balance.Cents, "Der Preis wird nicht abgezogen");

            Assert.IsFalse(Shop.Buy("quick_chuck"), "Ohne Voraussetzung darf nichts gekauft werden");

            yield return null;
        }

        [UnityTest]
        public IEnumerator ToolsMakeTheWorkFaster()
        {
            float plain = Runtime.Company.Multiplier("lathe_speed", Runtime.Content);
            Runtime.Company.UnlockedUpgrades.Add("sharp_chisel");
            float sharp = Runtime.Company.Multiplier("lathe_speed", Runtime.Content);

            Assert.AreEqual(1f, plain);
            Assert.Greater(sharp, plain, "Das Beitel wirkt nicht");

            yield return null;
        }

        [UnityTest]
        public IEnumerator LookingAtTheSawhorseShowsWhatItNeeds()
        {
            var station = Station("sawhorse");
            var body = Player.GetComponent<CharacterController>();

            body.enabled = false;
            Player.transform.position = station.transform.position + new Vector3(0f, 0f, -1.6f);
            body.enabled = true;

            InputGate.Mode = InputGate.State.Minigame;
            Player.Head.rotation = Quaternion.LookRotation(station.transform.position - Player.Head.position);

            yield return null;
            yield return null;

            string prompt = Interactor.Prompt;
            InputGate.Mode = InputGate.State.Play;

            Assert.IsNotNull(prompt, "Der Saegebock meldet sich nicht");
            StringAssert.Contains("Stamm", prompt, "Er sagt nicht, was er braucht");
        }
    }
}
