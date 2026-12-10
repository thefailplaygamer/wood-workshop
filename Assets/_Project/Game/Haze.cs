using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// Dust in the air of the hall, and the jolt that goes through the floor when a tree
    /// comes down. Neither does anything to the game, and both are most of what tells a room
    /// from a box.
    /// </summary>
    public sealed class Haze : MonoBehaviour
    {
        public static Haze Instance { get; private set; }

        ParticleSystem _motes;
        ParticleSystem.EmissionModule _rate;

        float _shake;
        float _fade;
        Transform _head;

        /// <summary>Where the view sits when nothing is shaking it.</summary>
        Vector3 _rest;
        bool _shaking;

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>
        /// Builds the dust. One system for the whole hall, in world space, so it keeps hanging
        /// where it is while the player walks through it.
        /// </summary>
        public static Haze Hang(Transform parent, Vector3 at, Vector3 size)
        {
            var holder = new GameObject("Staub");
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = at;

            var haze = holder.AddComponent<Haze>();
            var system = holder.AddComponent<ParticleSystem>();
            system.Stop();

            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 14f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.01f, 0.06f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.006f, 0.018f);
            main.maxParticles = 220;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(1f, 0.96f, 0.86f, 0.5f);
            main.gravityModifier = -0.004f;

            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = size;

            var emission = system.emission;
            emission.rateOverTime = 14f;

            var noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.06f;
            noise.frequency = 0.18f;

            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.material = Materials.Mote;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            haze._motes = system;
            haze._rate = emission;

            system.Play();
            return haze;
        }

        /// <summary>
        /// More dust while the saws run. A workshop that has been working all morning stands
        /// in its own air, and one that has been quiet does not.
        /// </summary>
        public void Busy(int running)
        {
            if (_motes == null) return;

            _rate.rateOverTime = 10f + Mathf.Clamp(running, 0, 8) * 7f;
        }

        /// <summary>A knock through the floor. Strength is in metres of camera travel.</summary>
        public static void Jolt(float strength, float seconds = 0.45f)
        {
            if (Instance == null) return;

            Instance._shake = Mathf.Max(Instance._shake, strength);
            Instance._fade = seconds;
        }

        void LateUpdate()
        {
            if (_shake <= 0.0001f)
            {
                // Back to where the view belongs. Adding the knock to the position every frame
                // and never taking it off again walked the camera out of the head.
                if (_shaking && _head != null) _head.localPosition = _rest;

                _shaking = false;
                return;
            }

            if (_head == null)
            {
                var eye = Camera.main;
                if (eye == null) { _shake = 0f; return; }

                _head = eye.transform;
            }

            if (!_shaking)
            {
                _rest = _head.localPosition;
                _shaking = true;
            }

            _shake = Mathf.MoveTowards(_shake, 0f, Time.deltaTime * (_shake / Mathf.Max(_fade, 0.05f) + 0.02f));

            // Two speeds, so it reads as a knock and not as a wobble.
            float now = Time.time;
            float x = (Mathf.Sin(now * 47f) + Mathf.Sin(now * 31f) * 0.6f) * _shake;
            float y = (Mathf.Sin(now * 39f) + Mathf.Sin(now * 23f) * 0.5f) * _shake;

            _head.localPosition = _rest + new Vector3(x, y, 0f);
        }
    }
}
