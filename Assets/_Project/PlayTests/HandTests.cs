using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using WoodWorkshop.Core;
using WoodWorkshop.Game;
using WoodWorkshop.UI;

namespace WoodWorkshop.PlayTests
{
    /// <summary>
    /// What the mouse does in the windows and what the key does at a bench: dragging a stack
    /// from slot to slot, the name under the mouse, and work that goes on after the key.
    /// </summary>
    public sealed class HandTests
    {
        GameRuntime Runtime => GameRuntime.Instance;
        CompanyState Company => Runtime.Company;
        PlayerActor Player => Bootstrap.Player;

        [UnitySetUp]
        public IEnumerator Prepare()
        {
            yield return null;
            yield return null;
            Runtime.Persistence = false;
            GameFlow.Begin();
            Company.Pack.Items.Clear();
            Company.Store.Clear();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Afterwards()
        {
            if (Crate.Open != null) Crate.Open.Close();
            Company.Pack.Items.Clear();
            Company.Store.Clear();
            Company.Stand.Clear();
            GameFlow.Begin();
            yield return null;
        }

        IEnumerator OpenStore()
        {
            foreach (var crate in Object.FindObjectsByType<Crate>(FindObjectsSortMode.None))
                if (crate.Holds == Holder.Store) { crate.Interact(Player); break; }

            Assert.IsNotNull(Crate.Open, "Die Kiste geht nicht auf");
            for (int i = 0; i < 4; i++) yield return null;
        }

        /// <summary>The slot on screen that shows this place of the crate or of the pack.</summary>
        static VisualElement Slot(bool pack, int index)
        {
            SlotGrid first = null, last = null;
            Ui.Instance.Windows.Query<SlotGrid>().ForEach(grid =>
            {
                for (VisualElement e = grid; e != null; e = e.parent)
                    if (e.style.display == DisplayStyle.None) return;

                if (first == null) first = grid;
                last = grid;
            });

            return (pack ? last : first)[index];
        }

        /// <summary>
        /// Sends a mouse event to whatever lies on top at that spot, the way the panel does it.
        /// Asking the slot directly would hide it when something is lying in front of it.
        /// </summary>
        static void Mouse<T>(Vector2 at, EventType type, int button = 0, bool shift = false)
            where T : PointerEventBase<T>, new()
        {
            var root = Ui.Instance.Root;
            var raw = new Event
            {
                type = type, mousePosition = at, button = button,
                modifiers = shift ? EventModifiers.Shift : EventModifiers.None
            };

            using (var e = PointerEventBase<T>.GetPooled(raw))
            {
                e.target = root.panel.Pick(at) ?? root;
                root.SendEvent(e);
            }
        }

        static IEnumerator Drag(VisualElement from, VisualElement to, int button = 0) =>
            Drag(from.worldBound.center, to.worldBound.center, button);

        static IEnumerator Drag(Vector2 from, Vector2 to, int button = 0)
        {
            Mouse<PointerDownEvent>(from, EventType.MouseDown, button);
            yield return null;
            Mouse<PointerMoveEvent>(Vector2.Lerp(from, to, 0.5f), EventType.MouseDrag, button);
            yield return null;
            Mouse<PointerMoveEvent>(to, EventType.MouseDrag, button);
            yield return null;
            Mouse<PointerUpEvent>(to, EventType.MouseUp, button);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ZiehenLegtUmUndNichtNurDerKlick()
        {
            var log = new ItemKey("log", "spruce");
            var billet = new ItemKey("billet", "beech");
            Company.Pack.Items.AddAt(0, billet, 2);
            yield return OpenStore();

            // Out of the pack, into the crate, in one go.
            yield return Drag(Slot(true, 0), Slot(false, 3));
            Assert.IsFalse(Hand.Dragging, "Nach dem Loslassen haengt noch etwas an der Maus");
            Assert.AreEqual(2, Company.Store.Slot(3).Count, "Das Kantholz liegt nicht im Fach");
            Assert.AreEqual(0, Company.Pack.Items.TotalItems);

            // Within the crate as well.
            yield return Drag(Slot(false, 3), Slot(false, 7));
            Assert.AreEqual(2, Company.Store.Slot(7).Count, "In derselben Kiste geht es nicht");

            // Onto something else: the two trade places and the hand stays empty.
            Company.Store.AddAt(1, log, 1);
            yield return Drag(Slot(false, 1), Slot(false, 7));
            Assert.IsFalse(Hand.Dragging, "Das Getauschte haengt an der Maus");
            Assert.AreEqual(log, Company.Store.Slot(7).Key);
            Assert.AreEqual(billet, Company.Store.Slot(1).Key);

            // Beside every slot: it goes back to where it was.
            yield return Drag(Slot(false, 7).worldBound.center, new Vector2(3f, 3f));
            Assert.IsFalse(Hand.Dragging, "Daneben losgelassen, und es haengt noch fest");
            Assert.AreEqual(log, Company.Store.Slot(7).Key, "Der Stamm ist nicht zurueck");

            // The right button takes one along.
            yield return Drag(Slot(false, 1), Slot(true, 4), 1);
            Assert.AreEqual(1, Company.Pack.Items.Slot(4).Count, "Rechts zieht kein einzelnes Stueck");
            Assert.AreEqual(1, Company.Store.Slot(1).Count);
        }

        [UnityTest]
        public IEnumerator ZweiKlicksGehenWeiterhin()
        {
            Company.Pack.Items.AddAt(0, new ItemKey("billet", "beech"), 2);
            yield return OpenStore();

            yield return Drag(Slot(true, 0), Slot(true, 0));
            Assert.IsTrue(Hand.Dragging, "Ein Klick hebt nichts mehr auf");

            yield return Drag(Slot(false, 2), Slot(false, 2));
            Assert.IsFalse(Hand.Dragging);
            Assert.AreEqual(2, Company.Store.Slot(2).Count);

            var at = Slot(false, 2).worldBound.center;
            Mouse<PointerDownEvent>(at, EventType.MouseDown, 0, true);
            Mouse<PointerUpEvent>(at, EventType.MouseUp, 0, true);
            yield return null;
            Assert.AreEqual(2, Company.Pack.Items.TotalItems, "Umschalt und Klick wirft nicht mehr hinueber");
        }

        [UnityTest]
        public IEnumerator UeberEinemFachStehtDerName()
        {
            var key = new ItemKey("billet", "beech");
            Company.Store.AddAt(0, key, 2);
            yield return OpenStore();

            Mouse<PointerMoveEvent>(Slot(false, 0).worldBound.center, EventType.MouseMove);
            yield return null;
            Assert.AreEqual(key, SlotGrid.Pointed, "Das Fach merkt die Maus nicht");
            Assert.IsNotNull(Ui.Instance.Cursor.Q<Label>(className: "t"), "Kein Name am Fach");
            Assert.AreEqual(Runtime.Content.DisplayName(key),
                            Ui.Instance.Cursor.Q(className: "tip").Q<Label>().text);

            Mouse<PointerMoveEvent>(Slot(false, 1).worldBound.center, EventType.MouseMove);
            yield return null;
            Assert.IsTrue(SlotGrid.Pointed.IsEmpty, "Ein leeres Fach hat einen Namen");

            Mouse<PointerMoveEvent>(Slot(false, 0).worldBound.center, EventType.MouseMove);
            Crate.Open.Close();
            yield return null;
            Assert.IsTrue(SlotGrid.Pointed.IsEmpty, "Der Name bleibt nach dem Schliessen stehen");
        }

        /// <summary>One press starts the work, and it goes on until the same key or a few steps.</summary>
        [UnityTest]
        public IEnumerator EinDruckReichtBisZumWeggehen()
        {
            var horse = (HandStation)NetThings.Find("sawhorse");
            Company.Pack.Items.AddAt(0, new ItemKey("log", "spruce"), 1);
            Player.Carry.Select(0);

            var body = Player.GetComponent<CharacterController>();
            body.enabled = false;
            Player.transform.position = horse.transform.position + new Vector3(0f, 0.1f, -1.2f);
            body.enabled = true;

            var hands = Object.FindFirstObjectByType<Interactor>();
            hands.Begin(horse);
            for (int i = 0; i < 5; i++) yield return null;
            Assert.IsTrue(horse.Mine, "Ohne gehaltene Taste hoert die Arbeit auf");

            body.enabled = false;
            Player.transform.position += new Vector3(0f, 0f, -2f);
            body.enabled = true;
            yield return null;
            yield return null;
            Assert.IsFalse(horse.Working, "Weggegangen, und die Saege laeuft weiter");
        }

        /// <summary>Whoever has an axe on them swings the axe, and everybody can see it.</summary>
        [UnityTest]
        public IEnumerator AmBaumKommtDieAxtInDieHand()
        {
            Company.Pack.Items.AddAt(0, new ItemKey("billet", "beech"), 1);
            Company.Pack.Items.AddAt(3, new ItemKey("axe"), 1);
            Player.Carry.Select(0);
            yield return null;

            var rest = Player.Carry.HoldPoint.localRotation;
            var tree = (FellableTree)NetThings.Find(Company.Forest.Spots[0].Id);
            int before = Player.Swings;
            tree.Interact(Player);

            Assert.AreEqual(3, Company.Pack.Selected, "Die Axt bleibt im Rucksack");
            Assert.AreEqual(before + 1, Player.Swings);

            float turned = 0f;
            while (Time.time - Player.SwungAt < 0.3f)
            {
                yield return null;
                turned = Mathf.Max(turned, Quaternion.Angle(rest, Player.Carry.HoldPoint.localRotation));
            }
            Assert.Greater(turned, 20f, "Die Axt bewegt sich nicht");

            yield return new WaitForSeconds(0.3f);
            Assert.Less(Quaternion.Angle(rest, Player.Carry.HoldPoint.localRotation), 1f,
                        "Die Axt kommt nicht zurueck");
        }
    }
}
