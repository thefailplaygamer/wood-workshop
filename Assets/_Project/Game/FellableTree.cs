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
        const float SwingCooldown = 0.55f;
        const float BaseDamage = 12f;

        /// <summary>
        /// Every hit in the green makes the next one harder: the band narrows and the marker
        /// runs faster. A tree you have been working on demands more than a fresh one.
        /// </summary>
        public int Hits { get; private set; }

        public float SweetHalf => Mathf.Max(0.085f * Mathf.Pow(0.8f, Hits), 0.022f);
        public float MarkerSpeed => 1.15f + 0.16f * Hits;
        public float SweetPhase => Mathf.PingPong(Time.time * MarkerSpeed, 1f);
        public bool InSweetSpot => Mathf.Abs(SweetPhase - SweetCentre) <= SweetHalf;

        float _full;
        float _nextSwing;
        bool _falling;

        /// <summary>Set for one moment after a swing so the view can flash.</summary>
        public static float LastHitTime { get; private set; }
        public static bool LastHitWasSweet { get; private set; }

        public float Remaining => _full <= 0f ? 0f : Health / _full;

        void Awake() => _full = Health;

        public string Prompt(PlayerActor actor) => _falling ? null : "[E] fällen";

        public bool CanInteract(PlayerActor actor) => !_falling;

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
            if (sweet) Hits++;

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

            // The trunk breaks into logs where it came down, and they roll on from there.
            Vector3 along = transform.up * (TrunkHeight * 0.45f);
            for (int i = 0; i < LogCount; i++)
            {
                Vector3 at = pivot + along * (0.5f + i * 0.7f) + Vector3.up * 0.6f;
                var log = ItemFactory.Spawn(new ItemKey("log", WoodId), at, transform.parent);
                log.transform.rotation = Quaternion.LookRotation(transform.up) * Quaternion.Euler(90f, 0f, 0f);
                log.MakePhysical(transform.up * Random.Range(0.6f, 1.8f) + Vector3.up * 0.5f,
                                 Random.insideUnitSphere * 2.5f);
            }

            if (runtime != null) runtime.Note("[Wald] Baum gefällt, " + LogCount + " Stämme");
            Destroy(gameObject);
        }
    }
}
