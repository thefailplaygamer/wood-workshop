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
    /// Machines in the running game: bought, delivered, standing somewhere, running or not
    /// running for a reason. The factory itself is tested without Unity, this is about the
    /// hall: that a body appears, that somebody standing next to it counts, and that nothing
    /// may be put down inside the workbench.
    /// </summary>
    public sealed class M3Tests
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

            if (Crate.Open != null) Crate.Open.Close();
            if (Shop.Open != null) Shop.Open.Close();
            Machines.Clear();
            InputGate.Mode = InputGate.State.Play;

            // Away from the machines, so nothing counts as attended by accident.
            Park(new Vector3(0f, 0.2f, -1.5f));
            yield return null;
        }

        void Park(Vector3 at)
        {
            var body = Player.GetComponent<CharacterController>();
            if (body != null) body.enabled = false;

            Player.transform.position = at;

            if (body != null) body.enabled = true;
        }

        static MachineThing Body(Machine machine)
        {
            foreach (var thing in Object.FindObjectsByType<MachineThing>(FindObjectsSortMode.None))
                if (ReferenceEquals(thing.Data, machine)) return thing;

            return null;
        }

        Machine Set(string kind, float x, float z)
        {
            string note;
            var machine = Runtime.Company.Factory.Place(Runtime.Content, kind, x, z, 0f, out note);
            Assert.IsNotNull(machine, "Nicht hingestellt: " + note);
            return machine;
        }

        void Fill(Machine machine, string item, int count)
        {
            machine.Input.Add(new ItemKey(item, "spruce"), count);
        }

        /// <summary>
        /// A roof over this machine. The spots in here are out in the yard, and these tests are
        /// about automation and not about the weather, so the penalty is taken off.
        /// </summary>
        void Roof(Machine machine)
        {
            // The fixture keeps its company, so a roof from an earlier test may already be here.
            if (Runtime.Company.Roofs.Covers(Runtime.Content, machine.X, machine.Z)) return;

            string note;
            Assert.IsNotNull(Runtime.Company.Roofs.Put(Runtime.Content, "canopy_large",
                                                       machine.X, machine.Z, 0f, out note),
                             "Kein Dach ueber der Maschine: " + note);
        }

        /// <summary>A bought machine stands in the yard and has a body you can walk up to.</summary>
        [UnityTest]
        public IEnumerator EineGekaufteMaschineStehtImHof()
        {
            var def = Runtime.Content.Machine("bandsaw");
            Assert.IsNotNull(def, "Die Bandsäge fehlt im Inhalt");

            Runtime.Company.Wallet.SetBalance(new Money(def.PriceCents));

            Assert.IsTrue(Shop.BuyMachine("bandsaw"), Shop.Notice);
            Assert.AreEqual(1, Runtime.Company.Factory.Count, "Sie steht nicht da");
            Assert.AreEqual(0L, Runtime.Company.Wallet.Balance.Cents, "Sie war umsonst");

            var machine = Runtime.Company.Factory.At(0);
            Assert.AreEqual(Machines.Delivery.x, machine.X, 0.6f, "Nicht im Hof");
            Assert.AreEqual(Machines.Delivery.y, machine.Z, 0.6f, "Nicht im Hof");

            yield return null;

            var body = Body(machine);
            Assert.IsNotNull(body, "Keine Maschine zu sehen");
            Assert.AreEqual(machine.X, body.transform.position.x, 0.01f);
            Assert.AreEqual(machine.Z, body.transform.position.z, 0.01f);
            Assert.AreEqual("Band saw, input is empty   [E] open   [F] move", body.Prompt(Player),
                            "Eine leere Maschine soll nach Holz fragen und nicht nach Leuten");
        }

        /// <summary>
        /// The line M3 is finished at: a machine that keeps producing with nobody in the hall.
        /// </summary>
        [UnityTest]
        public IEnumerator DerVollautomatProduziertOhneSpieler()
        {
            var machine = Set("bandsaw_feed", 1.8f, -4.2f);
            Roof(machine);
            Fill(machine, "log", 2);

            Park(new Vector3(0f, 0.2f, 2.9f));
            yield return null;

            long before = machine.Output.TotalItems;
            Assert.AreEqual(0, before);

            // Eight seconds of spruce is eighty ticks, and nobody is standing anywhere near.
            Runtime.Company.Factory.PowerSupply = Runtime.Company.PowerSupply;
            Runtime.Company.Factory.Step(Runtime.Content, 80);

            Assert.IsFalse(machine.Attended, "Jemand steht doch daneben");
            Assert.AreEqual(3, machine.Output.CountOf(new ItemKey("billet", "spruce")),
                            "Der Vollautomat produziert nicht allein");
        }

        /// <summary>The half automatic one is a tool: it runs while you stand at it.</summary>
        [UnityTest]
        public IEnumerator DieBandsaegeBrauchtJemandenDaneben()
        {
            var machine = Set("bandsaw", 2.4f, -4.6f);
            Roof(machine);
            Fill(machine, "log", 2);

            Park(new Vector3(0f, 0.2f, 0f));
            yield return null;
            yield return null;

            Assert.IsFalse(machine.Attended, "Aus fünf Metern zählt sie als bedient");

            Runtime.Company.Factory.PowerSupply = Runtime.Company.PowerSupply;
            Runtime.Company.Factory.Step(Runtime.Content, 80);
            Assert.AreEqual(0, machine.Output.TotalItems, "Sie läuft ohne jemanden");
            Assert.AreEqual(MachineStop.NoHand, machine.Stop);

            Park(new Vector3(2.4f, 0.2f, -3.5f));

            // The manager looks every quarter second, so one frame is not enough.
            yield return new WaitForSeconds(0.4f);

            Assert.IsTrue(machine.Attended, "Direkt daneben zählt nicht");

            Runtime.Company.Factory.Step(Runtime.Content, 80);
            Assert.AreEqual(3, machine.Output.CountOf(new ItemKey("billet", "spruce")),
                            "Mit jemandem daneben läuft sie auch nicht");
        }

        /// <summary>
        /// Where a machine may stand is a question about this hall: inside the walls or in the
        /// yard, and never inside the workbench.
        /// </summary>
        [UnityTest]
        public IEnumerator EineMaschineStehtNichtInDerWandUndNichtInDerWerkbank()
        {
            var machine = Set("bandsaw", 2.4f, -4.6f);
            yield return null;

            Assert.IsTrue(Machines.Fits(Runtime, machine, 0f, -1.0f, 0f), "Mitten in der Halle nicht");
            Assert.IsTrue(Machines.Fits(Runtime, machine, 2.4f, -4.6f, 0f), "Im Hof nicht");

            Assert.IsFalse(Machines.Fits(Runtime, machine, 0f, 2.4f, 0f), "Mitten in der Werkbank");
            Assert.IsFalse(Machines.Fits(Runtime, machine, -2.2f, 0f, 0f), "Mitten in der Drechselbank");
            Assert.IsFalse(Machines.Fits(Runtime, machine, 0f, 12f, 0f), "Draußen im Wald");
            Assert.IsFalse(Machines.Fits(Runtime, machine, 3.1f, 0f, 0f), "In der Ostwand");

            // Turned a quarter, the long side points the other way and it fits again.
            Assert.IsTrue(Machines.Fits(Runtime, machine, 2.6f, -1.6f, 90f), "Gedreht passt sie nicht");
        }

        /// <summary>A machine that is gone takes its body with it.</summary>
        [UnityTest]
        public IEnumerator WeggestelltIstAuchAusDerHalleVerschwunden()
        {
            var machine = Set("bandsaw", 2.4f, -4.6f);
            yield return null;

            Assert.IsNotNull(Body(machine), "Keine Maschine zu sehen");

            string note;
            Assert.IsTrue(Runtime.Company.Scrap(machine, out note), note);

            yield return null;
            yield return null;

            Assert.IsNull(Body(machine), "Die Maschine steht noch in der Halle");
        }

        /// <summary>
        /// The grindstone stands in the hall and puts the edge back on what you hold. Without
        /// it a blunt axe would be a dead end.
        /// </summary>
        [UnityTest]
        public IEnumerator DerSchleifsteinGibtDerAxtDieSchneideZurueck()
        {
            var stone = Object.FindAnyObjectByType<Grindstone>();
            Assert.IsNotNull(stone, "Kein Schleifstein in der Halle");

            Runtime.Company.PickUp(new ItemKey("axe"), 1);
            Runtime.Company.Pack.Selected = 0;
            Runtime.Company.SetEdge("axe", 0.2f);

            StringAssert.Contains("20", stone.Prompt(Player), "Er sagt nicht, wie stumpf sie ist");

            stone.BeginHold(Player);
            for (int i = 0; i < 30; i++) stone.Hold(Player, 0.1f);
            stone.EndHold(Player);

            Assert.Greater(Runtime.Company.Edge("axe"), 0.2f, "Schleifen bringt nichts");
            yield return null;

            // Long enough and it is sharp, and then it stops saying anything else.
            for (int i = 0; i < 60; i++) stone.Hold(Player, 0.1f);
            Assert.AreEqual(1f, Runtime.Company.Edge("axe"), 0.001f, "Es wird nie ganz scharf");
            StringAssert.Contains(Runtime.Content.Item("axe").Display, stone.Prompt(Player));

            yield return null;
        }

        /// <summary>Nothing in your hand, nothing to sharpen, and it says so.</summary>
        [UnityTest]
        public IEnumerator DerSchleifsteinOhneWerkzeugSagtWasFehlt()
        {
            var stone = Object.FindAnyObjectByType<Grindstone>();
            Assert.IsNotNull(stone, "Kein Schleifstein in der Halle");

            Runtime.Company.Pack.Items.Clear();

            Assert.IsNull(Grindstone.Tool(Player, Runtime), "Eine leere Hand hält ein Werkzeug");

            stone.BeginHold(Player);
            stone.Hold(Player, 1f);
            stone.EndHold(Player);

            yield return null;
        }

        /// <summary>
        /// The barn is bought, not built by hand, and until it is bought the ground behind the
        /// north wall is not a place to stand a machine.
        /// </summary>
        [UnityTest]
        public IEnumerator DieScheuneOeffnetDieNordwandUndGibtPlatz()
        {
            var machine = Set("bandsaw", 2.4f, -4.6f);
            yield return null;

            Assert.IsFalse(Machines.Fits(Runtime, machine, 0f, 5.8f, 0f),
                           "Hinter der Nordwand ist schon Platz");

            Runtime.Company.Wallet.Earn(Money.FromEuro(400));
            Assert.IsTrue(Shop.Buy("barn"), "Der Kauf geht nicht durch");
            yield return null;

            Assert.IsTrue(Machines.Fits(Runtime, machine, 0f, 5.8f, 0f), "In der Scheune ist kein Platz");
            Assert.IsFalse(Machines.Fits(Runtime, machine, WorldBuilder.BarnDoor, 3.1f, 90f),
                           "Die Tür lässt sich zustellen");
            Assert.IsFalse(Machines.Fits(Runtime, machine, 2.0f, 3.1f, 0f),
                           "Mitten in der Nordwand, neben der Tür");
            Assert.IsFalse(Machines.Fits(Runtime, machine, 0f, 8.6f, 0f), "Hinter der Scheune steht sie auch");

            var barn = Bootstrap.WorldRoot.Find("Barn");
            Assert.IsNotNull(barn, "Die Scheune steht nicht");

            // The same name, but the wall has a way through where the door is.
            var wall = Bootstrap.WorldRoot.Find("Wall north");
            Assert.IsNotNull(wall, "Die Nordwand ist ganz verschwunden");
            Assert.IsFalse(Physics.CheckBox(new Vector3(WorldBuilder.BarnDoor, 1f, 3.2f),
                                            new Vector3(0.4f, 0.7f, 0.4f), Quaternion.identity,
                                            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore),
                           "Die Tür ist zu");

            // Bought twice is still one barn.
            WorldBuilder.Fit(Runtime);
            yield return null;

            int barns = 0;
            for (int i = 0; i < Bootstrap.WorldRoot.childCount; i++)
                if (Bootstrap.WorldRoot.GetChild(i).name == "Barn") barns++;

            Assert.AreEqual(1, barns, "Die Scheune steht doppelt");
        }

        /// <summary>
        /// The works grow in steps and every step is bought. Beside the garage is meadow until
        /// the annex is paid for, the corner behind it is meadow until the hall is, and the
        /// hall waits for both rooms it is knocked through.
        /// </summary>
        [UnityTest]
        public IEnumerator DerAnbauUndDieHalleWachsenInStufen()
        {
            var machine = Set("bandsaw", 2.4f, -4.6f);
            yield return null;

            Assert.IsFalse(Machines.Fits(Runtime, machine, 6.3f, 0f, 0f),
                           "Neben der Garage ist schon Platz");

            Runtime.Company.Wallet.Earn(Money.FromEuro(900));

            Assert.IsFalse(Shop.Buy(WorldBuilder.BigHall), "Die Halle gibt es ohne die Raeume davor");
            Assert.IsTrue(Shop.Buy(WorldBuilder.Annex), "Der Anbau wird nicht verkauft");
            yield return null;

            Assert.IsTrue(Machines.Fits(Runtime, machine, 6.3f, 0f, 0f), "Im Anbau ist kein Platz");
            Assert.IsTrue(Machines.Fits(Runtime, machine, 3.2f, -1.6f, 90f),
                          "Quer in der Tuer steht sie nicht");
            Assert.IsFalse(Machines.Fits(Runtime, machine, 3.2f, 1.5f, 0f),
                           "Mitten in der Ostwand, neben der Tuer");

            var annex = Bootstrap.WorldRoot.Find("Annex");
            Assert.IsNotNull(annex, "Der Anbau steht nicht");
            Assert.IsNotNull(annex.Find("Floor"), "Der Anbau hat keinen Boden");

            var east = Bootstrap.WorldRoot.Find("Wand Ost");
            Assert.IsNotNull(east, "Die Ostwand ist ganz verschwunden");
            Assert.IsNotNull(east.Find("Wand Ost Sturz"), "Die Tuer hat keinen Sturz");

            Assert.IsFalse(Machines.Fits(Runtime, machine, 6.3f, 6.4f, 0f),
                           "In der Ecke ist schon Platz");

            Assert.IsTrue(Shop.Buy(WorldBuilder.BarnRoom), "Die Scheune wird nicht verkauft");
            Assert.IsTrue(Shop.Buy(WorldBuilder.BigHall), "Die Halle wird nicht verkauft");
            yield return null;

            Assert.IsTrue(Machines.Fits(Runtime, machine, 6.3f, 6.4f, 0f), "In der Halle ist kein Platz");

            var hall = Bootstrap.WorldRoot.Find("Halle");
            Assert.IsNotNull(hall, "Die Halle steht nicht");
            Assert.IsNotNull(hall.Find("Wand West"), "Die Halle hat keinen Weg zur Scheune");

            var barn = Bootstrap.WorldRoot.Find("Barn");
            Assert.IsNotNull(barn, "Die Scheune steht nicht");
            Assert.IsNotNull(barn.Find("Wall east/Wall east Sturz"),
                             "Die Scheune ist zur Halle hin noch zu");

            // Built twice is still one hall.
            WorldBuilder.Fit(Runtime);
            yield return null;

            int halls = 0;
            for (int i = 0; i < Bootstrap.WorldRoot.childCount; i++)
                if (Bootstrap.WorldRoot.GetChild(i).name == "Halle") halls++;

            Assert.AreEqual(1, halls, "Die Halle steht doppelt");
        }
    }
}
