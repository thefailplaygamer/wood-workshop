using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Production;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// Photographs of what the catalogue sells. The thing itself is put up far outside the
    /// world, a camera takes one picture of it, and it is taken down again within the same
    /// call. So the picture of a machine is that machine, and one that looks different
    /// tomorrow has a different picture without anybody drawing it.
    /// </summary>
    public static class Portraits
    {
        /// <summary>Further out than any camera in the game can see.</summary>
        static readonly Vector3 Studio = new Vector3(1400f, 0f, 1400f);

        const int Size = 232;

        static readonly Dictionary<string, RenderTexture> Taken = new Dictionary<string, RenderTexture>();
        static int _frame = -1;

        /// <summary>
        /// The picture of one thing, or null while it is not ready. One new picture a frame,
        /// so opening a page never stands still, and none at all without graphics.
        /// </summary>
        public static RenderTexture Of(string what)
        {
            RenderTexture found;
            if (Taken.TryGetValue(what, out found) && found != null && found.IsCreated()) return found;

            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return null;
            if (_frame == Time.frameCount) return null;
            _frame = Time.frameCount;

            found = Take(what);
            if (found != null) Taken[what] = found;
            return found;
        }

        static RenderTexture Take(string what)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Content == null) return null;

            var set = new GameObject("Studio").transform;
            set.position = Studio;

            var model = new GameObject("Modell").transform;
            model.SetParent(set, false);

            var was = Random.state;
            Random.InitState(7);

            int cut = what.IndexOf(':');
            Raise(what.Substring(0, cut), what.Substring(cut + 1), model, runtime);
            Random.state = was;

            var picture = Shoot(set, model);

            Object.DestroyImmediate(set.gameObject);
            return picture;
        }

        static RenderTexture Shoot(Transform set, Transform model)
        {
            var parts = model.GetComponentsInChildren<Renderer>();
            if (parts.Length == 0) return null;

            var box = parts[0].bounds;
            for (int i = 1; i < parts.Length; i++) box.Encapsulate(parts[i].bounds);

            var picture = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32)
            {
                name = "WW_portrait",
                antiAliasing = 4
            };
            picture.Create();

            var sun = new GameObject("Studiolicht").AddComponent<Light>();
            sun.transform.SetParent(set, false);
            sun.transform.rotation = Quaternion.Euler(38f, 205f, 0f);
            sun.type = LightType.Directional;
            sun.intensity = 1.1f;
            sun.color = new Color(1f, 0.96f, 0.9f);
            sun.shadows = LightShadows.None;

            var eye = new GameObject("Studioauge").AddComponent<Camera>();
            eye.transform.SetParent(set, false);
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = new Color(0.17f, 0.153f, 0.133f, 1f);
            eye.fieldOfView = 24f;

            // Far enough back that the whole thing fits, whatever its shape, and a little from
            // above, the way somebody looks at a machine they are about to buy.
            var from = new Vector3(0.62f, 0.5f, 1f).normalized;
            float far = Back(box, from);

            eye.transform.position = box.center + from * far;
            eye.transform.rotation = Quaternion.LookRotation(-from);
            eye.nearClipPlane = Mathf.Max(0.02f, far - box.extents.magnitude * 2f);
            eye.farClipPlane = far + box.extents.magnitude * 2f;
            eye.targetTexture = picture;

            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            eye.Render();
            RenderSettings.fog = fog;

            eye.targetTexture = null;
            return picture;
        }

        /// <summary>
        /// How far back the camera has to stand for all eight corners to be in the picture. A
        /// ball around the thing would do as well, but an axe is no ball and came out tiny.
        /// </summary>
        static float Back(Bounds box, Vector3 from)
        {
            var turn = Quaternion.Inverse(Quaternion.LookRotation(-from));
            float open = Mathf.Tan(12f * Mathf.Deg2Rad) * 0.93f;
            float far = 0.1f;

            for (int i = 0; i < 8; i++)
            {
                var corner = turn * new Vector3(box.extents.x * ((i & 1) == 0 ? -1f : 1f),
                                                box.extents.y * ((i & 2) == 0 ? -1f : 1f),
                                                box.extents.z * ((i & 4) == 0 ? -1f : 1f));
                float need = Mathf.Max(Mathf.Abs(corner.x), Mathf.Abs(corner.y)) / open - corner.z;
                if (need > far) far = need;
            }

            return far;
        }

        static void Raise(string kind, string id, Transform at, GameRuntime runtime)
        {
            var content = runtime.Content;

            switch (kind)
            {
                case "machine":
                    at.gameObject.AddComponent<MachineThing>().Dress(content.Machine(id));
                    return;

                case "belt":
                    at.gameObject.AddComponent<BeltThing>().Dress(content.Belt(id));
                    return;

                case "lamp":
                    WorldBuilder.Lantern(at, new Lamp { KindId = id }, content.Lamp(id));
                    return;

                case "canopy":
                    var roof = content.Canopy(id);
                    if (roof != null) WorldBuilder.Awning(at, new Canopy { KindId = id }, roof.SizeX, roof.SizeZ);
                    return;

                case "item":
                    ItemFactory.Look(new ItemKey(id), at, 1f).localRotation = Quaternion.Euler(-24f, 62f, 0f);
                    return;

                case "logs":
                    Pile(at, id);
                    return;

                case "tree":
                    WorldBuilder.Tree(at, Vector3.zero, 6.5f, id);
                    return;

                case "crew":
                    Person(at, id == "apprentice" ? Materials.Apron : Materials.Denim, 0f, false, false);
                    return;

                default:
                    Upgrade(at, id, content);
                    return;
            }
        }

        static Transform Box(Transform at, float x, float y, float z, float wide, float tall, float deep, Material skin) =>
            WorldBuilder.Box(at, "Teil", new Vector3(x, y, z), new Vector3(wide, tall, deep), skin).transform;

        static Transform Tube(Transform at, float x, float y, float z, float round, float tall, Material skin, bool lying = false)
        {
            var tube = WorldBuilder.Cylinder(at, "Teil", new Vector3(x, y, z), new Vector3(round, tall / 2f, round), skin).transform;
            if (lying) tube.localRotation = Quaternion.Euler(90f, 0f, 0f);
            return tube;
        }

        static void Pile(Transform at, string wood)
        {
            int[] rows = { 3, 2, 1 };
            for (int row = 0; row < rows.Length; row++)
                for (int i = 0; i < rows[row]; i++)
                {
                    var log = ItemFactory.Look(new ItemKey("log", wood), at, 1.2f);
                    log.localPosition = new Vector3((i - (rows[row] - 1) * 0.5f) * 0.35f, row * 0.3f, 0f);
                }
        }

        static Figure Person(Transform at, Material cloth, float walked, bool carrying, bool working)
        {
            var figure = Figure.Build(at, "Person", cloth, Materials.Skin);
            if (carrying) ItemFactory.Look(new ItemKey("log", "spruce"), figure.Hold, 1.1f).localPosition =
                figure.Grip(new Vector3(1.1f, 0.34f, 0.34f), false);

            figure.Pose(walked, carrying, working, 0.4f);
            if (carrying) figure.Hold.GetChild(0).localRotation = Quaternion.Euler(0f, 90f, 0f);
            return figure;
        }

        /// <summary>A shed with a pitched roof, in the size the room is among the others.</summary>
        static void House(Transform at, float wide, float deep, float tall, Material wall)
        {
            Box(at, 0f, tall / 2f, 0f, wide, tall, deep, wall);

            foreach (float side in new[] { -1f, 1f })
            {
                var slope = Box(at, side * wide * 0.27f, tall + wide * 0.13f, 0f, wide * 0.62f, 0.12f, deep + 0.4f, Materials.Sheet);
                slope.localRotation = Quaternion.Euler(0f, 0f, side * -27f);
            }

            Box(at, 0f, tall * 0.36f, deep / 2f, wide * 0.34f, tall * 0.72f, 0.08f, Materials.DarkWood);
        }

        static void Ground(Transform at, bool paved)
        {
            Box(at, 0f, -0.1f, 0f, 4f, 0.2f, 4f, Materials.Flat("studio_grass", new Color(0.3f, 0.42f, 0.2f)));

            for (int x = -1; x <= 1; x++)
                for (int z = -1; z <= 1; z++)
                    if (paved || (x + z) % 2 == 0)
                        Box(at, x * 1.1f, 0.04f, z * 1.1f, 1.04f, 0.1f, 1.04f, Materials.Concrete);

            if (paved) return;
            foreach (float side in new[] { -1f, 1f })
                Box(at, side * 1.8f, 0.4f, 1.8f, 0.12f, 0.9f, 0.12f, Materials.DarkWood);
            Box(at, 0f, 0.6f, 1.8f, 3.6f, 0.1f, 0.06f, Materials.Wood);
        }

        static void Cabinet(Transform at, float size, Material skin)
        {
            Box(at, 0f, size, 0f, size * 1.2f, size * 2f, size * 0.7f, skin);
            Box(at, 0f, size, size * 0.36f, size * 1.04f, size * 1.8f, 0.03f, Materials.Metal);
            Box(at, -size * 0.38f, size, size * 0.39f, 0.05f, 0.24f, 0.05f, Materials.DarkWood);

            // The bolt everybody knows, out of two strokes.
            var warn = Materials.Flat("studio_bolt", new Color(0.95f, 0.76f, 0.16f));
            Box(at, size * 0.07f, size * 1.42f, size * 0.39f, size * 0.12f, size * 0.42f, 0.03f, warn)
                .localRotation = Quaternion.Euler(0f, 0f, -24f);
            Box(at, size * 0.03f, size * 1.12f, size * 0.39f, size * 0.12f, size * 0.42f, 0.03f, warn)
                .localRotation = Quaternion.Euler(0f, 0f, -24f);
        }

        /// <summary>
        /// A small model for a purchase that is no thing of its own: a room, a right, a
        /// skill. A handful of boxes each, enough to tell one card from the next.
        /// </summary>
        static void Upgrade(Transform at, string id, Core.Content.ContentDatabase content)
        {
            var paint = Materials.Flat("studio_paint", new Color(0.24f, 0.4f, 0.34f), 0.3f);
            var orange = Materials.Flat("studio_orange", new Color(0.86f, 0.52f, 0.14f), 0.3f);

            switch (id)
            {
                case "forest_ridge": case "forest_slope": case "forest_far":
                {
                    int number = 0;
                    foreach (var pair in content.Sectors)
                    {
                        if (pair.Value.Right != id) continue;
                        foreach (var wood in pair.Value.Woods)
                            WorldBuilder.Tree(at, new Vector3(number++ * 3.6f, 0f, 0f), 6f, wood);
                    }
                    return;
                }

                case "second_lathe": case "third_lathe":
                    WorldBuilder.Bank(at, "", "Bank", new Vector3(0f, 0.4f, 0f));
                    at.localRotation = Quaternion.Euler(0f, 60f, 0f);
                    return;

                case "quick_chuck":
                    Tube(at, 0f, 0f, 0f, 0.5f, 0.3f, Materials.Metal, true);
                    Tube(at, 0f, 0f, 0.18f, 0.16f, 0.1f, Materials.DarkWood, true);
                    for (int i = 0; i < 3; i++)
                    {
                        float turn = i * Mathf.PI * 2f / 3f + 0.5f;
                        Box(at, Mathf.Cos(turn) * 0.15f, Mathf.Sin(turn) * 0.15f, 0.2f, 0.11f, 0.11f, 0.14f, orange)
                            .localRotation = Quaternion.Euler(0f, 0f, turn * Mathf.Rad2Deg);
                    }
                    return;

                case "grind_wheel":
                    Box(at, 0f, 0.4f, 0f, 0.3f, 0.8f, 0.3f, Materials.CastIron);
                    foreach (float side in new[] { -1f, 1f })
                        Tube(at, side * 0.32f, 0.96f, 0f, 0.42f, 0.1f, Materials.Concrete)
                            .localRotation = Quaternion.Euler(0f, 0f, 90f);
                    Tube(at, 0f, 0.96f, 0f, 0.24f, 0.44f, paint).localRotation = Quaternion.Euler(0f, 0f, 90f);
                    return;

                case "shelves":
                    foreach (float side in new[] { -1f, 1f })
                        foreach (float end in new[] { -1f, 1f })
                            Box(at, side * 0.9f, 0.9f, end * 0.24f, 0.07f, 1.8f, 0.07f, Materials.Metal);
                    for (int i = 0; i < 3; i++)
                    {
                        Box(at, 0f, 0.25f + i * 0.65f, 0f, 1.86f, 0.05f, 0.56f, Materials.Planks);
                        for (int n = 0; n < 3; n++)
                            if ((i + n) % 3 != 2)
                                Box(at, -0.56f + n * 0.56f, 0.45f + i * 0.65f, 0f, 0.42f, 0.34f, 0.4f, Materials.Cardboard);
                    }
                    return;

                case "extraction":
                    Tube(at, 0f, 1.3f, 0f, 0.6f, 0.9f, Materials.Apron);
                    Tube(at, 0f, 0.5f, 0f, 0.66f, 0.7f, paint);
                    Tube(at, 0.5f, 0.55f, 0f, 0.2f, 0.6f, Materials.Metal).localRotation = Quaternion.Euler(0f, 0f, 90f);
                    return;

                case "shipping_ramp":
                    Box(at, 0f, 0.4f, 0f, 2.4f, 0.8f, 1.6f, Materials.Concrete);
                    Box(at, 0f, 0.74f, 0.84f, 2.4f, 0.16f, 0.1f, Materials.Rubber);
                    for (int i = 0; i < 2; i++)
                        Box(at, -0.5f + i * 0.9f, 1.1f, -0.1f, 0.7f, 0.6f, 0.7f, Materials.Cardboard);
                    return;

                case "handcart":
                    Box(at, 0f, 0.42f, 0f, 0.8f, 0.08f, 1.3f, Materials.Planks);
                    foreach (float side in new[] { -1f, 1f })
                    {
                        Box(at, side * 0.4f, 0.56f, 0f, 0.05f, 0.24f, 1.3f, Materials.Wood);
                        Tube(at, side * 0.5f, 0.3f, 0.1f, 0.6f, 0.08f, Materials.Rubber).localRotation = Quaternion.Euler(0f, 0f, 90f);
                        Box(at, side * 0.3f, 0.6f, -0.95f, 0.05f, 0.05f, 0.8f, Materials.DarkWood).localRotation = Quaternion.Euler(20f, 0f, 0f);
                    }
                    ItemFactory.Look(new ItemKey("log", "spruce"), at, 1.1f).localPosition = new Vector3(0f, 0.64f, 0f);
                    return;

                case "power_box": Cabinet(at, 0.45f, paint); return;
                case "power_strong": Cabinet(at, 0.7f, orange); return;

                case "power_trafo":
                    Box(at, 0f, 0.7f, 0f, 1.5f, 1.2f, 0.9f, paint);
                    for (int i = 0; i < 6; i++) Box(at, -0.6f + i * 0.24f, 0.7f, 0.5f, 0.06f, 1f, 0.2f, Materials.Metal);
                    for (int i = 0; i < 3; i++) Tube(at, -0.45f + i * 0.45f, 1.5f, 0f, 0.14f, 0.4f, Materials.Concrete);
                    return;

                case "power_diesel":
                    Box(at, 0f, 0.6f, 0f, 2f, 0.9f, 0.9f, orange);
                    Box(at, 0.5f, 0.65f, 0.46f, 0.7f, 0.6f, 0.04f, Materials.Metal);
                    Tube(at, -0.7f, 1.3f, 0f, 0.14f, 0.6f, Materials.Metal);
                    Box(at, 0f, 0.08f, 0f, 2.1f, 0.14f, 1f, Materials.CastIron);
                    return;

                case "power_sun":
                {
                    var cell = Materials.Flat("studio_sun", new Color(0.1f, 0.17f, 0.36f), 0.7f);
                    var tilt = new GameObject("Neigung").transform;
                    tilt.SetParent(at, false);
                    for (int x = 0; x < 3; x++)
                        for (int y = 0; y < 2; y++)
                        {
                            Box(tilt, (x - 1) * 0.9f, 0f, (y - 0.5f) * 1.3f, 0.86f, 0.05f, 1.26f, Materials.Metal);
                            Box(tilt, (x - 1) * 0.9f, 0.03f, (y - 0.5f) * 1.3f, 0.78f, 0.04f, 1.16f, cell);
                        }
                    tilt.localRotation = Quaternion.Euler(34f, 0f, 0f);
                    return;
                }

                case "power_battery":
                    for (int i = 0; i < 3; i++)
                    {
                        Box(at, (i - 1) * 0.7f, 0.8f, 0f, 0.62f, 1.6f, 0.6f, Materials.CastIron);
                        for (int n = 0; n < 4; n++)
                            Box(at, (i - 1) * 0.7f, 0.3f + n * 0.34f, 0.31f, 0.46f, 0.1f, 0.03f,
                                Materials.Flat("studio_charge", new Color(0.4f, 0.8f, 0.4f)));
                    }
                    return;

                case "power_chp":
                    Box(at, 0f, 0.8f, 0f, 2.2f, 1.6f, 1.4f, paint);
                    Tube(at, 0.7f, 2.2f, -0.3f, 0.36f, 1.6f, Materials.Metal);
                    Tube(at, -0.6f, 1.9f, 0f, 0.8f, 0.7f, Materials.Metal);
                    Box(at, 0f, 0.6f, 0.71f, 0.6f, 0.6f, 0.04f, Materials.Glow);
                    return;

                case "annex": House(at, 3f, 3f, 2f, Materials.Planks); return;
                case "barn": House(at, 4.4f, 5f, 2.8f, Materials.DarkWood); return;
                case "big_hall": House(at, 6f, 6f, 3f, Materials.Concrete); return;

                case "hall_two":
                case "hall_three":
                    House(at, 6f, 8f, 3.4f, id == "hall_two" ? Materials.Sheet : Materials.Concrete);
                    House(Shifted(at, 5f), 4f, 6f, 2.4f, Materials.Planks);
                    return;

                case "sawmill":
                    House(at, 5f, 7f, 3.2f, Materials.DarkWood);
                    Pile(Shifted(at, 4.6f, 2.6f), "oak");
                    return;

                case "yard_paved": Ground(at, true); return;
                case "ground_north": case "ground_east": Ground(at, false); return;

                case "steel_deck":
                    foreach (float side in new[] { -1f, 1f })
                        foreach (float end in new[] { -1f, 1f })
                            Box(at, side * 1.6f, 0.9f, end * 1.1f, 0.14f, 1.8f, 0.14f, Materials.Metal);
                    Box(at, 0f, 1.86f, 0f, 3.6f, 0.14f, 2.6f, Materials.Planks);
                    Box(at, 0f, 2.5f, -1.25f, 3.6f, 0.06f, 0.06f, orange);
                    for (int i = 0; i < 5; i++) Box(at, -1.7f + i * 0.85f, 2.2f, -1.25f, 0.05f, 0.6f, 0.05f, orange);
                    return;

                case "hall_lights":
                    Tube(at, 0f, 1.2f, 0f, 0.03f, 1f, Materials.Rubber);
                    Meshes.Shape(at, "Schirm", Meshes.Trunk(0.28f, 18), Vector3.zero, new Vector3(1f, 0.7f, 1f), Materials.Enamel);
                    Meshes.Shape(at, "Birne", Meshes.Trunk(0.6f, 18), new Vector3(0f, -0.08f, 0f), new Vector3(0.6f, 0.1f, 0.6f), Materials.Glow);
                    return;

                case "quick_feet": Person(at, orange, 0.6f, false, false); return;
                case "strong_back": Person(at, paint, 0f, true, false); return;
                case "steady_hand": Person(at, Materials.Apron, 0f, false, true); return;

                case "careful_crew":
                    Person(at, Materials.Apron, 0f, false, false);
                    Person(Shifted(at, 0.9f), paint, 0f, false, true);
                    return;

                case "regulars":
                    Person(at, Materials.Denim, 0f, false, false);
                    Person(Shifted(at, 0.9f), orange, 0f, false, false);
                    return;

                case "fast_change":
                    at.gameObject.AddComponent<MachineThing>().Dress(content.Machine("tablesaw"));
                    return;

                case "freight_deal":
                    ItemFactory.Look(new ItemKey("pallet_8x40", "oak"), at, 2f);
                    return;

                default:
                    Box(at, 0f, 0f, 0f, 0.6f, 0.6f, 0.6f, Materials.Cardboard);
                    return;
            }
        }

        static Transform Shifted(Transform at, float x, float z = 0f)
        {
            var next = new GameObject("Daneben").transform;
            next.SetParent(at, false);
            next.localPosition = new Vector3(x, 0f, z);
            return next;
        }
    }
}
