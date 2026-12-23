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

    /// <summary>
    /// Work that takes time. One press begins it, and it goes on until the key is pressed again,
    /// somebody walks away or there is nothing left to work on.
    /// </summary>
    public interface IHoldInteractable : IInteractable
    {
        void BeginHold(PlayerActor actor);
        void Hold(PlayerActor actor, float deltaTime);
        void EndHold(PlayerActor actor);
        /// <summary>Whether there is still something to do here for this person.</summary>
        bool Lasts(PlayerActor actor);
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

        /// <summary>Counts the swings of the axe, so the view and the others know of each one.</summary>
        public byte Swings { get; private set; }

        /// <summary>When the last one was.</summary>
        public float SwungAt { get; private set; } = -10f;

        /// <summary>How long the blade sits in the wood before it comes out again.</summary>
        public float Stuck { get; private set; }

        public void Swing(float stuck = 0f)
        {
            Swings++;
            SwungAt = Time.time;
            Stuck = stuck;

            if (Controller != null && Controller.Body != null) Controller.Body.SwungAt = SwungAt;
            if (Carry != null && Carry.Body != null) Carry.Body.SwungAt = SwungAt;
        }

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

        /// <summary>Where the work began. Whoever walks further away than this has stopped.</summary>
        Vector3 _from;
        const float Leash = 1.2f;

        static int _rounds;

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

            if (_holding != null) Work();
            else if (Pressed() && Target != null) Press();

            HoldProgress = _holding == null ? 0f
                : NetGame.IsGuest && !(_holding is HandStation)
                    ? NetGame.ProgressOf(NetThings.IdOf(_holding))
                    : _holding.Progress;

            if (!Input.GetKeyDown(Keys.Let)) return;

            if (NetGame.IsGuest) NetGame.Ask(IntentKind.Drop);
            else if (Actor.Carry.IsCarrying) Actor.Carry.Drop();
        }

        /// <summary>One more moment at the bench, or the end of it.</summary>
        void Work()
        {
            var away = Actor.transform.position - _from;
            away.y = 0f;

            if (away.sqrMagnitude > Leash * Leash) { StopHold(); return; }

            if (Input.GetKeyDown(Keys.Use))
            {
                // Whoever turns the crank with something in their hands lays it on, and the
                // crank keeps turning.
                if (!(_holding is BeltThing) || !Actor.Carry.IsCarrying) { StopHold(); return; }
                _holding.Interact(Actor);
            }

            _holding.Hold(Actor, Time.deltaTime);
            if (!_holding.Lasts(Actor)) StopHold();
        }

        void Press()
        {
            var work = Target as IHoldInteractable;

            if (work != null && Ready && Input.GetKeyDown(Keys.Use))
            {
                Begin(work);
                return;
            }

            if (!NetGame.IsGuest)
            {
                // A station that has nothing to work on still answers a tap, that is how its
                // tray gets cleared.
                if (Ready || work != null) Target.Interact(Actor);
                return;
            }

            // As a guest a press turns into a wish, the host does the work and the answer comes
            // back with the next picture. What has to feel like a tool in the hand happens on
            // this screen as well and in the same moment: a swing, a stroke, a cut. A window
            // belongs on this screen anyway.
            var bench = Target as Lathe;

            if (Target is ILocalWindow || Target is FellableTree) Target.Interact(Actor);
            else NetGame.Ask(IntentKind.Use, NetThings.IdOf(Target));

            if (bench != null) bench.Ahead(Actor);
        }

        /// <summary>Starts working at something. The key can be let go from here on.</summary>
        public void Begin(IHoldInteractable work)
        {
            StopHold();

            _holding = work;
            _from = Actor.transform.position;

            if (NetGame.IsGuest)
            {
                _rounds = _rounds % 250 + 1;
                NetGame.Ask(IntentKind.HoldBegin, NetThings.IdOf(work), _rounds);

                var station = work as HandStation;
                if (station != null) station.Round = _rounds;
            }

            work.BeginHold(Actor);
            work.Hold(Actor, Time.deltaTime);
            if (!work.Lasts(Actor)) StopHold();
        }

        /// <summary>What the one at this computer is holding on to, for the picture the others get.</summary>
        public static IHoldInteractable Holding { get; private set; }

        void LateUpdate() => Holding = _holding;

        /// <summary>Puts the work down, the way a second press of the key does.</summary>
        public void Quit() => StopHold();

        void StopHold()
        {
            if (_holding != null)
            {
                if (NetGame.IsGuest) NetGame.Ask(IntentKind.HoldEnd);
                if ((_holding as MonoBehaviour) != null) _holding.EndHold(Actor);
                _holding = null;
            }
            HoldProgress = 0f;
        }

        void Scan()
        {
            Target = null;
            Prompt = null;
            Ready = false;

            // Whoever is working looks at the work, wherever the head turns.
            if (_holding != null && (_holding as MonoBehaviour) == null) StopHold();
            if (_holding != null)
            {
                Target = _holding;
                Prompt = _holding.Prompt(Actor);
                Ready = true;
                return;
            }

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
