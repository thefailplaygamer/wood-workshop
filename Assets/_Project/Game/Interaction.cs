using UnityEngine;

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

        void Update()
        {
            Scan();

            if (InputGate.Blocked)
            {
                StopHold();
                return;
            }

            var holdable = Target as IHoldInteractable;
            if (holdable != null && Ready && Input.GetKey(KeyCode.E))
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
                if (Input.GetKeyDown(KeyCode.E) && Target != null && (Ready || holdable != null))
                    Target.Interact(Actor);
            }

            HoldProgress = _holding != null ? _holding.Progress : 0f;

            if (Input.GetKeyDown(KeyCode.G) && Actor.Carry.IsCarrying)
                Actor.Carry.Drop();
        }

        void StopHold()
        {
            if (_holding != null)
            {
                _holding.EndHold(Actor);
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
