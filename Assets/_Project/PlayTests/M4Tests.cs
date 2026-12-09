using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using WoodWorkshop.Core;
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
    }
}
