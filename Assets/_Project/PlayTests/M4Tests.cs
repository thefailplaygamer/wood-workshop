using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Production;
using WoodWorkshop.Game;

namespace WoodWorkshop.PlayTests
{
    /// <summary>
    /// Transport in the running game. The list of sections is tested without Unity, this is
    /// about the hall: that a section gets a body, that the parcels on it can be seen, and that
    /// a line really carries the work into the crate while the player stands on the other side
    /// of the room.
    /// </summary>
    public sealed class M4Tests
    {
        PlayerActor Player => Bootstrap.Player;
        GameRuntime Runtime => GameRuntime.Instance;

        [UnitySetUp]
        public IEnumerator Prepare()
        {
            yield return null;
            yield return null;

            GameFlow.Begin();

            Assert.IsNotNull(Runtime, "Kein GameRuntime, das Spiel startet nicht");
            Runtime.Persistence = false;
            Runtime.Company.Wallet.SetBalance(new Money(0));
            Runtime.Company.Store.Clear();
            Runtime.Company.Pack.Items.Clear();
            Runtime.Company.UnlockedUpgrades.Clear();
            Runtime.Company.Factory.Clear();
            Runtime.Company.Conveyors.Clear();
            Runtime.Company.Factory.PowerSupply = 9f;

            if (Crate.Open != null) Crate.Open.Close();
            if (Shop.Open != null) Shop.Open.Close();
            Machines.Clear();
            Belts.Clear();
            InputGate.Mode = InputGate.State.Play;

            // The far corner of the hall. Nothing down there counts as attended.
            Park(new Vector3(-2.6f, 0.2f, 2.9f));
            yield return null;
        }

        void Park(Vector3 at)
        {
            var body = Player.GetComponent<CharacterController>();
            if (body != null) body.enabled = false;

            Player.transform.position = at;

            if (body != null) body.enabled = true;
        }

        static BeltThing Body(Belt belt)
        {
            foreach (var thing in Object.FindObjectsByType<BeltThing>(FindObjectsSortMode.None))
                if (ReferenceEquals(thing.Data, belt)) return thing;

            return null;
        }

        Belt Lay(string kindId, float x, float z, float yaw = 0f, float height = 0.9f)
        {
            string note;
            var belt = Runtime.Company.Conveyors.Place(Runtime.Content, Runtime.Company.Factory,
                                                       kindId, x, z, yaw, height, out note);
            Assert.IsNotNull(belt, "Nicht hingelegt: " + note);
            return belt;
        }

        [UnityTest]
        public IEnumerator EinGekaufterAbschnittLiegtImHof()
        {
            Runtime.Company.Wallet.SetBalance(new Money(20000));

            Assert.IsTrue(Shop.BuyBelt("motor_belt"), Shop.Notice);
            yield return null;

            Assert.AreEqual(1, Runtime.Company.Conveyors.Count, "Nichts gekauft");

            var belt = Runtime.Company.Conveyors.At(0);
            var body = Body(belt);

            Assert.IsNotNull(body, "Kein Band in der Welt");
            Assert.AreEqual(Belts.Delivery.x, body.transform.localPosition.x, 0.01f);
            Assert.AreEqual(Belts.Delivery.y, body.transform.localPosition.z, 0.01f);
            Assert.AreEqual(Belts.TableHeight, body.transform.localPosition.y, 0.01f,
                            "Der Abschnitt liegt nicht auf Tischhöhe");
        }

        /// <summary>
        /// The finish line of this step: saw, belt, crate. The player stands in the far corner
        /// and the boards arrive in the crate anyway.
        /// </summary>
        [UnityTest]
        public IEnumerator EineLinieTraegtDieWareInDieKisteOhneSpieler()
        {
            string note;
            var saw = Runtime.Company.Factory.Place(Runtime.Content, "bandsaw_feed",
                                                    0f, -1.2f, 0f, out note);
            Assert.IsNotNull(saw, note);

            saw.Input.Add(new ItemKey("log", "spruce"), 2);

            var belt = Lay("motor_belt", 0.9f, 0f, 90f);
            yield return null;

            Assert.IsFalse(saw.Attended, "Jemand steht doch an der Säge");

            // Twenty-five seconds of workshop in one go. Two logs, one cut each, and the way
            // along the section.
            Runtime.Advance(250);
            yield return null;

            Assert.AreEqual(0, belt.Pieces, "Auf dem Band liegt noch alles");
            Assert.AreEqual(0, Runtime.Company.Conveyors.Nearest(0.9f, 0f, 0.1f).Pieces);

            int billets = Runtime.Company.Store.CountOf(new ItemKey("billet", "spruce"));
            Assert.Greater(billets, 0, "Nichts in der Kiste, " + BeltThing.Says(belt));
            Assert.AreEqual(6, billets, "Nicht alle Abschnitte sind angekommen");
        }

        [UnityTest]
        public IEnumerator EinPaketIstAufDemBandZuSehen()
        {
            var belt = Lay("crank_belt", 0.9f, 0f, 90f);
            yield return null;

            var body = Body(belt);
            Assert.IsNotNull(body, "Kein Band in der Welt");

            int before = body.transform.childCount;

            Runtime.Company.Conveyors.PutOn(Runtime.Content, belt, new ItemKey("billet", "spruce"), 2);
            yield return null;

            Assert.Greater(body.transform.childCount, before, "Das Paket hat keinen Körper");

            Runtime.Company.Conveyors.Step(Runtime.Content, Runtime.Company.Factory, Belts.Ends, 10);
            yield return null;

            Assert.AreEqual(BeltStop.NoCrank, belt.Stop, "Das Kurbelband läuft von allein");
        }

        [UnityTest]
        public IEnumerator EinAbschnittLiegtNichtInDerWerkbank()
        {
            string note;
            var belts = Runtime.Company.Conveyors;

            Assert.IsNull(belts.Place(Runtime.Content, Runtime.Company.Factory, "motor_belt",
                                      0f, 2.4f, 0f, 0.9f, out note),
                          "Ein Abschnitt liegt in der Werkbank");

            var free = Lay("motor_belt", 0.9f, 0f, 90f);

            Assert.IsFalse(Belts.Fits(Runtime, free, 0f, 20f, 0f, 0.9f),
                           "Ein Abschnitt liegt außerhalb der Halle");
            Assert.IsFalse(Belts.Fits(Runtime, free, 0f, 2.4f, 0f, 0.9f),
                           "Die Werkbank gilt beim Tragen nicht");
            Assert.IsTrue(Belts.Fits(Runtime, free, 0.9f, 0f, 90f, 0.9f),
                          "Der eigene Platz gilt plötzlich als besetzt");

            yield return null;
        }

        [UnityTest]
        public IEnumerator WeggeraeumtIstAuchAusDerHalleVerschwunden()
        {
            var belt = Lay("motor_belt", 0.9f, 0f, 90f);
            yield return null;

            Assert.IsNotNull(Body(belt), "Kein Band in der Welt");

            string note;
            Assert.IsTrue(Runtime.Company.ScrapBelt(belt, out note), note);
            yield return null;
            yield return null;

            Assert.AreEqual(0, Runtime.Company.Conveyors.Count);
            Assert.IsNull(Body(belt), "Der Körper steht noch in der Halle");
        }

        /// <summary>
        /// A sorter is set by pressing it, one item at a time, and the last press sets it back
        /// to nothing. Everything the player needs for it sits in the prompt.
        /// </summary>
        [UnityTest]
        public IEnumerator EinSortiererWirdDurchDrueckenEingestellt()
        {
            var sorter = Lay("sorter", 0.9f, 0f, 90f);
            yield return null;

            var body = Body(sorter);
            Assert.IsNotNull(body, "Kein Sortierer in der Welt");
            Assert.AreEqual("", sorter.Wanted, "Ein neuer Sortierer ist schon eingestellt");

            string open = body.Prompt(Player);
            StringAssert.Contains("Sorter", open, "Er sagt nicht, was er ist");

            body.Interact(Player);
            Assert.IsNotEmpty(sorter.Wanted, "Drücken stellt nichts ein");

            string first = sorter.Wanted;
            StringAssert.Contains(Runtime.Content.Item(first).Display, body.Prompt(Player),
                                  "Die Einstellung steht nicht im Hinweis");

            // Round and round until it is back at nothing, which has to happen.
            int presses = 0;
            while (sorter.Wanted.Length > 0 && presses < 40)
            {
                body.Interact(Player);
                presses++;
            }

            Assert.Less(presses, 40, "Die Liste hat kein Ende");
            Assert.AreEqual("", sorter.Wanted);

            body.Interact(Player);
            Assert.AreEqual(first, sorter.Wanted, "Danach fängt die Liste nicht wieder vorne an");
        }

        /// <summary>
        /// Two lines into one junction and one line out, in the hall, with the player standing
        /// somewhere else. The numbers are tested without Unity, this is about the hall really
        /// putting the pieces in the crate.
        /// </summary>
        [UnityTest]
        public IEnumerator EineZusammenfuehrungBringtBeideLinienInDieKiste()
        {
            // The crate sits at 2.3 / 0, so the junction looks at it from the west.
            var merger = Lay("merger", 1.0f, 0f, 90f);
            var left = Lay("motor_belt", -0.17f, 0f, 90f);
            var right = Lay("motor_belt", 0.6f, -1.2f);

            Runtime.Company.Conveyors.PutOn(Runtime.Content, left, new ItemKey("blank", "spruce"), 1);
            Runtime.Company.Conveyors.PutOn(Runtime.Content, right, new ItemKey("billet", "spruce"), 1);

            yield return null;

            Runtime.Advance(200);
            yield return null;

            Assert.AreEqual(1, Runtime.Company.Store.CountOf(new ItemKey("blank", "spruce")),
                            "Von links kommt nichts an, " + BeltThing.Says(left));
            Assert.AreEqual(1, Runtime.Company.Store.CountOf(new ItemKey("billet", "spruce")),
                            "Von rechts kommt nichts an, " + BeltThing.Says(right));
        }

        /// <summary>
        /// The press turns the sawdust of the whole day into something worth selling, and the
        /// extraction is what gets the sawdust out of the machines and into the box.
        /// </summary>
        [UnityTest]
        public IEnumerator DiePresseMachtBrikettsAusDenSpaenen()
        {
            Runtime.Company.Store.Add(new ItemKey("sawdust"), 40);

            string note;
            var press = Runtime.Company.Factory.Place(Runtime.Content, "briquette_press",
                                                     0f, -1.4f, 0f, out note);
            Assert.IsNotNull(press, "Die Presse steht nicht: " + note);
            yield return null;

            press.Input.Add(new ItemKey("sawdust"), 40);

            // Half automatic: it runs while somebody stands next to it, and in a test nobody
            // walks, so the standing is said outright.
            press.Attended = true;
            Runtime.Advance(250);

            Assert.AreEqual(2, press.Output.CountOf(new ItemKey("briquette")),
                            "Aus vierzig Spänen werden keine zwei Briketts");
            Assert.Greater(Runtime.Content.Item("briquette").BaseValueCents,
                           Runtime.Content.Item("sawdust").BaseValueCents * 20,
                           "Pressen bringt nichts ein");
        }

        /// <summary>
        /// Both purchases change the box, and the shelves stand in the hall where you can see
        /// them, because a number that only lives in a window is no reason to spend money.
        /// </summary>
        [UnityTest]
        public IEnumerator RegaleStehenInDerHalleUndDieAbsaugungZieht()
        {
            Assert.IsNull(Bootstrap.WorldRoot.Find("Shelves"), "Die Regale stehen schon da");

            Runtime.Company.Wallet.Earn(Money.FromEuro(300));
            Assert.IsTrue(Shop.Buy("shelves"), "Der Kauf geht nicht durch");
            yield return null;

            Assert.IsNotNull(Bootstrap.WorldRoot.Find("Shelves"), "Die Regale stehen nicht");
            Assert.AreEqual(72, Runtime.Company.Store.SlotCount, "Die Kiste fasst nicht mehr");

            // Both boxes are the same store, and a belt has to find it at either of them.
            var rack = WorldThings.Box("shelves");
            Assert.IsNotNull(rack, "Am Regal ist nichts zu greifen");

            var box = WorldThings.Box();
            Assert.IsNotNull(box, "Keine Kiste in der Halle");

            var at = box.transform.position;
            Assert.AreSame(Runtime.Company.Store, Belts.Ends.Taking(at.x, at.z, 0.9f),
                           "An der Kiste findet ein Band das Lager nicht");

            at = rack.transform.position;
            Assert.AreSame(Runtime.Company.Store, Belts.Ends.Taking(at.x, at.z, 0.9f),
                           "Am Regal findet ein Band das Lager nicht");

            Assert.IsTrue(Shop.Buy("extraction"), "Der Kauf geht nicht durch");
            Assert.AreSame(Runtime.Company.Store, Runtime.Company.Factory.Dust,
                           "Die Absaugung hängt an nichts");
        }


        /// <summary>
        /// Sanding by hand is the first of the four steps at the workbench, and the bench only
        /// takes the dowel that still needs it. A waxed one it leaves alone.
        /// </summary>
        [UnityTest]
        public IEnumerator SchleifenVonHandGehtNurMitRohemDuebel()
        {
            var bench = Bench();
            Assert.IsNotNull(bench, "Keine Werkbank in der Halle");

            var pack = Player.Carry.Pack;
            pack.Items.Clear();
            pack.Items.Add(new ItemKey("dowel_8x40", "spruce", Quality.Waxed), 1);
            pack.Items.Add(new ItemKey("dowel_8x40", "spruce"), 1);
            yield return null;

            pack.Selected = 0;
            Assert.IsFalse(bench.CanInteract(Player), "Der gewachste Duebel darf auf die Werkbank");

            pack.Selected = 1;
            Assert.IsTrue(bench.CanInteract(Player), "Der rohe Duebel darf nicht auf die Werkbank");

            yield return null;
        }

        /// <summary>
        /// The stack shows what is on it. Logs in the box indoors are none of its business.
        /// </summary>
        [UnityTest]
        public IEnumerator DerHolzstapelZeigtWasImLagerLiegt()
        {
            var pile = Object.FindFirstObjectByType<LogPile>();
            Assert.IsNotNull(pile, "Kein Holzstapel im Hof");
            Assert.Greater(pile.Holds, 4, "Auf dem Stapel ist kaum Platz");

            Runtime.Company.Pile.Clear();
            Runtime.Company.Store.Add(new ItemKey("log", "spruce"), 5);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(0, pile.Lying, "Der Stapel zeigt, was in der Kiste liegt");

            Runtime.Company.Pile.Add(new ItemKey("log", "spruce"), 3);
            yield return new WaitForSeconds(0.4f);

            Assert.AreEqual(3, pile.Lying, "Die abgelegten Staemme fehlen auf dem Stapel");
            Assert.AreEqual(3, Shown(pile), "Es liegen nicht so viele Staemme da wie gezaehlt");

            Assert.AreEqual(5, Runtime.Company.Store.TotalItems, "Der Stapel greift in die Kiste");

            Runtime.Company.Pile.Clear();
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(0, Shown(pile), "Der verkaufte Stapel liegt immer noch da");
        }

        /// <summary>
        /// Whatever somebody carries is held in front of them. Every item in the game, with an
        /// apron on, and none of it may reach into the chest.
        /// </summary>
        [UnityTest]
        public IEnumerator NichtsGetragenesStecktImKoerper()
        {
            var figure = Figure.Build(Bootstrap.WorldRoot, "Traeger", new Look { Apron = "apron_leather" });
            figure.Root.position = new Vector3(0f, 50f, 0f);
            figure.Root.localScale = Vector3.one;
            yield return null;

            var chest = Around(figure.Torso);

            foreach (var id in Runtime.Content.Items.Keys)
            {
                var piece = ItemFactory.Spawn(new ItemKey(id, "spruce"), Vector3.zero);
                yield return null;
                piece.OnHeld(figure.Hold, figure);
                figure.Pose(0f, true, false, 0f);

                Assert.IsFalse(Around(piece.transform).Intersects(chest), id + " steckt im Koerper");
                Object.Destroy(piece.gameObject);
            }

            Object.Destroy(figure.Root.gameObject);
        }

        static Bounds Around(Transform thing)
        {
            var parts = thing.GetComponentsInChildren<Renderer>();
            var box = parts[0].bounds;
            foreach (var part in parts) box.Encapsulate(part.bounds);
            return box;
        }

        /// <summary>You walk around somebody and not through them, but nobody is locked in.</summary>
        [UnityTest]
        public IEnumerator UmLeuteGehtManHerum()
        {
            var other = new GameObject("Jemand").transform;
            other.position = new Vector3(0.5f, 0f, 0f);
            People.Join(other);

            var step = People.Around(Vector3.zero, Vector3.right);
            Assert.Less(step.x, 0.4f, "Man laeuft durch jemanden hindurch");
            Assert.Greater(step.x, 0f, "Man bleibt an jemandem haengen");
            Assert.AreEqual(1f, People.Around(Vector3.zero, Vector3.left).magnitude, 0.001f, "Weg geht es auch nicht mehr");
            Assert.Less(People.Ahead(new Vector3(-0.6f, 1.5f, 0f), Vector3.right, 1.6f, 0.2f), 0.8f,
                        "Getragenes geht durch jemanden hindurch");

            Object.Destroy(other.gameObject);
            yield return null;
            Assert.AreEqual(1f, People.Around(Vector3.zero, Vector3.right).magnitude, 0.001f, "Wer weg ist, steht noch im Weg");
        }

        /// <summary>Every wood grows a tree with a bark and leaves of its own.</summary>
        [Test]
        public void JedeHolzartHatIhreEigeneRinde()
        {
            var barks = new System.Collections.Generic.HashSet<Material>();
            var leaves = new System.Collections.Generic.HashSet<Material>();

            foreach (var wood in Runtime.Content.Woods.Keys)
            {
                Assert.IsTrue(barks.Add(Materials.BarkFor(wood)), wood + " hat die Rinde eines anderen Baums");
                Assert.IsTrue(leaves.Add(Materials.LeavesFor(wood, 0)), wood + " hat das Laub eines anderen Baums");
            }
        }

        /// <summary>How many logs are actually lying on the frame.</summary>
        static int Shown(LogPile pile)
        {
            int many = 0;
            foreach (var child in pile.GetComponentsInChildren<Transform>())
                if (child.name.StartsWith("Stammholz") && child.gameObject.activeInHierarchy) many++;
            return many;
        }

        /// <summary>
        /// A belt may end at the stack like at the box, and what it brings lies on the stack.
        /// </summary>
        [Test]
        public void DerHolzstapelIstEinLagerplatz()
        {
            var pile = Object.FindFirstObjectByType<LogPile>();
            Assert.IsNotNull(pile, "Kein Holzstapel im Hof");

            Crate found = null;
            foreach (var crate in Object.FindObjectsByType<Crate>(FindObjectsSortMode.None))
                if (crate.Id == "woodpile") found = crate;

            Assert.IsNotNull(found, "Am Holzstapel laesst sich nichts ablegen");

            var at = found.transform.position;
            Assert.AreSame(Runtime.Company.Pile, Belts.Ends.Taking(at.x, at.z, 0f),
                           "Am Holzstapel findet ein Band den Stapel nicht");
            Assert.AreEqual(1, Runtime.Company.Pile.Add(new ItemKey("blank", "spruce"), 1),
                            "Auf dem Stapel liegt etwas anderes als Staemme");
        }

        static HandStation Bench()
        {
            foreach (var station in Object.FindObjectsByType<HandStation>(FindObjectsSortMode.None))
                if (station.StationId == "bench") return station;

            return null;
        }
    }
}
