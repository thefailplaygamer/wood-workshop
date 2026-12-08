using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// One thing in the hands. A log weighs enough to slow the player down and to stop them
    /// jumping, which is what makes carrying together worth it later.
    /// </summary>
    public sealed class PlayerCarry : MonoBehaviour
    {
        public Transform HoldPoint;
        public FirstPersonController Controller;

        public CarryableItem Held { get; private set; }
        public bool IsCarrying => Held != null;

        public bool TryPickUp(CarryableItem item)
        {
            if (item == null || IsCarrying) return false;

            Held = item;
            item.OnPickedUp(HoldPoint);
            Controller.SpeedFactor = item.Heavy ? Mathf.Min(0.4f * CartFactor(), 1f) : 0.95f;
            Controller.CanJump = !item.Heavy;
            return true;
        }

        public void Drop()
        {
            if (!IsCarrying) return;

            Vector3 target = HoldPoint.position + HoldPoint.forward * 0.4f;
            RaycastHit hit;
            if (Physics.Raycast(target + Vector3.up * 1.5f, Vector3.down, out hit, 6f))
                target = hit.point;

            Held.OnDropped(target);
            Held = null;
            Controller.SpeedFactor = 1f;
            Controller.CanJump = true;
        }

        /// <summary>A cart under the load takes most of the weight off the legs.</summary>
        static float CartFactor()
        {
            var runtime = GameRuntime.Instance;
            return runtime == null ? 1f : runtime.Company.Multiplier("carry_speed", runtime.Content);
        }

        /// <summary>Used when a station takes the carried item away.</summary>
        public void Consume()
        {
            if (!IsCarrying) return;
            var item = Held;
            Held = null;
            Controller.SpeedFactor = 1f;
            Controller.CanJump = true;
            Destroy(item.gameObject);
        }
    }
}
