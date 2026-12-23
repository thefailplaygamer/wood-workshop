using UnityEngine;
using WoodWorkshop.Core;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// One piece lying in the world. Picking it up moves it into the pack and removes the
    /// object, so what you see on the floor is always something nobody is carrying.
    /// </summary>
    public sealed class CarryableItem : MonoBehaviour, IInteractable, INetThing
    {
        /// <summary>What this is the body of. Null for the piece in somebody's hand.</summary>
        public Core.World.Loose Lies;

        public string NetId => Lies != null ? Grounds.Mark + Lies.Id : null;

        public ItemKey Key;
        public string DisplayName = "";
        public bool Heavy;
        public float Mass = 2f;

        /// <summary>How it sits in the hand. A plank lies across, a tool points forward.</summary>
        public Quaternion HoldRotation = Quaternion.Euler(0f, 0f, 90f);

        /// <summary>The box around it, and whether one hand is enough for it.</summary>
        public Vector3 Size = Vector3.one * 0.25f;
        public bool OneHand;

        /// <summary>Half the diagonal of the piece, used to keep it out of walls.</summary>
        public float Girth = 0.3f;

        Collider[] _colliders;
        Rigidbody _body;

        void Awake() => _colliders = GetComponentsInChildren<Collider>();

        public string Prompt(PlayerActor actor) => Lies != null && Lies.Count > 1
            ? Lang.T("prompt.item.many", DisplayName, Lies.Count)
            : Lang.T("prompt.item", DisplayName);

        public bool CanInteract(PlayerActor actor) => true;

        public void Interact(PlayerActor actor) => actor.Carry.TryPickUp(this);

        /// <summary>
        /// Lets the piece fall and roll like the loose thing it is. A felled trunk tumbles down
        /// the slope instead of standing there as if it had been placed.
        /// </summary>
        public void MakePhysical(Vector3 push, Vector3 spin)
        {
            if (_body == null) _body = gameObject.AddComponent<Rigidbody>();

            _body.isKinematic = false;
            _body.mass = Mass;
            _body.linearDamping = 0.2f;
            _body.angularDamping = 1.2f;
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            _body.linearVelocity = push;
            _body.angularVelocity = spin;
        }

        /// <summary>Freezes the piece where it is, for the one in the player's hand.</summary>
        public void MakeStill()
        {
            if (_body != null) Destroy(_body);
            SetColliders(false);
        }

        public void OnHeld(Transform holdPoint)
        {
            MakeStill();
            transform.SetParent(holdPoint, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = HoldRotation;
        }

        /// <summary>
        /// In the arms of somebody you are looking at. The longest side lies across, and the
        /// figure says how far away from its chest that has to be.
        /// </summary>
        public void OnHeld(Transform holdPoint, Figure figure)
        {
            OnHeld(holdPoint);
            if (figure == null) return;

            if (OneHand)
            {
                transform.localPosition = figure.Grip(Size, true);
                return;
            }

            transform.localRotation = ItemFactory.Across(Size);
            transform.localPosition = figure.Grip(ItemFactory.Turned(Size), false);
        }

        void SetColliders(bool enabled)
        {
            if (_colliders == null) return;
            foreach (var c in _colliders) if (c != null) c.enabled = enabled;
        }
    }
}
