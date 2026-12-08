using UnityEngine;
using WoodWorkshop.Core;

namespace WoodWorkshop.Game
{
    public sealed class CarryableItem : MonoBehaviour, IInteractable
    {
        public ItemKey Key;
        public string DisplayName = "Gegenstand";
        public bool Heavy;

        Collider[] _colliders;

        void Awake() => _colliders = GetComponentsInChildren<Collider>();

        public string Prompt(PlayerActor actor) => "[E] " + DisplayName;

        public bool CanInteract(PlayerActor actor) => !actor.Carry.IsCarrying;

        public void Interact(PlayerActor actor) => actor.Carry.TryPickUp(this);

        public void OnPickedUp(Transform holdPoint)
        {
            SetColliders(false);
            transform.SetParent(holdPoint, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }

        public void OnDropped(Vector3 position)
        {
            transform.SetParent(null);
            transform.position = position + Vector3.up * 0.2f;
            transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 90f);
            SetColliders(true);
        }

        void SetColliders(bool enabled)
        {
            if (_colliders == null) return;
            foreach (var c in _colliders) if (c != null) c.enabled = enabled;
        }
    }
}
