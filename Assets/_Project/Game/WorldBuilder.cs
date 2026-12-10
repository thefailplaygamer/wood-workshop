using UnityEngine;
using WoodWorkshop.Core;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// Builds the garage, the yard and a bit of forest out of primitives, from code. Nothing is
    /// clicked together in a scene file, so every change to the layout shows up in the git diff.
    /// </summary>
    public static class WorldBuilder
    {
        public const float HallHalf = 3f;
        public const float WallHeight = 3f;

        public static Vector3 Build(Transform root)
        {
            Random.InitState(1);
            _treeNumber = 0;

            Ground(root);
            Hall(root);
            Interior(root);
            Furniture();
            FitInto(root, GameRuntime.Instance);
            Yard(root);
            Forest(root);

            return new Vector3(0f, 0.2f, -1.5f);
        }

        /// <summary>
        /// Everything that stands in the hall without being a machine. A bought machine has to
        /// know about it, otherwise it ends up inside the workbench. Written down here because
        /// here is where it gets built.
        /// </summary>
        static void Furniture()
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Company == null) return;

            var factory = runtime.Company.Factory;
            factory.ClearReserved();

            factory.Reserve(0f, 2.4f, 2.6f, 1.0f);      // Werkbank
            factory.Reserve(2.3f, 2.2f, 1.4f, 1.1f);    // Sägebock
            factory.Reserve(-2.2f, 0f, 1.0f, 2.1f);     // Drechselbank
            factory.Reserve(-2.2f, -2.0f, 1.0f, 2.1f);  // Platz der zweiten Bank, auch vorher
            factory.Reserve(2.3f, 0f, 1.1f, 0.9f);      // Kiste
            factory.Reserve(-2.85f, 2.2f, 0.4f, 1.6f);  // Werkzeugtafel
            factory.Reserve(0f, -5.6f, 2.8f, 1.4f);     // Verkaufsstand
            factory.Reserve(1.2f, -2.6f, 1.0f, 0.5f);   // Schleifstein
            factory.Reserve(-2.0f, 2.85f, 1.4f, 0.5f);  // Lagerregale, auch vorher
        }

        static void Ground(Transform root)
        {
            Box(root, "Boden", new Vector3(0f, -0.15f, 0f), new Vector3(90f, 0.2f, 90f), Materials.Grass);
            Box(root, "Hallenboden", new Vector3(0f, -0.03f, 0f), new Vector3(6.4f, 0.1f, 6.4f), Materials.Concrete);
            Box(root, "Hofboden", new Vector3(0f, -0.04f, -5.5f), new Vector3(8f, 0.08f, 5f), Materials.Concrete);
        }

        static void Hall(Transform root)
        {
            const float t = 0.2f;
            float h = WallHeight;
            float half = HallHalf + t / 2f;

            Box(root, "Wall north", new Vector3(0f, h / 2f, half), new Vector3(6.4f, h, t), Materials.Plaster);
            Box(root, "Wand Ost", new Vector3(half, h / 2f, 0f), new Vector3(t, h, 6.4f), Materials.Plaster);
            Box(root, "Wand West", new Vector3(-half, h / 2f, 0f), new Vector3(t, h, 6.4f), Materials.Plaster);

            // South wall with a two metre opening for the door.
            Box(root, "Wand Sued links", new Vector3(-2.1f, h / 2f, -half), new Vector3(2.2f, h, t), Materials.Plaster);
            Box(root, "Wand Sued rechts", new Vector3(2.1f, h / 2f, -half), new Vector3(2.2f, h, t), Materials.Plaster);
            Box(root, "Sturz", new Vector3(0f, 2.65f, -half), new Vector3(2.0f, 0.7f, t), Materials.Plaster);

            Box(root, "Dach", new Vector3(0f, h + 0.1f, 0f), new Vector3(6.8f, 0.2f, 6.8f), Materials.Plaster);

            var lamp = new GameObject("Hallenlicht");
            lamp.transform.SetParent(root, false);
            lamp.transform.position = new Vector3(0f, 2.7f, 0f);
            var light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.93f, 0.8f);
            light.intensity = 2.2f;
            light.range = 14f;
        }

        static void Interior(Transform root)
        {
            var bench = Box(root, "Werkbank", new Vector3(0f, 0.45f, 2.4f), new Vector3(2.4f, 0.9f, 0.8f), Materials.DarkWood);
            Station(bench, "bench", "station.bench", root, new Vector3(0f, 0.5f, 1.5f));

            var horse = Box(root, "Saegebock", new Vector3(2.3f, 0.5f, 2.2f), new Vector3(1.2f, 1.0f, 0.9f), Materials.Wood);
            Station(horse, "sawhorse", "station.sawhorse", root, new Vector3(1.6f, 0.5f, 1.4f))
                .Move = HandStation.Motion.Pull;

            Bank(root, "lathe", "Drechselbank", new Vector3(-2.2f, 0.4f, 0f));

            var board = Box(root, "Werkzeugkatalog", new Vector3(-2.85f, 1.6f, 2.2f), new Vector3(0.1f, 0.9f, 1.4f), Materials.Wood);
            board.AddComponent<Shop>();

            Grinder(root);
            Board(root);

            var crate = Box(root, "Crate", new Vector3(2.3f, 0.35f, 0f), new Vector3(0.9f, 0.7f, 0.7f), Materials.Wood);
            crate.AddComponent<Crate>();

            // Whoever is paid to fetch has to know where the box stands, and the world is what
            // decides that, not the core.
            var runtime = GameRuntime.Instance;
            if (runtime != null && runtime.Company != null)
            {
                runtime.Company.StoreX = crate.transform.position.x - 0.9f;
                runtime.Company.StoreZ = crate.transform.position.z;
            }

            // Something to pick up on the first run.
            ItemFactory.SpawnOnGround(new ItemKey("log", "spruce"), new Vector3(1.4f, 0.4f, -1.8f), root);
        }

        /// <summary>
        /// One lathe. The second one is the same bench with its own name, because from three
        /// people on, one bench holds half of the work time and everybody queues.
        /// </summary>
        public static Lathe Bank(Transform root, string netId, string name, Vector3 at)
        {
            var lathe = Box(root, name, at, new Vector3(0.6f, 0.8f, 1.9f), Materials.Metal);

            var turning = lathe.AddComponent<Lathe>();
            turning.NetId = netId;
            turning.OutputPoint = Marker(root, name + " Ablage", at + new Vector3(0.9f, 0.1f, 0.3f));

            var spindle = Cylinder(root, "Spindel", at + new Vector3(0f, 0.55f, 0f),
                                   new Vector3(0.12f, 0.8f, 0.12f), Materials.Metal);
            spindle.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            return turning;
        }

        /// <summary>The name of the purchase that puts the second bench into the hall.</summary>
        public const string SecondBench = "second_lathe";

        /// <summary>The purchase that opens the north wall and puts the barn behind it.</summary>
        public const string BarnRoom = "barn";

        /// <summary>The purchase that puts shelves on the north wall.</summary>
        public const string Shelves = "shelves";

        /// <summary>The barn, as a place to stand things: middle, width and depth.</summary>
        public static readonly Vector4 Barn = new Vector4(0f, 5.8f, 6.2f, 5.0f);

        /// <summary>
        /// Makes the workshop match what the firm owns. Called when the world is built, after a
        /// purchase and when a guest hears about the host's upgrades, so all three ways end up
        /// with the same hall instead of three places that each build a bench.
        /// </summary>
        public static void Fit(GameRuntime runtime) => FitInto(Bootstrap.WorldRoot, runtime);

        static void FitInto(Transform root, GameRuntime runtime)
        {
            if (root == null || runtime == null || runtime.Company == null) return;

            if (runtime.Company.IsUnlocked(SecondBench) && Find("lathe2") == null)
                Bank(root, "lathe2", "Zweite Drechselbank", new Vector3(-2.2f, 0.4f, -2.0f));

            if (runtime.Company.IsUnlocked(BarnRoom) && Named(root, "Barn") == null)
                Shed(root);

            if (runtime.Company.IsUnlocked(Shelves) && Named(root, "Shelves") == null)
                Racks(root);

            if (runtime.Company.HasRamp && Named(root, "Ramp") == null)
                Ramp(root);
        }

        /// <summary>A child of the world by name, so a part is built only once.</summary>
        static Transform Named(Transform root, string name)
        {
            if (root == null) return null;

            for (int i = 0; i < root.childCount; i++)
                if (root.GetChild(i).name == name) return root.GetChild(i);

            return null;
        }

        /// <summary>
        /// The barn behind the north wall. The wall itself loses its middle and keeps two
        /// pieces and a lintel, so the opening is a doorway and not a hole: you walk through
        /// it, and from the hall you see that the room is one room now.
        /// </summary>
        static void Shed(Transform root)
        {
            const float t = 0.2f;
            float h = WallHeight;
            float half = HallHalf + t / 2f;

            var old = Named(root, "Wall north");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            Box(root, "Wall north left", new Vector3(-2.1f, h / 2f, half), new Vector3(2.2f, h, t),
                Materials.Plaster);
            Box(root, "Wall north right", new Vector3(2.1f, h / 2f, half), new Vector3(2.2f, h, t),
                Materials.Plaster);
            Box(root, "Lintel north", new Vector3(0f, 2.65f, half), new Vector3(2.0f, 0.7f, t),
                Materials.Plaster);

            var barn = new GameObject("Barn").transform;
            barn.SetParent(root, false);

            float middle = Barn.y;
            float deep = Barn.w;
            float wide = Barn.z;
            float north = middle + deep / 2f + t / 2f;
            float side = wide / 2f + t / 2f;

            Box(barn, "Floor", new Vector3(0f, -0.03f, middle), new Vector3(wide + 0.2f, 0.1f, deep + 0.2f),
                Materials.Concrete);

            Box(barn, "Wall north", new Vector3(0f, h / 2f, north), new Vector3(wide + 0.4f, h, t),
                Materials.Plaster);
            Box(barn, "Wall east", new Vector3(side, h / 2f, middle), new Vector3(t, h, deep + 0.2f),
                Materials.Plaster);
            Box(barn, "Wall west", new Vector3(-side, h / 2f, middle), new Vector3(t, h, deep + 0.2f),
                Materials.Plaster);
            Box(barn, "Roof", new Vector3(0f, h + 0.1f, middle), new Vector3(wide + 0.6f, 0.2f, deep + 0.6f),
                Materials.Plaster);

            var lamp = new GameObject("Light");
            lamp.transform.SetParent(barn, false);
            lamp.transform.localPosition = new Vector3(0f, 2.7f, middle);

            var light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.93f, 0.8f);
            light.intensity = 2f;
            light.range = 13f;
        }

        /// <summary>
        /// The shelves on the north wall. They hold nothing you can pick off them: the box is
        /// where the stock lies, and the shelves are why more of it fits.
        /// </summary>
        static void Racks(Transform root)
        {
            var shelves = new GameObject("Shelves").transform;
            shelves.SetParent(root, false);

            Box(shelves, "Side left", new Vector3(-2.65f, 0.8f, 2.85f), new Vector3(0.06f, 1.6f, 0.4f),
                Materials.DarkWood);
            Box(shelves, "Side right", new Vector3(-1.35f, 0.8f, 2.85f), new Vector3(0.06f, 1.6f, 0.4f),
                Materials.DarkWood);

            for (int i = 0; i < 4; i++)
                Box(shelves, "Board " + i, new Vector3(-2f, 0.25f + i * 0.45f, 2.85f),
                    new Vector3(1.3f, 0.04f, 0.4f), Materials.Wood);
        }

        static Lathe Find(string netId)
        {
            foreach (var bench in Object.FindObjectsByType<Lathe>(FindObjectsSortMode.None))
                if (bench.NetId == netId) return bench;

            return null;
        }

        static void Yard(Transform root)
        {
            var stand = Box(root, "Sales stand", new Vector3(0f, 0.5f, -5.6f), new Vector3(2.4f, 1.0f, 0.8f), Materials.Wood);
            stand.AddComponent<SalesStand>();

            Box(root, "Standdach", new Vector3(0f, 2.3f, -5.6f), new Vector3(2.8f, 0.1f, 1.4f), Materials.Cloth);
            Box(root, "Pfosten links", new Vector3(-1.3f, 1.15f, -5.6f), new Vector3(0.1f, 2.3f, 0.1f), Materials.DarkWood);
            Box(root, "Pfosten rechts", new Vector3(1.3f, 1.15f, -5.6f), new Vector3(0.1f, 2.3f, 0.1f), Materials.DarkWood);

            ItemFactory.SpawnOnGround(new ItemKey("log", "spruce"), new Vector3(-2.6f, 0.4f, -7.5f), root);
            ItemFactory.SpawnOnGround(new ItemKey("log", "pine"), new Vector3(-2.0f, 0.4f, -8.2f), root);
            ItemFactory.SpawnOnGround(new ItemKey("log", "beech"), new Vector3(2.4f, 0.4f, -7.8f), root);
        }

        /// <summary>
        /// Finished pieces need a spot that lies inside the room. Taking it from the station's
        /// own facing put them in the north wall, where nobody could reach them.
        /// </summary>
        /// <summary>
        /// The loading ramp, out in the yard east of the door, where a lorry could actually
        /// pull up. Low enough to walk onto, so a belt can end on it.
        /// </summary>
        static void Ramp(Transform root)
        {
            var ramp = new GameObject("Ramp").transform;
            ramp.SetParent(root, false);

            Box(ramp, "Bed", new Vector3(4.6f, 0.45f, -4.2f), new Vector3(2.4f, 0.9f, 1.8f),
                Materials.Concrete);

            Box(ramp, "Edge", new Vector3(4.6f, 0.94f, -5.05f), new Vector3(2.4f, 0.08f, 0.12f),
                Materials.Metal);

            Box(ramp, "Post left", new Vector3(3.5f, 1.4f, -4.2f), new Vector3(0.12f, 1.0f, 0.12f),
                Materials.Metal);

            Box(ramp, "Post right", new Vector3(5.7f, 1.4f, -4.2f), new Vector3(0.12f, 1.0f, 0.12f),
                Materials.Metal);

            Box(ramp, "Roof", new Vector3(4.6f, 1.95f, -4.2f), new Vector3(2.6f, 0.08f, 2.0f),
                Materials.Metal);

            var spot = Box(ramp, "Spot", new Vector3(4.6f, 1.0f, -4.2f), new Vector3(2.2f, 0.12f, 1.6f),
                           Materials.DarkWood);

            spot.AddComponent<ShippingRamp>();
        }

        /// <summary>
        /// The board beside the door, on the inside of the south wall. Flat against the wall,
        /// so it takes no floor and nothing has to be reserved for it.
        /// </summary>
        static void Board(Transform root)
        {
            var board = Box(root, "Noticeboard", new Vector3(-2.0f, 1.5f, -2.98f),
                            new Vector3(1.4f, 0.9f, 0.06f), Materials.DarkWood);

            Box(board.transform, "Paper", new Vector3(0f, 0f, -0.05f), new Vector3(0.82f, 0.74f, 0.02f),
                Materials.Cloth);

            board.AddComponent<Noticeboard>();
        }

        /// <summary>
        /// The grindstone beside the door. A wheel on a stand, and the only thing in the hall
        /// that puts an edge back on a tool.
        /// </summary>
        static void Grinder(Transform root)
        {
            var stand = Box(root, "Grindstone", new Vector3(1.2f, 0.4f, -2.6f),
                            new Vector3(0.7f, 0.8f, 0.4f), Materials.DarkWood);

            var wheel = Cylinder(stand.transform, "Wheel", new Vector3(0f, 0.55f, 0f),
                                 new Vector3(1.1f, 0.12f, 1.1f), Materials.Metal);
            wheel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var hit = wheel.GetComponent<Collider>();
            if (hit != null) Object.Destroy(hit);

            // The component sits on the stand, so the whole thing is one thing to look at.
            stand.AddComponent<Grindstone>();
        }

        static HandStation Station(GameObject go, string stationId, string label,
                                   Transform root, Vector3 outputAt)
        {
            var station = go.AddComponent<HandStation>();
            station.StationId = stationId;
            station.Label = label;
            station.SpeedEffect = "saw_speed";
            station.OutputPoint = Marker(root, stationId + " tray", outputAt);
            return station;
        }

        static Transform Marker(Transform root, string name, Vector3 at)
        {
            var marker = new GameObject(name).transform;
            marker.SetParent(root, false);
            marker.localPosition = at;
            return marker;
        }

        /// <summary>
        /// The forest, one ring per sector, as the content data describes them. Which woods
        /// stand where and how far out is not a decision for this code.
        /// </summary>
        static void Forest(Transform root)
        {
            var forest = new GameObject("Wald").transform;
            forest.SetParent(root, false);
            forest.gameObject.AddComponent<Grove>();

            var runtime = GameRuntime.Instance;
            if (runtime == null) return;

            foreach (var pair in runtime.Content.Sectors)
            {
                var sector = pair.Value;
                if (sector.Woods.Count == 0) continue;

                int planted = 0;
                for (int tries = 0; tries < sector.Trees * 6 && planted < sector.Trees; tries++)
                {
                    float angle = Random.Range(0f, Mathf.PI * 2f);
                    float distance = Random.Range(sector.Inner, sector.Outer);
                    var at = new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);

                    // The lane south of the yard stays clear, that is where the deliveries go.
                    if (at.z < 0f && Mathf.Abs(at.x) < 6f && at.z > -12f) continue;

                    string wood = sector.Woods[planted % sector.Woods.Count];
                    var tree = Tree(forest, at, Random.Range(4.5f, 7.5f), wood, sector.Id);
                    MakeFellable(tree);
                    planted++;
                }
            }
        }

        /// <summary>
        /// One tree, trunk and crown, without the axe part. A sapling is the same thing at a
        /// smaller scale, which is why this stands on its own.
        /// </summary>
        public static Transform Tree(Transform forest, Vector3 at, float height, string woodId,
                                     string sectorId = null)
        {
            var tree = new GameObject("Baum").transform;
            tree.SetParent(forest, false);
            tree.localPosition = at;

            Cylinder(tree, "Stamm", new Vector3(0f, height / 2f, 0f),
                new Vector3(0.45f, height / 2f, 0.45f), Materials.DarkWood);
            Sphere(tree, "Krone", new Vector3(0f, height + 0.6f, 0f),
                Vector3.one * Random.Range(3f, 4.6f), Materials.Leaves);

            var mark = tree.gameObject.AddComponent<TreeShape>();
            mark.Height = height;
            mark.WoodId = woodId;
            if (!string.IsNullOrEmpty(sectorId)) mark.SectorId = sectorId;
            return tree;
        }

        /// <summary>Turns a grown tree into one that can be felled.</summary>
        /// <summary>Counts up for the whole run, so two trees never share a name.</summary>
        /// <summary>
        /// Counts the trees for their network names. Reset for every world, so a second
        /// workshop in the same session does not continue at baum17.
        /// </summary>
        static int _treeNumber;

        public static FellableTree MakeFellable(Transform tree)
        {
            var shape = tree.GetComponent<TreeShape>();
            float height = shape != null ? shape.Height : 6f;

            var fellable = tree.gameObject.AddComponent<FellableTree>();
            fellable.NetId = "baum" + (++_treeNumber);
            fellable.WoodId = shape != null ? shape.WoodId : "spruce";
            fellable.SectorId = shape != null ? shape.SectorId : "home";
            fellable.TrunkHeight = height;
            fellable.Health = 110f + height * 9f;
            fellable.LogCount = height > 6.2f ? 3 : 2;
            return fellable;
        }


        public static GameObject Box(Transform parent, string name, Vector3 at, Vector3 size, Material material) =>
            Primitive(PrimitiveType.Cube, parent, name, at, size, material);

        public static GameObject Cylinder(Transform parent, string name, Vector3 at, Vector3 size, Material material) =>
            Primitive(PrimitiveType.Cylinder, parent, name, at, size, material);

        static GameObject Sphere(Transform parent, string name, Vector3 at, Vector3 size, Material material) =>
            Primitive(PrimitiveType.Sphere, parent, name, at, size, material);

        static GameObject Primitive(PrimitiveType type, Transform parent, string name,
            Vector3 at, Vector3 size, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }
    }
}
