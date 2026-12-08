using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>Anything the player can look at and use.</summary>
    public interface IInteractable
    {
        /// <summary>Short line for the crosshair. Keep it to a few words.</summary>
        string Prompt(PlayerActor actor);
        bool CanInteract(PlayerActor actor);
        void Interact(PlayerActor actor);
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
        public float Range = 3.2f;

        public static string Prompt { get; private set; }
        public static bool Ready { get; private set; }

        IInteractable _target;

        void Update()
        {
            Scan();

            if (InputGate.Blocked) return;

            if (Input.GetKeyDown(KeyCode.E) && _target != null && _target.CanInteract(Actor))
                _target.Interact(Actor);

            if (Input.GetKeyDown(KeyCode.G) && Actor.Carry.IsCarrying)
                Actor.Carry.Drop();
        }

        void Scan()
        {
            _target = null;
            Prompt = null;
            Ready = false;

            RaycastHit hit;
            Vector3 from = transform.position + transform.forward * 0.15f;
            if (!Physics.Raycast(from, transform.forward, out hit, Range)) return;

            // The player's own body and whatever they carry are never a target.
            if (Actor != null && hit.transform.IsChildOf(Actor.transform)) return;

            var found = hit.collider.GetComponentInParent<IInteractable>();
            if (found == null) return;

            _target = found;
            Prompt = found.Prompt(Actor);
            Ready = found.CanInteract(Actor);
        }
    }
}
