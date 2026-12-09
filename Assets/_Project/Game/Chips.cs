using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// Wood chips. Built from code like everything else, one system per piece of work, and only
    /// fired when a tool really takes something off.
    /// </summary>
    public static class Chips
    {
        public static ParticleSystem Build(Transform parent, Vector3 at, string woodId)
        {
            var holder = new GameObject("Spaene");
            holder.transform.SetParent(parent, true);
            holder.transform.position = at;

            var system = holder.AddComponent<ParticleSystem>();
            system.Stop();

            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.022f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 1.1f;
            main.maxParticles = 400;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = Colour(woodId);

            var emission = system.emission;
            emission.enabled = false;

            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 28f;
            shape.radius = 0.01f;
            shape.rotation = new Vector3(0f, -70f, 0f);

            var rotation = system.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-6f, 6f);

            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = Flake();
            renderer.sharedMaterial = Materials.FromHex("chip_" + (woodId ?? "plain"), Hex(woodId));
            renderer.alignment = ParticleSystemRenderSpace.Local;

            return system;
        }

        static Mesh _flake;

        /// <summary>A chip is a flat sliver, not a ball. One mesh serves every system.</summary>
        static Mesh Flake()
        {
            if (_flake != null) return _flake;

            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _flake = cube.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(cube);
            return _flake;
        }

        static string Hex(string woodId)
        {
            var runtime = GameRuntime.Instance;
            var wood = runtime != null && woodId != null ? runtime.Content.Wood(woodId) : null;
            return wood != null ? wood.ColorHex : "#C8A06A";
        }

        static Color Colour(string woodId)
        {
            Color colour;
            return ColorUtility.TryParseHtmlString(Hex(woodId), out colour) ? colour : Color.white;
        }
    }
}
