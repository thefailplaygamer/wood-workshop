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

            // The title screen is in front of the world on a real start. A test wants the
            // workshop, not the menu.
            GameFlow.Begin();

            Assert.IsNotNull(Runtime, "Kein GameRuntime, das Spiel startet nicht");
            Runtime.Persistence = false;
            Runtime.Company.Wallet.SetBalance(new Money(0));
            Runtime.Company.Store.Clear();
            Runtime.Company.Stand.Clear();
            Runtime.Company.UnlockedUpgrades.Clear();
            Runtime.Company.Pack.Items.Clear();
            Runtime.Company.Pack.BaseLimit = 12f;
            Runtime.Company.Pack.Selected = 0;
            Runtime.Company.DowelsMade = 0;
            Runtime.Company.DowelsSold = 0;
            // Upgrades and tools carry over otherwise, and then one test changes another one's
            // walking speed or its prices.
            Runtime.Company.UnlockedUpgrades.Clear();

            // Windows are static, so one test must not leave another one locked out.
            if (Crate.Open != null) Crate.Open.Close();
            if (SalesStand.Open != null) SalesStand.Open.Close();
            InputGate.Mode = InputGate.State.Play;
        }

        int InPack(string itemId)
        {
            int found = 0;
            foreach (var slot in Runtime.Company.Pack.Items.Used())
                if (slot.Key.ItemId == itemId) found += slot.Count;
            return found;
        }

        static Lathe Bench(string netId)
        {
            foreach (var bench in Object.FindObjectsByType<Lathe>(FindObjectsSortMode.None))
                if (bench.NetId == netId) return bench;

            return null;
        }

        /// <summary>
        /// From three people on, one bench holds half the work. The second one is a purchase
        /// that does not change a number but puts a machine in the hall.
        /// </summary>
        [UnityTest]
        public IEnumerator DieZweiteBankStehtNachDemKauf()
        {
            Assert.IsNotNull(Bench("lathe"), "Die erste Bank fehlt");
            Assert.IsNull(Bench("lathe2"), "Die zweite Bank steht ungekauft da");

            Runtime.Company.Wallet.Earn(Money.FromEuro(40.0));
            Assert.IsTrue(Shop.Buy("second_lathe"), "Der Kauf geht nicht durch");
            yield return null;

            var second = Bench("lathe2");
            Assert.IsNotNull(second, "Nach dem Kauf steht keine zweite Bank");
            Assert.IsNotNull(Bench("lathe"), "Die erste Bank ist verschwunden");
            Assert.IsNotNull(second.OutputPoint, "Die zweite Bank hat keine Ablage");
            Assert.AreNotEqual(Bench("lathe").transform.position, second.transform.position,
                               "Beide Baenke stehen aufeinander");

            // A second purchase must not stack a third bench on top of it.
            Shop.Buy("second_lathe");
            yield return null;

            int benches = 0;
            foreach (var bench in Object.FindObjectsByType<Lathe>(FindObjectsSortMode.None))
                if (bench.NetId == "lathe2") benches++;
            Assert.AreEqual(1, benches, "Die Bank steht doppelt");

            // The world is built again from what the firm owns, so a loaded save gets it too.
            Bootstrap.Rebuild();
            yield return null;
            Assert.IsNotNull(Bench("lathe2"), "Nach dem Neubau fehlt die gekaufte Bank");

            Runtime.Company.UnlockedUpgrades.Clear();
            Bootstrap.Rebuild();
            yield return null;
            Assert.IsNull(Bench("lathe2"), "Die Bank bleibt ohne Kauf stehen");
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
            Assert.AreEqual(0, Runtime.Company.PickUp(input, 1), "Der Rucksack nimmt nichts an");
            Runtime.Company.Pack.SelectFilled();
            Assert.IsTrue(station.CanInteract(Player), "Die Station nimmt " + input.ItemId + " nicht an");

            station.BeginHold(Player);
            for (int i = 0; i < 4000 && station.CanInteract(Player); i++)
                station.Hold(Player, 0.05f);
            station.EndHold(Player);

            yield return null;
        }

        [UnityTest]
        public IEnumerator TheSawhorseTurnsALogIntoBillets()
        {
            var station = Station("sawhorse");
            Assert.IsNotNull(station, "Kein Sägebock in der Werkstatt");

            yield return Work(station, new ItemKey("log", "spruce"));

            Assert.AreEqual(2, InPack("billet"), "Aus einem Stamm werden zwei Kanthoelzer");
            Assert.AreEqual(2, InPack("offcut"), "Die Schwarten bleiben auch beim Spieler");
            Assert.AreEqual(0, InPack("log"), "Der Stamm wurde nicht verbraucht");
        }

        /// <summary>
        /// The first version threw finished pieces at the north wall, where they were gone for
        /// good. Whatever a station puts down has to lie inside the room.
        /// </summary>
        [Test]
        public void EveryStationPutsThingsDownInsideTheRoom()
        {
            int checkedPoints = 0;
            foreach (var station in Object.FindObjectsByType<HandStation>(FindObjectsSortMode.None))
            {
                Assert.IsNotNull(station.OutputPoint, station.Label + " hat keine Ablage");
                Inside(station.OutputPoint.position, station.Label);
                checkedPoints++;
            }

            foreach (var lathe in Object.FindObjectsByType<Lathe>(FindObjectsSortMode.None))
            {
                Assert.IsNotNull(lathe.OutputPoint, "Die Drechselbank hat keine Ablage");
                Inside(lathe.OutputPoint.position, "Drechselbank");
                checkedPoints++;
            }

            Assert.Greater(checkedPoints, 2, "Es wurden kaum Stationen geprueft");
        }

        static void Inside(Vector3 at, string what)
        {
            Assert.Less(Mathf.Abs(at.x), 2.8f, what + " legt bei x " + at.x + " ab, das ist die Wand");
            Assert.Less(Mathf.Abs(at.z), 2.8f, what + " legt bei z " + at.z + " ab, das ist die Wand");
            Assert.Less(at.y, 1.6f, what + " legt in der Luft ab");
        }

        [UnityTest]
        public IEnumerator TheCrateGivesThingsBackOut()
        {
            var crate = WorldThings.Box();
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

            // Nine slots means hands are never simply full. The weight is what stops you, and a
            // refused take must not quietly eat the piece.
            Runtime.Company.Pack.BaseLimit = 4f;
            Assert.IsFalse(Crate.Take(oakBillet), "Ueber dem Traggewicht darf nichts gehen");
            Assert.AreEqual(1, Runtime.Company.Store.CountOf(oakBillet), "Der Fehlversuch kostet trotzdem");

            Player.Carry.Consume();
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheBenchTurnsABilletIntoBlanks()
        {
            var station = Station("bench");
            Assert.IsNotNull(station, "Keine Werkbank in der Werkstatt");

            yield return Work(station, new ItemKey("billet", "spruce"));

            Assert.AreEqual(3, InPack("blank"));
        }

        /// <summary>
        /// The dowel off the hand lathe goes on to the next bench. One bad cut first, so that it
        /// comes out plain and not smooth.
        /// </summary>
        [UnityTest]
        public IEnumerator TheBenchSandsWhatTheLatheTurned()
        {
            var lathe = Object.FindFirstObjectByType<Lathe>();

            Runtime.Company.PickUp(new ItemKey("blank", "spruce"), 1);
            Runtime.Company.Pack.SelectFilled();
            lathe.Begin(Player);

            var job = lathe.Job;
            job.SetDepth(job.Start - job.MaxBite * 2f);
            job.Cut(0.5f, 0.001f);

            float depth = job.Start;
            for (int pass = 0; pass < 500 && !job.Done && !job.Broken; pass++)
            {
                depth -= 0.05f;
                job.SetDepth(depth);
                for (int i = 0; i <= 40; i++) job.Cut(-job.Overrun + (1f + 2f * job.Overrun) * i / 40f, 0.06f);
            }

            Assert.IsTrue(job.Done);
            Assert.Greater(job.Torn, 0, "Der Duebel ist zu sauber fuer diesen Test");
            yield return null;

            var sanded = new ItemKey("dowel_8x40", "spruce", Quality.Sanded);
            var pack = Runtime.Company.Pack;
            Assert.AreEqual(1, InPack("dowel_8x40"));
            Assert.AreEqual(0, pack.Items.CountOf(sanded), "Er kommt schon glatt von der Bank");

            for (int i = 0; i < PlayerPack.SlotCount; i++)
                if (pack.Items.Slot(i).Key.ItemId == "dowel_8x40") pack.Selected = i;

            var station = Station("bench");
            Assert.IsTrue(station.CanInteract(Player), "Die Werkbank lehnt den Duebel ab");

            station.BeginHold(Player);
            for (int i = 0; i < 4000 && station.CanInteract(Player); i++) station.Hold(Player, 0.05f);
            station.EndHold(Player);
            yield return null;

            Assert.AreEqual(1, pack.Items.CountOf(sanded), "Er wird nicht geschliffen");
        }

        /// <summary>
        /// A full pack must not make work vanish. What does not fit waits in the tray until it
        /// is fetched.
        /// </summary>
        [UnityTest]
        public IEnumerator WhatDoesNotFitWaitsInTheTray()
        {
            var station = Station("bench");

            Assert.AreEqual(0, Runtime.Company.PickUp(new ItemKey("billet", "spruce"), 1));
            Runtime.Company.Pack.SelectFilled();

            // Room for two blanks, the rest has to wait somewhere.
            Runtime.Company.Pack.BaseLimit = 2f;

            station.BeginHold(Player);
            for (int i = 0; i < 4000 && station.CanInteract(Player); i++) station.Hold(Player, 0.05f);
            station.EndHold(Player);
            yield return null;

            Assert.Greater(station.InTray, 0, "Nichts in der Ablage, es ist also verschwunden");
            int waiting = station.InTray;

            Runtime.Company.Pack.BaseLimit = 12f;
            station.Interact(Player);

            Assert.Less(station.InTray, waiting, "Die Ablage laesst sich nicht abraeumen");
            Assert.Greater(InPack("blank") + InPack("sawdust"), 0, "Nichts kam im Rucksack an");
        }

        [UnityTest]
        public IEnumerator TheLatheMakesADowel()
        {
            var lathe = Object.FindFirstObjectByType<Lathe>();
            Assert.IsNotNull(lathe, "Keine Drechselbank");

            Runtime.Company.PickUp(new ItemKey("blank", "spruce"), 1);
            Runtime.Company.Pack.SelectFilled();
            lathe.Begin(Player);

            Assert.IsNotNull(lathe.Job, "Das Minispiel startet nicht");
            Assert.IsFalse(Player.Carry.IsCarrying, "Der Rohling bleibt in der Hand");
            Assert.AreEqual(InputGate.State.Minigame, InputGate.Mode);

            var job = lathe.Job;
            float depth = job.Start;
            for (int pass = 0; pass < 500 && !job.Done && !job.Broken; pass++)
            {
                depth -= 0.05f;
                job.SetDepth(depth);

                for (int i = 0; i <= 40; i++)
                {
                    float t = -job.Overrun + (1f + 2f * job.Overrun) * i / 40f;
                    job.Cut(pass % 2 == 0 ? t : 1f - t, 0.06f);
                }
            }

            Assert.AreEqual(0, job.Torn, "Feine Spaene duerfen nichts ausreissen");

            Assert.IsTrue(job.Done, "Der Rohling wird nicht fertig");
            yield return null;

            Assert.IsNull(Lathe.Active, "Das Minispiel laeuft weiter");
            Assert.AreEqual(InputGate.State.Play, InputGate.Mode, "Der Spieler bleibt eingesperrt");
            Assert.AreEqual(1, Runtime.Company.DowelsMade);
            Assert.AreEqual(1, InPack("dowel_8x40"), "Der Duebel landet nicht beim Spieler");

            foreach (var slot in Runtime.Company.Pack.Items.Used())
                if (slot.Key.ItemId == "dowel_8x40")
                    Assert.AreEqual(Quality.Sanded, slot.Key.Quality, "Saubere Arbeit zaehlt nicht");
        }

        /// <summary>
        /// Badly turned wood has to be worth less, otherwise the minigame decides nothing.
        /// </summary>
        [Test]
        public void QualityChangesWhatADowelIsWorth()
        {
            var plain = new ItemKey("dowel_8x40", "spruce");
            var clean = new ItemKey("dowel_8x40", "spruce", Quality.Sanded);
            var junk = new ItemKey("dowel_8x40", "spruce", Quality.Scrap);

            long rough = Pricing.ValueOf(plain, Runtime.Content).Cents;
            long good = Pricing.ValueOf(clean, Runtime.Content).Cents;
            long bad = Pricing.ValueOf(junk, Runtime.Content).Cents;

            Assert.Greater(good, rough, "Sauber bringt nicht mehr");
            Assert.Less(bad, rough, "Ausschuss bringt nicht weniger");
        }

        [UnityTest]
        public IEnumerator TheStandSellsOnlyWhatWasLaidOut()
        {
            var stand = Object.FindFirstObjectByType<SalesStand>();
            Runtime.Company.Store.Add(new ItemKey("dowel_8x40", "oak"), 50);

            Assert.AreEqual(0, SalesStand.Value(Runtime).Cents, "Das Lager steht zum Verkauf");
            Assert.AreEqual(Money.Zero.Cents, SalesStand.Sell().Cents, "Ein leerer Stand verkauft trotzdem");

            Runtime.Company.PickUp(new ItemKey("dowel_8x40", "oak"), 20);
            Runtime.Company.Pack.SelectFilled();

            stand.Interact(Player);
            Assert.AreSame(stand, SalesStand.Open, "Der Stand geht nicht auf");
            Assert.AreEqual(0, SalesStand.Value(Runtime).Cents, "Oeffnen legt schon etwas aus");
            stand.Close();

            SalesStand.Lay(Runtime);

            Assert.Greater(SalesStand.Value(Runtime).Cents, 0, "Nichts ausgelegt");
            Assert.AreEqual(0, InPack("dowel_8x40"), "Die Ware blieb im Rucksack");

            long earned = SalesStand.Sell().Cents;
            Assert.Greater(earned, 0);
            Assert.AreEqual(earned, Runtime.Company.Wallet.Balance.Cents);
            Assert.AreEqual(50, Runtime.Company.Store.TotalItems, "Das Lager wurde mitverkauft");

            yield return null;
        }

        [UnityTest]
        public IEnumerator EveryGoodHitMakesTheNextOneHarder()
        {
            var tree = OwnTree();
            Assert.IsNotNull(tree);

            tree.Health = 100000f;
            float wide = tree.SweetHalf;
            float slow = tree.Bar.Speed;

            Assert.IsFalse(tree.Started, "Der Takt laeuft, ohne dass jemand zugeschlagen hat");

            for (int i = 0; i < 5; i++)
            {
                while (!tree.InSweetSpot) yield return null;
                tree.Interact(Player);
                yield return new WaitForSeconds(0.6f);
            }

            Assert.Greater(tree.Hits, 0, "Kein Treffer gezaehlt");
            Assert.Less(tree.SweetHalf, wide, "Das gruene Band wird nicht enger");
            Assert.Greater(tree.Bar.Speed, slow, "Der Marker wird nicht schneller");
        }

        /// <summary>
        /// A miss has to cost something, otherwise hammering the key is as good as timing.
        /// </summary>
        [UnityTest]
        public IEnumerator AMissCostsTimeAndMakesItEasierAgain()
        {
            var tree = OwnTree();
            tree.Health = 100000f;

            // The first swing is free and only wakes the bar up, so it takes two to build up.
            tree.Interact(Player);
            yield return new WaitForSeconds(0.6f);

            while (!tree.InSweetSpot) yield return null;
            tree.Interact(Player);
            yield return new WaitForSeconds(1.1f);

            int level = tree.Hits;
            Assert.Greater(level, 0);
            float narrow = tree.SweetHalf;

            while (tree.InSweetSpot) yield return null;
            float before = tree.Health;
            tree.Interact(Player);

            Assert.IsTrue(tree.Stuck, "Nach einem Fehlschlag klemmt die Axt nicht");
            Assert.Less(tree.Hits, level, "Das Band wird nach einem Fehlschlag nicht weiter");
            Assert.Greater(tree.SweetHalf, narrow);
            Assert.Greater(before - tree.Health, 0f, "Ein Fehlschlag tut gar nichts");
            Assert.Less(before - tree.Health, 6f, "Ein Fehlschlag haut genauso rein wie ein Treffer");
        }

        /// <summary>
        /// Handwork is not waiting. A station has to go faster when the strokes land than when
        /// somebody only holds the key.
        /// </summary>
        [UnityTest]
        public IEnumerator StrokesAreFasterThanHoldingOn()
        {
            var station = Station("bench");
            Assert.AreEqual(HandStation.Motion.Beat, station.Move);

            Assert.AreEqual(0, Runtime.Company.PickUp(new ItemKey("billet", "spruce"), 1));
            Runtime.Company.Pack.SelectFilled();

            station.BeginHold(Player);
            for (int i = 0; i < 20; i++) station.Hold(Player, 0.05f);
            float lazy = station.Progress;

            // One stroke is worth more than the whole second of holding before it.
            while (!station.Bar.InBand) station.Hold(Player, 0.02f);
            float before = station.Progress;
            station.Beat();

            Assert.Greater(station.Progress - before, lazy, "Ein Strich bringt nicht mehr als Warten");
            station.EndHold(Player);
            yield return null;
        }

        /// <summary>
        /// The sawhorse wants both hands in turn. The same side twice is not a stroke, it is a
        /// jammed blade, and that has to cost instead of count.
        /// </summary>
        /// <summary>
        /// A trunk on the shoulder is longer than the arms, so without this it stands halfway
        /// outside the workshop whenever somebody walks up to a wall.
        /// </summary>
        [UnityTest]
        public IEnumerator CarriedWoodStaysInsideTheWalls()
        {
            Assert.AreEqual(0, Runtime.Company.PickUp(new ItemKey("log", "spruce"), 1));
            Runtime.Company.Pack.SelectFilled();

            var body = Player.GetComponent<CharacterController>();
            var hands = Player.Carry.HoldPoint;

            body.enabled = false;
            Player.transform.position = new Vector3(0f, 0f, -0.5f);
            body.enabled = true;

            InputGate.Mode = InputGate.State.Minigame;
            Player.Head.rotation = Quaternion.LookRotation(Vector3.forward);
            yield return null;
            yield return null;

            float open = hands.localPosition.magnitude;
            Assert.Greater(open, 0.5f, "Mitten im Raum sind die Haende schon eingezogen");

            body.enabled = false;
            Player.transform.position = new Vector3(0f, 0f, 2.45f);
            body.enabled = true;
            Player.Head.rotation = Quaternion.LookRotation(Vector3.forward);
            yield return null;
            yield return null;

            Assert.Less(hands.localPosition.magnitude, open,
                        "Der Stamm steckt unveraendert in der Wand");

            InputGate.Mode = InputGate.State.Play;
        }

        /// <summary>A tool has to look like a tool, not like the block it used to be.</summary>
        [UnityTest]
        public IEnumerator ToolsLookLikeTools()
        {
            var axe = ItemFactory.Spawn(new ItemKey("axe", null), new Vector3(0f, 8f, 0f));
            var billet = ItemFactory.Spawn(new ItemKey("billet", "spruce"), new Vector3(1f, 8f, 0f));

            Assert.Greater(axe.GetComponentsInChildren<Renderer>().Length, 1,
                           "Die Axt ist ein einzelner Klotz");
            Assert.AreNotEqual(billet.HoldRotation, axe.HoldRotation,
                               "Die Axt liegt quer wie ein Brett");
            Assert.IsNotNull(axe.GetComponent<Collider>(), "Die Axt hat keine Huelle");

            Object.Destroy(axe.gameObject);
            Object.Destroy(billet.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheSawhorseNamesTheOffcutToo()
        {
            yield return null;

            string says = Station("sawhorse").Prompt(Player);
            StringAssert.Contains(Runtime.Content.Item("log").Display, says);
            StringAssert.Contains(Runtime.Content.Item("offcut").Display, says);
        }

        [UnityTest]
        public IEnumerator TheSawWantsBothHandsInTurn()
        {
            var station = Station("sawhorse");
            Assert.AreEqual(HandStation.Motion.Pull, station.Move, "Der Saegebock saegt nicht");

            Assert.AreEqual(0, Runtime.Company.PickUp(new ItemKey("log", "spruce"), 1));
            Runtime.Company.Pack.SelectFilled();

            station.BeginHold(Player);

            yield return new WaitForSeconds(0.3f);
            float before = station.Progress;
            station.PullSide(-1);
            float afterPull = station.Progress;
            Assert.Greater(afterPull, before, "Der erste Zug bringt nichts");
            Assert.Greater(station.LastStroke, 0f);
            Assert.AreEqual(1, station.NextSide, "Nach dem Zug kommt nicht der Schub");

            yield return new WaitForSeconds(0.3f);
            station.PullSide(1);
            float afterPush = station.Progress;
            Assert.Greater(afterPush, afterPull, "Der Schub bringt nichts");

            // Same side again, that is a jam.
            yield return new WaitForSeconds(0.3f);
            station.PullSide(1);

            Assert.Less(station.Progress, afterPush, "Zweimal dieselbe Seite kostet nichts");
            Assert.IsTrue(station.Stuck, "Die Saege verkantet nicht");
            Assert.AreEqual(0f, station.LastStroke);

            station.EndHold(Player);
            yield return null;
        }

        [UnityTest]
        public IEnumerator WeightSlowsThePlayerDown()
        {
            Assert.AreEqual(0f, Runtime.Company.Pack.Weight);

            Runtime.Company.PickUp(new ItemKey("log", "beech"), 1);
            Assert.Greater(Runtime.Company.Pack.Load(Runtime.Company.CarryLimit), 0.7f,
                           "Ein Stamm macht den Rucksack nicht schwer");

            Assert.AreEqual(1, Runtime.Company.PickUp(new ItemKey("log", "beech"), 1),
                            "Zwei Staemme gehen nicht auf einmal");

            Runtime.Company.UnlockedUpgrades.Add("handcart");
            Assert.AreEqual(0, Runtime.Company.PickUp(new ItemKey("log", "beech"), 1),
                            "Mit Handwagen muessen zwei gehen");

            yield return null;
        }

        /// <summary>
        /// A tree with nothing solid on it is a picture. You walk through it, and the axe
        /// goes through it too, because the ray that finds what you are looking at needs
        /// something to hit.
        /// </summary>
        [Test]
        public void EinBaumIstFestUndWirdGetroffen()
        {
            var tree = OwnTree();
            Assert.IsNotNull(tree, "Kein Baum im Wald");

            var solid = tree.GetComponent<Collider>();
            Assert.IsNotNull(solid, "Der Baum hat keine Hitbox");
            Assert.IsTrue(solid.enabled, "Die Hitbox des Baums ist aus");

            var trunk = tree.transform.position + Vector3.up * 1.2f;
            var from = trunk + new Vector3(1.4f, 0f, 0f);

            // The tree's own hitbox is asked, not the wood as a whole. In a stand the next
            // trunk is a metre away and would answer for this one.
            RaycastHit hit;
            Assert.IsTrue(solid.Raycast(new Ray(from, Vector3.left), out hit, 3f),
                          "Der Strahl geht durch den Baum hindurch");

            Assert.AreSame(tree, solid.GetComponentInParent<FellableTree>(),
                           "Die Hitbox gehoert zu keinem Baum");
        }

        /// <summary>
        /// A hitbox that a test can see is not the same as one that stops a body. This one
        /// walks the player into a trunk and into the mountain behind the wood and looks at
        /// where he ends up, because walking through the scenery is what a player notices
        /// first and a raycast never does.
        /// </summary>
        [UnityTest]
        public IEnumerator DerSpielerKommtNichtDurchStammUndFels()
        {
            var tree = OwnTree();
            Assert.IsNotNull(tree, "Kein Baum im Wald");

            var trunk = tree.transform.position;
            yield return Walk(trunk + new Vector3(1.4f, 0.6f, 0f), new Vector3(-1f, 0f, 0f), 60);

            Assert.Greater(Flat(Bootstrap.Player.transform.position, trunk), 0.4f,
                           "Der Spieler steht im Baum");

            // The ring of scenery between the sectors and the range. It had no hitboxes at
            // all, which is why eighty trees out there were a picture to walk through.
            var far = GameObject.Find("Fernstamm fest");
            Assert.IsNotNull(far, "Kein Fernwald");

            var stem = far.transform.position;
            var side = new Vector3(stem.x, 0f, stem.z).normalized;

            yield return Walk(stem + side * 1.4f + Vector3.up * 0.6f, -side, 60);

            Assert.Greater(Flat(Bootstrap.Player.transform.position, stem), 0.4f,
                           "Der Spieler steht im Fernwald");

            var peak = GameObject.Find("Berg 0");
            Assert.IsNotNull(peak, "Keine Berge um das Tal");

            // The cone is as wide as its scale, so half of that is where the rock begins.
            float radius = peak.transform.localScale.x * 0.5f;
            var middle = peak.transform.position;

            // Stand at the foot on the valley side and walk straight at the rock.
            var outward = new Vector3(middle.x, 0f, middle.z).normalized;
            var from = new Vector3(middle.x, 0.6f, middle.z) - outward * (radius + 2.5f);

            yield return Walk(from, outward, 120);

            Assert.Greater(Flat(Bootstrap.Player.transform.position, middle), radius * 0.6f,
                           "Der Spieler steht im Berg");
        }

        /// <summary>Puts the player down and lets him walk, the way a hand would hold a key.</summary>
        static IEnumerator Walk(Vector3 from, Vector3 toward, int steps)
        {
            var player = Bootstrap.Player;
            var body = player.GetComponent<CharacterController>();

            body.enabled = false;
            player.transform.position = from;
            body.enabled = true;

            yield return null;

            for (int i = 0; i < steps; i++)
            {
                body.Move(toward.normalized * 0.07f + Vector3.down * 0.03f);
                yield return null;
            }
        }

        /// <summary>How far apart two places are on the floor, height left out of it.</summary>
        static float Flat(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>
        /// The axe is bought, not given. Until then the first tree has to come down by hand,
        /// slowly, or the game starts with nothing to do.
        /// </summary>
        [UnityTest]
        public IEnumerator OhneAxtFaelltEinBaumMitDerHand()
        {
            var tree = OwnTree();
            Assert.IsNotNull(tree, "Kein Baum im Wald");
            Assert.AreEqual(1f, Runtime.Company.ToolBonus("fell_speed", Runtime.Content),
                            "Fuer den Test darf keine Axt im Rucksack liegen");

            while (tree.Stuck) yield return null;

            float health = tree.Health;
            tree.Interact(Player);

            Assert.Less(tree.Health, health, "Mit blossen Haenden passiert gar nichts");
        }

        /// <summary>
        /// The bar gets harder with every stroke that lands. That is the point while one piece
        /// is being worked, and it is a wall when the next piece starts where the last one
        /// ended.
        /// </summary>
        [Test]
        public void JedesStueckFaengtBeimGleichenTaktAn()
        {
            var station = Station("bench");
            Assert.IsNotNull(station, "Keine Werkbank in der Werkstatt");

            Assert.AreEqual(0, Runtime.Company.PickUp(new ItemKey("billet", "spruce"), 1),
                            "Der Rucksack nimmt nichts an");
            Runtime.Company.Pack.SelectFilled();

            station.Bar.Overwrite(7, 0.5f);
            station.BeginHold(Player);

            Assert.AreEqual(0, station.Bar.Level,
                            "Das neue Stueck faengt da an, wo das letzte aufgehoert hat");

            station.EndHold(Player);
        }

        [UnityTest]
        public IEnumerator ChoppingFellsATreeAndLeavesLogs()
        {
            var tree = OwnTree();
            Assert.IsNotNull(tree, "Kein Baum im Wald");

            int before = CountInWorld("log");
            long felled = Runtime.Company.TreesFelled;

            // Low enough that even a swing beside the beat brings it down, once the axe is free
            // again after whatever the test before did.
            while (tree.Stuck) yield return null;
            tree.Health = 0.5f;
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
            Assert.AreEqual(3000 - Runtime.Content.Upgrade("sharp_axe").PriceCents,
                            Runtime.Company.Wallet.Balance.Cents, "Der Preis wird nicht abgezogen");

            Assert.IsFalse(Shop.Buy("quick_chuck"), "Ohne Voraussetzung darf nichts gekauft werden");

            yield return null;
        }

        [UnityTest]
        public IEnumerator ToolsOnlyWorkWhileYouCarryThem()
        {
            Runtime.Company.Wallet.Earn(Money.FromEuro(100.0));

            float plain = Runtime.Company.Power("lathe_speed", Runtime.Content);
            Assert.AreEqual(1f, plain);

            // Buying it is not enough, it has to be with you.
            Assert.IsTrue(Runtime.Company.TryBuyUpgrade(Runtime.Content.Upgrade("sharp_chisel")),
                          "Das Beitel laesst sich nicht kaufen");
            Assert.IsTrue(Runtime.Company.Owns("chisel"), "Das Beitel ist nach dem Kauf nirgends");
            Assert.Greater(Runtime.Company.Power("lathe_speed", Runtime.Content), plain,
                           "Das Beitel im Rucksack wirkt nicht");

            Runtime.Company.Pack.Items.Clear();
            Assert.AreEqual(plain, Runtime.Company.Power("lathe_speed", Runtime.Content),
                            "Ein verlorenes Beitel wirkt weiter");
            Assert.IsTrue(Runtime.Company.TryBuyUpgrade(Runtime.Content.Upgrade("sharp_chisel")),
                          "Ein verlorenes Beitel laesst sich nicht neu kaufen");

            yield return null;
        }

        /// <summary>
        /// Without this the forest runs out and with it the game. A stump has to turn back into
        /// a tree, and only count as one when it is grown.
        /// </summary>
        [UnityTest]
        public IEnumerator AFelledTreeGrowsBack()
        {
            var grove = Grove.Instance;
            Assert.IsNotNull(grove, "Kein Wald mit Nachwuchs");

            var tree = OwnTree();
            int before = Object.FindObjectsByType<FellableTree>(FindObjectsSortMode.None).Length;
            int growing = grove.Growing;

            while (tree.Stuck) yield return null;
            tree.Health = 0.5f;
            tree.Interact(Player);

            float waited = 0f;
            while (waited < 6f && tree != null)
            {
                waited += Time.deltaTime;
                yield return null;
            }

            Assert.Greater(grove.Growing, growing, "Auf dem Stumpf waechst nichts nach");
            Assert.Less(Object.FindObjectsByType<FellableTree>(FindObjectsSortMode.None).Length, before,
                        "Der Setzling zaehlt sofort als Baum");

            // The console grows them on the spot, which is also how a test gets there.
            grove.RushAll();
            yield return null;

            Assert.AreEqual(before, Object.FindObjectsByType<FellableTree>(FindObjectsSortMode.None).Length,
                            "Der ausgewachsene Baum laesst sich nicht faellen");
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
            StringAssert.Contains("Log", prompt, "Er sagt nicht, was er braucht");
        }

        /// <summary>
        /// The forest stands in rings. The one behind the hall is yours, everything further out
        /// belongs to somebody until you buy the right, and a tree you may not fell says so
        /// instead of quietly doing nothing.
        /// </summary>
        [UnityTest]
        public IEnumerator DerFerneWaldGehoertDirNochNicht()
        {
            FellableTree near = null;
            FellableTree far = null;

            foreach (var tree in Object.FindObjectsByType<FellableTree>(FindObjectsSortMode.None))
            {
                if (tree.SectorId == "home" && near == null) near = tree;
                if (tree.SectorId == "slope" && far == null) far = tree;
            }

            Assert.IsNotNull(near, "Kein Baum hinter der Halle");
            Assert.IsNotNull(far, "Kein Baum am Suedhang");

            Assert.IsTrue(near.CanInteract(Player), "Der eigene Wald ist gesperrt");
            Assert.IsFalse(far.CanInteract(Player), "Der fremde Wald laesst sich faellen");
            StringAssert.Contains(Runtime.Content.Sector("slope").Display, far.Prompt(Player));

            float health = far.Health;
            far.Interact(Player);
            Assert.AreEqual(health, far.Health, "Am fremden Baum wurde gehackt");

            Runtime.Company.Wallet.Earn(Money.FromEuro(600));
            Assert.IsTrue(Shop.Buy("forest_ridge"), "Der Kauf geht nicht durch");
            Assert.IsTrue(Shop.Buy("forest_slope"), "Der Kauf geht nicht durch");
            yield return null;

            Assert.IsTrue(far.CanInteract(Player), "Der gekaufte Wald bleibt gesperrt");
        }

        /// <summary>
        /// Five logs in the lane for money. The convenience has to stay expensive, and it has
        /// to really put wood on the ground.
        /// </summary>
        [UnityTest]
        public IEnumerator EineHolzlieferungLiegtInDerGasse()
        {
            int before = Object.FindObjectsByType<CarryableItem>(FindObjectsSortMode.None).Length;

            Runtime.Company.Wallet.SetBalance(Money.FromEuro(100));
            long purse = Runtime.Company.Wallet.Balance.Cents;

            Assert.IsTrue(Shop.BuyWood("spruce"), "Die Lieferung geht nicht durch");
            yield return null;

            int after = Object.FindObjectsByType<CarryableItem>(FindObjectsSortMode.None).Length;

            Assert.AreEqual(before + Pricing.LogsPerDelivery(Runtime.Content), after,
                            "Es liegen keine fuenf Staemme da");
            Assert.Less(Runtime.Company.Wallet.Balance.Cents, purse, "Die Lieferung war umsonst");

            // Wood that is not yours yet cannot be ordered either.
            Assert.IsFalse(Shop.BuyWood("teak"), "Teak kommt ohne Forstrecht");
        }

        /// <summary>
        /// A tree the firm is allowed to fell. The forest behind the hall is ours from the
        /// start, everything further out needs a right, and a test about chopping wants one it
        /// may chop.
        /// </summary>
        static FellableTree OwnTree()
        {
            foreach (var tree in Object.FindObjectsByType<FellableTree>(FindObjectsSortMode.None))
                if (tree.SectorId == "home" && !tree.Falling) return tree;

            return null;
        }
    }
}
