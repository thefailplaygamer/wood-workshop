using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Net;

namespace WoodWorkshop.Game
{
    /// <summary>Anything the player can look at and use.</summary>
    public interface IInteractable
    {
        /// <summary>Short line for the crosshair. A few words, not a sentence.</summary>
        string Prompt(PlayerActor actor);
        bool CanInteract(PlayerActor actor);
        void Interact(PlayerActor actor);
    }

    /// <summary>Work that takes time and stops when the key is let go.</summary>
    public interface IHoldInteractable : IInteractable
    {
        void BeginHold(PlayerActor actor);
        void Hold(PlayerActor actor, float deltaTime);
        void EndHold(PlayerActor actor);
        float Progress { get; }
    }

    /// <summary>Everything a station needs to know about the player using it.</summary>
    public sealed class PlayerActor : MonoBehaviour
    {
        public FirstPersonController Controller;
        public PlayerCarry Carry;
        public Transform Head;

        /// <summary>
        /// This person's pack. Stations ask the actor and not the company, because the person
        /// at a station is not always the person at this computer.
        /// </summary>
        public PlayerPack Pack => Carry != null ? Carry.Pack : null;

        /// <summary>
        /// True for the person sitting at this computer. A station asks before it opens a window
        /// or reads the mouse, because a guest's hands are somebody else's hands.
        /// </summary>
        public bool IsLocal => ReferenceEquals(Bootstrap.Player, this);

        /// <summary>
        /// Builds the body again after somebody changed their look in the editor. The head
        /// stays off on the local player, because the camera sits in it.
        /// </summary>
        public void Rebuild(Core.Look look)
        {
            if (Controller == null) return;

            if (Controller.Body != null && Controller.Body.Root != null)
                Destroy(Controller.Body.Root.gameObject);

            var figure = Figure.Build(transform, "Koerper", look);
            figure.Head.gameObject.SetActive(false);
            Figure.OnlyShadow(figure);
            Controller.Body = figure;
        }
    }

    public sealed class Interactor : MonoBehaviour
    {
        public PlayerActor Actor;
        public float Range = 3.4f;

        public static string Prompt { get; private set; }
        public static bool Ready { get; private set; }
        public static IInteractable Target { get; private set; }
        public static float HoldProgress { get; private set; }

        IHoldInteractable _holding;

        /// <summary>
        /// The use key, or the left mouse button in front of a tree. An axe is swung with the
        /// hand that also looks, and the rest of the rhythm work is on the mouse as well.
        /// </summary>
        static bool Pressed() =>
            Input.GetKeyDown(Keys.Use) || (Target is FellableTree && Input.GetMouseButtonDown(0));

        void Update()
        {
            Scan();

            if (InputGate.Blocked)
            {
                StopHold();
                return;
            }

            // Anything in your hands takes the keys, otherwise putting it down would also
            // press whatever is behind it. The same goes for a run being pulled: its two
            // clicks are not presses on the crate behind it.
            if (Machines.Hauling || Belts.Hauling || BeltRun.Busy)
            {
                StopHold();
                return;
            }

            if (NetGame.IsGuest)
            {
                AsGuest();
                return;
            }

            var holdable = Target as IHoldInteractable;
            if (holdable != null && Ready && Input.GetKey(Keys.Use))
            {
                if (!ReferenceEquals(_holding, holdable))
                {
                    StopHold();
                    _holding = holdable;
                    holdable.BeginHold(Actor);
                }
                holdable.Hold(Actor, Time.deltaTime);
            }
            else
            {
                StopHold();

                // A station that has nothing to work on still answers a tap, that is how its
                // tray gets cleared.
                if (Pressed() && Target != null && (Ready || holdable != null))
                    Target.Interact(Actor);
            }

            HoldProgress = _holding != null ? _holding.Progress : 0f;

            if (Input.GetKeyDown(Keys.Let) && Actor.Carry.IsCarrying)
                Actor.Carry.Drop();
        }

        /// <summary>
        /// As a guest nothing happens here. Every key turns into a wish, the host does the work
        /// and the answer comes back with the next snapshot. That is the whole reason a guest
        /// cannot cheat itself rich.
        /// </summary>
        void AsGuest()
        {
            var holdable = Target as IHoldInteractable;
            string id = NetThings.IdOf(Target);

            if (holdable != null && Ready && Input.GetKey(Keys.Use))
            {
                if (!ReferenceEquals(_holding, holdable))
                {
                    if (_holding != null) NetGame.Ask(IntentKind.HoldEnd);
                    _holding = holdable;
                    NetGame.Ask(IntentKind.HoldBegin, id);
                }

                // The bar belongs to the host, so it is the host's number that is shown.
                HoldProgress = NetGame.ProgressOf(id);

                var station = holdable as HandStation;
                if (station != null)
                {
                    if (Input.GetMouseButtonDown(0)) NetGame.Ask(IntentKind.Stroke, id, -1);
                    if (Input.GetMouseButtonDown(1)) NetGame.Ask(IntentKind.Stroke, id, 1);
                }
            }
            else
            {
                if (_holding != null)
                {
                    NetGame.Ask(IntentKind.HoldEnd);
                    _holding = null;
                }
                HoldProgress = 0f;

                if (Pressed() && Target != null)
                {
                    // A window belongs on this screen. What is moved in it is asked for
                    // afterwards, slot by slot.
                    if (Target is ILocalWindow) Target.Interact(Actor);
                    else NetGame.Ask(IntentKind.Use, id);
                }
            }

            if (Input.GetKeyDown(Keys.Let)) NetGame.Ask(IntentKind.Drop);
        }

        void StopHold()
        {
            if (_holding != null)
            {
                if (NetGame.IsGuest) NetGame.Ask(IntentKind.HoldEnd);
                else _holding.EndHold(Actor);
                _holding = null;
            }
            HoldProgress = 0f;
        }

        void Scan()
        {
            Target = null;
            Prompt = null;
            Ready = false;

            RaycastHit hit;
            Vector3 from = transform.position + transform.forward * 0.15f;
            if (!Physics.Raycast(from, transform.forward, out hit, Range)) return;

            // The player's own body and whatever they carry are never a target.
            if (Actor != null && hit.transform.IsChildOf(Actor.transform)) return;

            var found = hit.collider.GetComponentInParent<IInteractable>();
            if (found == null) return;

            Target = found;
            Prompt = found.Prompt(Actor);
            Ready = found.CanInteract(Actor);
        }
    }
}
