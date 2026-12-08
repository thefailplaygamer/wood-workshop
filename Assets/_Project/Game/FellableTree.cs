using System.Collections;
using UnityEngine;
using WoodWorkshop.Core;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// A tree that can be chopped down. Every press is one swing. A marker runs back and forth,
    /// and a swing that lands in the middle counts double, so paying attention is worth more
    /// than hammering the key.
    ///
    /// Named FellableTree because UnityEngine already has a Tree.
    /// </summary>
    public sealed class FellableTree : MonoBehaviour, IInteractable
    {
        public string WoodId = "spruce";
        public float Health = 140f;
        public int LogCount = 2;
        public float TrunkHeight = 6f;

        public const float SweetCentre = 0.5f;
        public const float SweetHalf = 0.085f;
        const float SwingCooldown = 0.55f;
        const float BaseDamage = 12f;

        /// <summary>Where the marker stands, zero to one. Shared by every tree, it is one rhythm.</summary>
        public static float SweetPhase => Mathf.PingPong(Time.time * 1.15f, 1f);
        public static bool InSweetSpot => Mathf.Abs(SweetPhase - SweetCentre) <= SweetHalf;

        float _full;
        float _nextSwing;
        bool _falling;

        /// <summary>Set for one moment after a swing so the view can flash.</summary>
        public static float LastHitTime { get; private set; }
        public static bool LastHitWasSweet { get; private set; }

        public float Remaining => _full <= 0f ? 0f : Health / _full;

        void Awake() => _full = Health;

        public string Prompt(PlayerActor actor)
        {
            if (_falling) return null;
            if (actor.Carry.IsCarrying) return "Baum, Hände sind voll";
            return "[E] fällen";
        }

        public bool CanInteract(PlayerActor actor) => !_falling && !actor.Carry.IsCarrying;

        public void Interact(PlayerActor actor)
        {
            if (_falling || Time.time < _nextSwing) return;
            _nextSwing = Time.time + SwingCooldown;

            var runtime = GameRuntime.Instance;
            float hardness = 1f;
            float tool = 1f;
            if (runtime != null)
            {
                var wood = runtime.Content.Wood(WoodId);
                if (wood != null) hardness = wood.Hardness;
                tool = runtime.Company.Multiplier("fell_speed", runtime.Content);
            }

            bool sweet = InSweetSpot;
            LastHitTime = Time.time;
            LastHitWasSweet = sweet;

            Health -= BaseDamage * tool / hardness * (sweet ? 2f : 1f);
            if (Health <= 0f) StartCoroutine(Fall());
        }

        IEnumerator Fall()
        {
            _falling = true;

            Vector3 pivot = transform.position;
            Vector3 axis = Vector3.Cross(Vector3.up, Random.insideUnitSphere.normalized + Vector3.right * 0.1f).normalized;
            if (axis.sqrMagnitude < 0.01f) axis = Vector3.right;

            float fallen = 0f;
            while (fallen < 86f)
            {
                float step = Mathf.Lerp(12f, 150f, fallen / 86f) * Time.deltaTime;
                transform.RotateAround(pivot, axis, step);
                fallen += step;
                yield return null;
            }

            var runtime = GameRuntime.Instance;
            if (runtime != null) runtime.Company.TreesFelled++;

            yield return new WaitForSeconds(0.4f);

            Vector3 along = transform.up * (TrunkHeight * 0.45f);
            for (int i = 0; i < LogCount; i++)
            {
                Vector3 at = pivot + along * (0.5f + i * 0.7f) + Vector3.up * 0.3f;
                ItemFactory.SpawnOnGround(new ItemKey("log", WoodId), at, transform.parent);
            }

            if (runtime != null) runtime.Note("[Wald] Baum gefällt, " + LogCount + " Stämme");
            Destroy(gameObject);
        }
    }
}
