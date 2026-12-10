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
            factory.Reserve(2.75f, 2.6f, 0.7f, 0.7f);   // Tonne
            factory.Reserve(-2.85f, -2.75f, 0.6f, 0.6f); // Besen in der Ecke
        }

        static void Ground(Transform root)
        {
            var meadow = Box(root, "Boden", new Vector3(0f, -0.15f, 0f), new Vector3(140f, 0.2f, 140f),
                             Materials.Grass);

            // A meadow needs its grass small, or it is a bedsheet with a pattern on it.
            Materials.Tile(meadow, meadow.transform.localScale, 0.5f);

            var floor = Box(root, "Hallenboden", new Vector3(0f, -0.03f, 0f), new Vector3(6.4f, 0.1f, 6.4f),
                            Materials.Concrete);
            Materials.Tile(floor, floor.transform.localScale, 0.5f);

            var apron = Box(root, "Hofboden", new Vector3(0f, -0.04f, -5.5f), new Vector3(8f, 0.08f, 5f),
                            Materials.Weathered);
            Materials.Tile(apron, apron.transform.localScale, 0.4f);

            // The way out to the road, worn down to gravel.
            Box(root, "Zufahrt", new Vector3(0f, -0.05f, -13f), new Vector3(5f, 0.06f, 11f),
                Materials.Gravel);
        }

        static void Hall(Transform root)
        {
            const float t = 0.2f;
            float h = WallHeight;
            float half = HallHalf + t / 2f;

            // The window openings are given here, and the wall is built around them.
            var north = Wall(root, "Wall north", false, half, 6.4f, h, t, 1.35f, 2.45f, 0f, 1.6f);
            Wall(root, "Wand Ost", true, half, 6.4f, h, t, 1.35f, 2.45f, 1.2f, 1.6f);
            Wall(root, "Wand West", true, -half, 6.4f, h, t, 1.35f, 2.45f, 1.2f, 1.6f, -1.4f, 1.6f);

            // A board skirt on the outside, which is what a workshop out of town is clad in.
            Skirt(root, north, h);

            // South wall with a two metre opening for the door.
            Box(root, "Wand Sued links", new Vector3(-2.1f, h / 2f, -half), new Vector3(2.2f, h, t), Materials.Plaster);
            Box(root, "Wand Sued rechts", new Vector3(2.1f, h / 2f, -half), new Vector3(2.2f, h, t), Materials.Plaster);
            Box(root, "Sturz", new Vector3(0f, 2.65f, -half), new Vector3(2.0f, 0.7f, t), Materials.Plaster);

            // The ceiling of the room. The roof sits above it and is seen from outside only.
            Box(root, "Decke", new Vector3(0f, h + 0.1f, 0f), new Vector3(6.8f, 0.2f, 6.8f),
                Materials.Floorboards);

            Roof(root, h);
            Door(root, h);

            // The air in the room. Dust is half of what a workshop looks like.
            Haze.Hang(root, new Vector3(0f, 1.6f, 0f), new Vector3(6f, 2.6f, 6f));
            Lamps(root, h);
        }

        /// <summary>
        /// One wall with holes in it. Below the openings and above them the wall runs through,
        /// between them it is built in pieces, which is how a wall with windows is put up.
        /// The openings come in pairs of middle and width, measured along the wall.
        /// </summary>
        static Transform Wall(Transform root, string name, bool alongZ, float across, float length,
                              float h, float t, float sill, float head, params float[] openings)
        {
            // One group per wall, so whatever later knocks a wall out takes all of it: the
            // pieces, the windows in it and the boards on it.
            var wall = new GameObject(name).transform;
            wall.SetParent(root, false);

            Vector3 At(float along, float up) =>
                alongZ ? new Vector3(across, up, along) : new Vector3(along, up, across);

            Vector3 Size(float run, float tall) =>
                alongZ ? new Vector3(t, tall, run) : new Vector3(run, tall, t);

            Box(wall, name + " unten", At(0f, sill / 2f), Size(length, sill), Materials.Plaster);
            Box(wall, name + " oben", At(0f, (h + head) / 2f), Size(length, h - head), Materials.Plaster);

            // Walk the wall from one end to the other and fill what the openings leave.
            float from = -length / 2f;

            for (int i = 0; i + 1 < openings.Length; i += 2)
            {
                float left = openings[i] - openings[i + 1] / 2f;

                if (left > from + 0.02f)
                {
                    Box(wall, name + " Pfeiler " + i, At((from + left) / 2f, (sill + head) / 2f),
                        Size(left - from, head - sill), Materials.Plaster);
                }

                from = openings[i] + openings[i + 1] / 2f;
            }

            if (from < length / 2f - 0.02f)
            {
                Box(wall, name + " Pfeiler Ende", At((from + length / 2f) / 2f, (sill + head) / 2f),
                    Size(length / 2f - from, head - sill), Materials.Plaster);
            }

            // The glass goes into the holes that were just left for it.
            for (int i = 0; i + 1 < openings.Length; i += 2)
            {
                var middle = At(openings[i], (sill + head) / 2f);
                var hole = Size(openings[i + 1], head - sill);

                Window(wall, middle, new Vector3(alongZ ? 0.12f : hole.x, hole.y,
                                                alongZ ? hole.z : 0.12f));
            }

            return wall;
        }

        /// <summary>
        /// The man with the van. What the crew learns, the tools and the wood by the load are
        /// bought from him, because somebody has to deliver them, and a board on the wall never
        /// did. He stands in the yard beside the gate, out of the way in.
        /// </summary>
        static void Trader(Transform root)
        {
            var place = new GameObject("Haendler").transform;
            place.SetParent(root, false);
            place.localPosition = new Vector3(-4.8f, 0f, -6.4f);
            place.localRotation = Quaternion.Euler(0f, 28f, 0f);

            // His own look, fixed, so he is the same man in every workshop.
            var look = new Core.Look
            {
                Build = 3, Skin = 1, Hair = 5, HairCut = 0, Beard = 1,
                Shirt = 5, Trousers = 5, Apron = "apron_leather", Hat = "cap_wool"
            };

            var figure = Figure.Build(place, "Koerper", look);
            figure.Pose(0f, false, false, 0f);

            // A crate of samples at his feet, so he is standing at something.
            Box(place, "Kiste", new Vector3(0.75f, 0.28f, 0.2f), new Vector3(0.7f, 0.56f, 0.5f),
                Materials.Planks);

            Box(place, "Deckel", new Vector3(0.75f, 0.58f, 0.2f), new Vector3(0.74f, 0.04f, 0.54f),
                Materials.DarkWood);

            // The shop is him. Standing where a person stands, so it needs a body to talk to.
            var solid = place.gameObject.AddComponent<CapsuleCollider>();
            solid.height = 1.8f;
            solid.radius = 0.34f;
            solid.center = new Vector3(0f, 0.9f, 0f);

            place.gameObject.AddComponent<Shop>();
        }

        /// <summary>
        /// Boards around the foot of the building on the outside. Plaster alone up to the roof
        /// looks poured; a skirt of boards looks like somebody built it.
        /// </summary>
        static void Skirt(Transform root, Transform north, float h)
        {
            float out1 = HallHalf + 0.23f;

            Box(north, "Schalung Nord", new Vector3(0f, 0.55f, out1), new Vector3(6.9f, 1.1f, 0.08f),
                Materials.Planks);

            Box(root, "Schalung Ost", new Vector3(out1, 0.55f, 0f), new Vector3(0.08f, 1.1f, 6.9f),
                Materials.Planks);

            Box(root, "Schalung West", new Vector3(-out1, 0.55f, 0f), new Vector3(0.08f, 1.1f, 6.9f),
                Materials.Planks);

            Box(root, "Schalung Sued links", new Vector3(-2.3f, 0.55f, -out1),
                new Vector3(2.3f, 1.1f, 0.08f), Materials.Planks);

            Box(root, "Schalung Sued rechts", new Vector3(2.3f, 0.55f, -out1),
                new Vector3(2.3f, 1.1f, 0.08f), Materials.Planks);

            // The band that caps the boards, round three sides and in two pieces on the fourth:
            // it sits at hip height, and across the doorway it was a bar nobody could climb.
            Box(root, "Sims Nord", new Vector3(0f, 1.14f, out1),
                new Vector3(7f, 0.1f, 0.14f), Materials.DarkWood);

            Box(root, "Sims Sued links", new Vector3(-2.3f, 1.14f, -out1),
                new Vector3(2.4f, 0.1f, 0.14f), Materials.DarkWood);

            Box(root, "Sims Sued rechts", new Vector3(2.3f, 1.14f, -out1),
                new Vector3(2.4f, 0.1f, 0.14f), Materials.DarkWood);

            foreach (var side in new[] { 1, -1 })
            {
                Box(root, "Sims quer " + side, new Vector3(out1 * side, 1.14f, 0f),
                    new Vector3(0.14f, 0.1f, 7f), Materials.DarkWood);
            }
        }

        /// <summary>
        /// A roof with a ridge and an overhang. Two slopes and two gables, in corrugated sheet,
        /// which is what a workshop out of town really has on it.
        /// </summary>
        static void Roof(Transform root, float h)
        {
            const float span = 7.4f;      // wider than the walls, so it overhangs
            const float rise = 1.5f;
            float slope = Mathf.Sqrt(Mathf.Pow(span / 2f, 2f) + rise * rise);
            float angle = Mathf.Atan2(rise, span / 2f) * Mathf.Rad2Deg;

            var roof = new GameObject("Dach").transform;
            roof.SetParent(root, false);

            var west = Box(roof, "Dachflaeche West", new Vector3(-span / 4f, h + 0.3f + rise / 2f, 0f),
                           new Vector3(slope, 0.12f, 7.4f), Materials.Sheet);
            west.transform.localRotation = Quaternion.Euler(0f, 0f, angle);

            var east = Box(roof, "Dachflaeche Ost", new Vector3(span / 4f, h + 0.3f + rise / 2f, 0f),
                           new Vector3(slope, 0.12f, 7.4f), Materials.Sheet);
            east.transform.localRotation = Quaternion.Euler(0f, 0f, -angle);

            Box(roof, "First", new Vector3(0f, h + 0.3f + rise, 0f), new Vector3(0.3f, 0.12f, 7.5f),
                Materials.Metal);

            // The triangles that close the ends, in boards.
            Meshes.Shape(roof, "Giebel Nord", Meshes.Gable(), new Vector3(0f, h + 0.3f + rise / 2f, 3.1f),
                         new Vector3(span - 0.6f, rise, 0.16f), Materials.Planks);

            Meshes.Shape(roof, "Giebel Sued", Meshes.Gable(), new Vector3(0f, h + 0.3f + rise / 2f, -3.1f),
                         new Vector3(span - 0.6f, rise, 0.16f), Materials.Planks);

            // A gutter along both eaves, with one downpipe where it can be seen.
            Box(roof, "Rinne West", new Vector3(-span / 2f + 0.1f, h + 0.24f, 0f),
                new Vector3(0.14f, 0.14f, 7.4f), Materials.Metal);

            Box(roof, "Rinne Ost", new Vector3(span / 2f - 0.1f, h + 0.24f, 0f),
                new Vector3(0.14f, 0.14f, 7.4f), Materials.Metal);

            Box(roof, "Fallrohr", new Vector3(span / 2f - 0.1f, h / 2f, -3.0f),
                new Vector3(0.12f, h, 0.12f), Materials.Metal);
        }


        /// <summary>One window: a hole in the wall, a frame, a cross bar and the glass.</summary>
        static void Window(Transform root, Vector3 at, Vector3 size)
        {
            bool sideways = size.x < size.z;

            var frame = new GameObject("Fenster").transform;
            frame.SetParent(root, false);
            frame.localPosition = at;

            // The wall is already there, so the opening is cut by putting the glass in front of
            // a hole that the wall pieces leave. The frame is what makes it read as a window.
            float w = sideways ? 0.06f : size.x * 1.1f;
            float d = sideways ? size.z * 1.1f : 0.06f;

            Box(frame, "Glas", Vector3.zero,
                new Vector3(sideways ? 0.04f : size.x, size.y, sideways ? size.z : 0.04f),
                Materials.Glass);

            float outX = sideways ? 0.08f : size.x * 0.5f + 0.05f;
            float outZ = sideways ? size.z * 0.5f + 0.05f : 0.08f;

            Box(frame, "Rahmen oben", new Vector3(0f, size.y / 2f, 0f),
                new Vector3(sideways ? 0.16f : size.x + 0.16f, 0.1f, sideways ? size.z + 0.16f : 0.16f),
                Materials.Planks);

            Box(frame, "Rahmen unten", new Vector3(0f, -size.y / 2f, 0f),
                new Vector3(sideways ? 0.18f : size.x + 0.16f, 0.1f, sideways ? size.z + 0.16f : 0.18f),
                Materials.Planks);

            Box(frame, "Rahmen links", new Vector3(sideways ? 0f : -outX, 0f, sideways ? -outZ : 0f),
                new Vector3(sideways ? 0.16f : 0.1f, size.y, sideways ? 0.1f : 0.16f), Materials.Planks);

            Box(frame, "Rahmen rechts", new Vector3(sideways ? 0f : outX, 0f, sideways ? outZ : 0f),
                new Vector3(sideways ? 0.16f : 0.1f, size.y, sideways ? 0.1f : 0.16f), Materials.Planks);

            Box(frame, "Sprosse", Vector3.zero,
                new Vector3(sideways ? 0.14f : 0.06f, size.y, sideways ? 0.06f : 0.14f), Materials.Planks);
        }

        /// <summary>
        /// The doorway: a frame around the opening, a lamp over it, and a board with a saw
        /// painted on it. No word on it, because a word would have to be translated and a
        /// painted saw says the same in every language.
        /// </summary>
        static void Door(Transform root, float h)
        {
            float half = HallHalf + 0.1f;

            Box(root, "Tuerpfosten links", new Vector3(-1.1f, 1.5f, -half), new Vector3(0.2f, 3f, 0.3f),
                Materials.Planks);

            Box(root, "Tuerpfosten rechts", new Vector3(1.1f, 1.5f, -half), new Vector3(0.2f, 3f, 0.3f),
                Materials.Planks);

            Box(root, "Tuerbalken", new Vector3(0f, 2.95f, -half), new Vector3(2.4f, 0.26f, 0.3f),
                Materials.Planks);

            var sign = Box(root, "Schild", new Vector3(0f, 2.42f, -half - 0.2f),
                           new Vector3(1.3f, 0.42f, 0.06f), Materials.DarkWood);

            // It hangs over the doorway and nobody has to bump into it.
            foreach (var solid in sign.GetComponentsInChildren<Collider>()) Object.Destroy(solid);

            // A saw on the board: a blade and a handle, two boxes, read at ten metres.
            Box(sign.transform, "Blatt", new Vector3(-0.1f, 0f, -0.6f), new Vector3(0.5f, 0.3f, 0.3f),
                Materials.Metal);

            Box(sign.transform, "Griff", new Vector3(0.3f, -0.1f, -0.6f), new Vector3(0.2f, 0.5f, 0.4f),
                Materials.Wood);

            var lamp = new GameObject("Tuerlicht");
            lamp.transform.SetParent(root, false);
            lamp.transform.localPosition = new Vector3(0f, 2.8f, -half - 0.4f);

            var light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.88f, 0.68f);
            light.intensity = 1.4f;
            light.range = 7f;
            light.shadows = LightShadows.None;

            Meshes.Shape(lamp.transform, "Schirm", Meshes.Trunk(0.4f), new Vector3(0f, 0.2f, 0f),
                         new Vector3(0.32f, 0.2f, 0.32f), Materials.Metal,
                         Quaternion.Euler(180f, 0f, 0f));
        }

        /// <summary>
        /// Two lamps under the ceiling with shades, rather than one bare bulb in the middle.
        /// Shadows from one of them only: two shadow casting lamps in one room cost more than
        /// they are worth.
        /// </summary>
        static void Lamps(Transform root, float h)
        {
            for (int i = 0; i < 2; i++)
            {
                float z = i == 0 ? 1.6f : -1.6f;

                var lamp = new GameObject("Hallenlicht " + i);
                lamp.transform.SetParent(root, false);
                lamp.transform.localPosition = new Vector3(0f, h - 0.45f, z);

                var light = lamp.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.94f, 0.82f);
                light.intensity = 3.2f;
                light.range = 11f;
                light.shadows = i == 0 ? LightShadows.Soft : LightShadows.None;

                Meshes.Shape(lamp.transform, "Schirm", Meshes.Trunk(0.35f), new Vector3(0f, 0.26f, 0f),
                             new Vector3(0.5f, 0.26f, 0.5f), Materials.Metal,
                             Quaternion.Euler(180f, 0f, 0f));

                Box(lamp.transform, "Kabel", new Vector3(0f, 0.38f, 0f), new Vector3(0.04f, 0.46f, 0.04f),
                    Materials.Metal);

                Box(lamp.transform, "Birne", Vector3.zero, new Vector3(0.14f, 0.16f, 0.14f),
                    Materials.Glow);
            }
        }

        static void Interior(Transform root)
        {
            var bench = Box(root, "Werkbank", new Vector3(0f, 0.45f, 2.4f), new Vector3(2.4f, 0.9f, 0.8f),
                            Materials.DarkWood);
            Station(bench, "bench", "station.bench", root, new Vector3(0f, 0.5f, 1.5f));
            Bench(root);

            var horse = Box(root, "Saegebock", new Vector3(2.3f, 0.5f, 2.2f), new Vector3(1.2f, 1.0f, 0.9f), Materials.Wood);
            Station(horse, "sawhorse", "station.sawhorse", root, new Vector3(1.6f, 0.5f, 1.4f))
                .Move = HandStation.Motion.Pull;

            Bank(root, "lathe", "Drechselbank", new Vector3(-2.2f, 0.4f, 0f));

            var board = Box(root, "Werkzeugkatalog", new Vector3(-2.85f, 1.6f, 2.2f),
                            new Vector3(0.1f, 0.9f, 1.4f), Materials.Planks);

            Tools(board.transform);
            Trim(root);
            Clutter(root);

            Grinder(root);
            Board(root);

            var crate = Box(root, "Crate", new Vector3(2.3f, 0.35f, 0f), new Vector3(0.9f, 0.7f, 0.7f),
                            Materials.Planks);
            crate.AddComponent<Crate>();

            // Battens on the corners and a lid that stands open, so a box is a box.
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sz in new[] { -1f, 1f })
                {
                    var batten = Box(crate.transform, "Kante", new Vector3(sx * 0.48f, 0f, sz * 0.48f),
                                     new Vector3(0.08f, 1.04f, 0.08f), Materials.DarkWood);

                    // The box is what you look at and reach into, not the batten on its corner.
                    Object.Destroy(batten.GetComponent<Collider>());
                }

            var lid = Box(root, "Kistendeckel", new Vector3(2.3f, 0.78f, 0.36f),
                          new Vector3(0.9f, 0.06f, 0.7f), Materials.Planks);
            lid.transform.localRotation = Quaternion.Euler(-64f, 0f, 0f);
            Object.Destroy(lid.GetComponent<Collider>());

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
        /// What the workbench is made of, under the slab that the game already uses as the
        /// bench: four legs, an apron, a vise at the left end and a drawer under the top.
        /// </summary>
        static void Bench(Transform root)
        {
            var at = new Vector3(0f, 0f, 2.4f);

            foreach (var sx in new[] { -1f, 1f })
                foreach (var sz in new[] { -1f, 1f })
                {
                    Box(root, "Bankbein", at + new Vector3(sx * 1.08f, 0.22f, sz * 0.32f),
                        new Vector3(0.12f, 0.44f, 0.12f), Materials.DarkWood);
                }

            Box(root, "Bankzarge", at + new Vector3(0f, 0.44f, -0.3f), new Vector3(2.1f, 0.14f, 0.08f),
                Materials.DarkWood);

            Box(root, "Schublade", at + new Vector3(0.5f, 0.68f, -0.38f), new Vector3(0.8f, 0.22f, 0.06f),
                Materials.Planks);

            Box(root, "Griff", at + new Vector3(0.5f, 0.68f, -0.44f), new Vector3(0.3f, 0.04f, 0.05f),
                Materials.Metal);

            // The vise at the end of the bench.
            Box(root, "Schraubstock", at + new Vector3(-1.1f, 0.78f, -0.2f),
                new Vector3(0.3f, 0.2f, 0.24f), Materials.Metal);

            Cylinder(root, "Spindel", at + new Vector3(-1.34f, 0.78f, -0.2f),
                     new Vector3(0.05f, 0.14f, 0.05f), Materials.Metal)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }

        /// <summary>
        /// Tools hanging on the board: a saw, two chisels, a hammer, a square. Shapes only,
        /// read from two metres away, which is as close as anybody gets to a wall.
        /// </summary>
        static void Tools(Transform board)
        {
            // The board lies flat against the wall, so what hangs on it is thin in x.
            Box(board, "Saege Blatt", new Vector3(1.2f, 0.2f, -0.28f), new Vector3(0.3f, 0.18f, 0.5f),
                Materials.Metal);

            Box(board, "Saege Griff", new Vector3(1.2f, 0.06f, 0.08f), new Vector3(0.3f, 0.1f, 0.12f),
                Materials.DarkWood);

            for (int i = 0; i < 2; i++)
            {
                Box(board, "Stechbeitel " + i, new Vector3(1.2f, -0.12f, -0.2f + i * 0.16f),
                    new Vector3(0.22f, 0.26f, 0.035f), Materials.Metal);

                Box(board, "Beitelgriff " + i, new Vector3(1.2f, -0.3f, -0.2f + i * 0.16f),
                    new Vector3(0.26f, 0.14f, 0.055f), Materials.DarkWood);
            }

            Box(board, "Hammer Kopf", new Vector3(1.2f, 0.32f, 0.3f), new Vector3(0.3f, 0.07f, 0.13f),
                Materials.Metal);

            Box(board, "Hammer Stiel", new Vector3(1.2f, 0.08f, 0.3f), new Vector3(0.24f, 0.3f, 0.05f),
                Materials.Wood);

            Box(board, "Winkel", new Vector3(1.2f, -0.3f, 0.34f), new Vector3(0.2f, 0.04f, 0.3f),
                Materials.Metal);

            Box(board, "Winkel Schenkel", new Vector3(1.2f, -0.18f, 0.46f), new Vector3(0.2f, 0.3f, 0.04f),
                Materials.Metal);
        }

        /// <summary>
        /// What a room has and a box does not: boards along the foot of the walls, beams under
        /// the ceiling, and a floor that is not one grey sheet.
        /// </summary>
        static void Trim(Transform root)
        {
            float half = HallHalf - 0.04f;

            foreach (var side in new[] { 1f, -1f })
            {
                Box(root, "Sockel Ost West " + side, new Vector3(half * side, 0.45f, 0f),
                    new Vector3(0.06f, 0.9f, 6.3f), Materials.Planks);

                Box(root, "Leiste Ost West " + side, new Vector3(half * side, 0.93f, 0f),
                    new Vector3(0.1f, 0.06f, 6.3f), Materials.DarkWood);
            }

            // The north wall takes the board and the rail in one piece. The south wall has the
            // door in it, so both stop either side of it: at knee height they were a hurdle.
            Box(root, "Sockel Nord", new Vector3(0f, 0.45f, half),
                new Vector3(6.3f, 0.9f, 0.06f), Materials.Planks);

            Box(root, "Leiste Nord", new Vector3(0f, 0.93f, half),
                new Vector3(6.3f, 0.06f, 0.1f), Materials.DarkWood);

            foreach (var hand in new[] { -1f, 1f })
            {
                Box(root, "Sockel Sued " + hand, new Vector3(hand * 2.25f, 0.45f, -half),
                    new Vector3(1.9f, 0.9f, 0.06f), Materials.Planks);

                Box(root, "Leiste Sued " + hand, new Vector3(hand * 2.25f, 0.93f, -half),
                    new Vector3(1.9f, 0.06f, 0.1f), Materials.DarkWood);
            }

            // Beams across the room, which is what holds the roof up and what you look at
            // when you stand under it.
            for (int i = -2; i <= 2; i++)
            {
                Box(root, "Balken " + i, new Vector3(0f, WallHeight - 0.12f, i * 1.3f),
                    new Vector3(6.3f, 0.18f, 0.16f), Materials.DarkWood);
            }
        }

        /// <summary>
        /// The things nobody buys and every workshop has: a broom, a bin, a stack of offcuts,
        /// a bucket, shavings that never get swept up.
        /// </summary>
        static void Clutter(Transform root)
        {
            var stick = Box(root, "Besenstiel", new Vector3(-2.86f, 0.8f, -2.75f),
                            new Vector3(0.05f, 1.6f, 0.05f), Materials.Wood);
            stick.transform.localRotation = Quaternion.Euler(-10f, 0f, -6f);

            Box(stick.transform, "Besen", new Vector3(0f, -0.52f, 0f), new Vector3(1.2f, 0.12f, 4f),
                Materials.DarkWood);

            Cylinder(root, "Tonne", new Vector3(2.75f, 0.3f, 2.6f), new Vector3(0.5f, 0.3f, 0.5f),
                     Materials.Metal);

            Cylinder(root, "Eimer", new Vector3(-2.45f, 0.12f, -2.85f), new Vector3(0.3f, 0.12f, 0.3f),
                     Materials.Flat("eimer", new Color(0.25f, 0.42f, 0.55f)));

            // A stack of offcuts under the bench.
            for (int i = 0; i < 5; i++)
            {
                var cut = Box(root, "Verschnitt " + i, new Vector3(-0.9f + i * 0.02f, 0.04f + i * 0.07f, 2.5f),
                              new Vector3(0.9f, 0.07f, 0.16f), Materials.Wood);

                cut.transform.localRotation = Quaternion.Euler(0f, i * 4f - 8f, 0f);
            }

            // Shavings, in three small heaps of curls rather than sheets of paper.
            var shaving = Materials.Flat("spaene", new Color(0.86f, 0.74f, 0.52f));

            for (int heap = 0; heap < 3; heap++)
            {
                float hx = -2.3f + heap * 2.2f;
                float hz = heap == 1 ? -2.4f : -1.1f;

                for (int i = 0; i < 9; i++)
                {
                    float turn = (heap * 9 + i) * 47f;
                    float reach = 0.06f + (i % 4) * 0.07f;

                    var curl = Box(root, "Span " + heap + " " + i,
                                   new Vector3(hx + Mathf.Cos(turn) * reach, 0.012f,
                                               hz + Mathf.Sin(turn) * reach),
                                   new Vector3(0.11f, 0.02f, 0.03f), shaving);

                    curl.transform.localRotation = Quaternion.Euler(0f, turn * 2f, 0f);
                    Object.Destroy(curl.GetComponent<Collider>());
                }
            }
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

            // The bench the lathe stands on, and the head and tail the work turns between.
            foreach (var sz in new[] { -1f, 1f })
            {
                Box(root, name + " Fuss", at + new Vector3(0f, -0.2f, sz * 0.8f),
                    new Vector3(0.5f, 0.4f, 0.16f), Materials.DarkWood);
            }

            Box(root, name + " Spindelstock", at + new Vector3(0f, 0.62f, -0.78f),
                new Vector3(0.44f, 0.44f, 0.34f), Materials.Metal);

            Box(root, name + " Reitstock", at + new Vector3(0f, 0.58f, 0.8f),
                new Vector3(0.36f, 0.36f, 0.26f), Materials.Metal);

            Box(root, name + " Auflage", at + new Vector3(0.26f, 0.5f, 0f),
                new Vector3(0.08f, 0.1f, 0.9f), Materials.Metal);

            Cylinder(root, name + " Handrad", at + new Vector3(0f, 0.58f, 1f),
                     new Vector3(0.22f, 0.03f, 0.22f), Materials.Metal)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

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

            // The shelves hold what the box holds: they are the same store, reached from the
            // other side of the room. Standing there and finding nothing to do was worse than
            // having no shelves at all.
            var reach = new GameObject("Regalgriff");
            reach.transform.SetParent(shelves, false);
            reach.transform.localPosition = new Vector3(-2f, 0.9f, 2.85f);

            var solid = reach.AddComponent<BoxCollider>();
            solid.size = new Vector3(1.4f, 1.8f, 0.5f);

            var store = reach.AddComponent<Crate>();
            store.Id = "shelves";
            store.Label = "station.shelves";

            // A belt looks the stores up once and keeps them. There is one more now.
            Belts.ForgetEnds();
        }

        static Lathe Find(string netId)
        {
            foreach (var bench in Object.FindObjectsByType<Lathe>(FindObjectsSortMode.None))
                if (bench.NetId == netId) return bench;

            return null;
        }

        static void Yard(Transform root)
        {
            // The stand used to stand square in front of the door, where it was the first
            // thing anybody walked into. It belongs beside the way in, not across it.
            var market = new GameObject("Verkauf").transform;
            market.SetParent(root, false);
            market.localPosition = new Vector3(4.4f, 0f, 0f);

            var stand = Box(market, "Sales stand", new Vector3(0f, 0.5f, -5.6f), new Vector3(2.4f, 1.0f, 0.8f), Materials.Wood);
            stand.AddComponent<SalesStand>();

            // A striped awning on a slope, held up by two posts with braces. A flat slab over
            // a market stall looks like a bus shelter.
            var awning = Box(market, "Standdach", new Vector3(0f, 2.26f, -5.75f),
                             new Vector3(3.0f, 0.08f, 1.7f), Materials.Awning);
            awning.transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);

            Box(market, "Standkante", new Vector3(0f, 2.06f, -6.55f), new Vector3(3.0f, 0.12f, 0.06f),
                Materials.DarkWood);

            foreach (var side in new[] { -1f, 1f })
            {
                Box(market, "Pfosten " + side, new Vector3(1.4f * side, 1.15f, -5.6f),
                    new Vector3(0.12f, 2.3f, 0.12f), Materials.DarkWood);

                var brace = Box(market, "Strebe " + side, new Vector3(1.15f * side, 1.9f, -5.6f),
                                new Vector3(0.6f, 0.08f, 0.08f), Materials.DarkWood);

                brace.transform.localRotation = Quaternion.Euler(0f, 0f, 42f * side);
            }

            // A board across the front of the stand, so it has a counter and not an edge.
            Box(market, "Theke", new Vector3(0f, 1.04f, -6.05f), new Vector3(2.6f, 0.08f, 0.5f),
                Materials.Floorboards);

            Trader(root);
            Props(root);

            ItemFactory.SpawnOnGround(new ItemKey("log", "spruce"), new Vector3(-2.6f, 0.4f, -7.5f), root);
            ItemFactory.SpawnOnGround(new ItemKey("log", "pine"), new Vector3(-2.0f, 0.4f, -8.2f), root);
            ItemFactory.SpawnOnGround(new ItemKey("log", "beech"), new Vector3(2.4f, 0.4f, -7.8f), root);
        }

        /// <summary>
        /// The yard: a stack of logs waiting to be cut, a fence along the road, a bench, a
        /// barrel of rain water. None of it does anything, all of it says somebody works here.
        /// </summary>
        static void Props(Transform root)
        {
            var yard = new GameObject("Hof").transform;
            yard.SetParent(root, false);

            // A stack of logs, three rows, each row set back a little.
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 4 - row; i++)
                {
                    float x = -5.4f + row * 0.22f + i * 0.46f;
                    float y = 0.22f + row * 0.4f;

                    var log = Meshes.Shape(yard, "Stapel " + row + " " + i, Meshes.Trunk(0.88f),
                                           new Vector3(x, y, -4.2f), new Vector3(0.44f, 2.4f, 0.44f),
                                           Materials.Bark);

                    log.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                }

            Box(yard, "Stapelpfosten links", new Vector3(-5.7f, 0.6f, -4.2f),
                new Vector3(0.1f, 1.2f, 0.1f), Materials.DarkWood);

            Box(yard, "Stapelpfosten rechts", new Vector3(-3.6f, 0.6f, -4.2f),
                new Vector3(0.1f, 1.2f, 0.1f), Materials.DarkWood);

            // A fence along the road, with a gap where the drive runs through.
            for (int i = -9; i <= 9; i++)
            {
                if (Mathf.Abs(i) < 3) continue;

                Box(yard, "Zaunpfahl " + i, new Vector3(i * 1.2f, 0.5f, -9.5f),
                    new Vector3(0.1f, 1.0f, 0.1f), Materials.DarkWood);
            }

            foreach (var side in new[] { -1f, 1f })
                foreach (var up in new[] { 0.4f, 0.8f })
                {
                    Box(yard, "Zaunlatte " + side + " " + up, new Vector3(side * 7.2f, up, -9.5f),
                        new Vector3(7.2f, 0.08f, 0.05f), Materials.Planks);
                }

            // A bench by the door, where you sit when the dust settles.
            Box(yard, "Bank", new Vector3(-2.6f, 0.44f, -3.4f), new Vector3(1.6f, 0.08f, 0.4f),
                Materials.Floorboards);

            foreach (var side in new[] { -1f, 1f })
                Box(yard, "Bankbein " + side, new Vector3(-2.6f + side * 0.6f, 0.2f, -3.4f),
                    new Vector3(0.1f, 0.4f, 0.36f), Materials.DarkWood);

            // A rain barrel under the downpipe.
            Cylinder(yard, "Regentonne", new Vector3(3.1f, 0.4f, -3.2f), new Vector3(0.7f, 0.4f, 0.7f),
                     Materials.Planks);

            Cylinder(yard, "Tonnenreif", new Vector3(3.1f, 0.62f, -3.2f), new Vector3(0.74f, 0.03f, 0.74f),
                     Materials.Metal);

            // A sawhorse with a board over it, left out overnight.
            foreach (var side in new[] { -1f, 1f })
            {
                Box(yard, "Bock " + side, new Vector3(2.0f + side * 0.5f, 0.3f, -6.8f),
                    new Vector3(0.1f, 0.6f, 0.5f), Materials.Wood);
            }

            Box(yard, "Brett auf dem Bock", new Vector3(2.0f, 0.64f, -6.8f),
                new Vector3(1.8f, 0.05f, 0.3f), Materials.Floorboards);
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

            // A rubber bumper along the edge, where a lorry backs up to it.
            Box(ramp, "Edge", new Vector3(4.6f, 0.86f, -5.08f), new Vector3(2.4f, 0.16f, 0.1f),
                Materials.Flat("puffer", new Color(0.16f, 0.16f, 0.17f)));

            foreach (var side in new[] { -1f, 1f })
            {
                Box(ramp, "Post " + side, new Vector3(4.6f + side * 1.1f, 1.45f, -4.2f),
                    new Vector3(0.12f, 1.1f, 0.12f), Materials.DarkWood);

                var brace = Box(ramp, "Kopfband " + side, new Vector3(4.6f + side * 0.86f, 1.88f, -4.2f),
                                new Vector3(0.56f, 0.08f, 0.08f), Materials.DarkWood);

                brace.transform.localRotation = Quaternion.Euler(0f, 0f, 40f * side);
            }

            // A sheet roof on a slope, so the rain runs off the front and not onto the crates.
            var roof = Box(ramp, "Roof", new Vector3(4.6f, 2.08f, -4.3f), new Vector3(2.9f, 0.08f, 2.3f),
                           Materials.Sheet);
            roof.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);

            Box(ramp, "Pfette", new Vector3(4.6f, 1.98f, -4.2f), new Vector3(2.6f, 0.12f, 0.12f),
                Materials.DarkWood);

            // Pallets on the deck, which is what the goods actually stand on.
            for (int i = 0; i < 2; i++)
            {
                Box(ramp, "Palette " + i, new Vector3(4.0f + i * 1.2f, 0.96f, -4.2f),
                    new Vector3(1.0f, 0.1f, 1.0f), Materials.Planks);
            }

            var spot = Box(ramp, "Spot", new Vector3(4.6f, 1.04f, -4.2f), new Vector3(2.2f, 0.06f, 1.6f),
                           Materials.Floorboards);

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

            // The wind has to be there before the first tree, or the first tree stands still.
            if (Wind.Instance == null) forest.gameObject.AddComponent<Wind>();
            Wind.Clear();

            var runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Company == null) return;

            // The wood is laid out in the core, out of the seed, so every machine in the
            // game agrees about where it stands. Here it only gets built.
            var stands = runtime.Company.Forest.Stands;

            for (int s = 0; s < stands.Count; s++)
            {
                var stand = stands[s];
                if (stand.Woods.Count == 0) continue;

                int planted = 0;
                for (int tries = 0; tries < stand.Trees * 6 && planted < stand.Trees; tries++)
                {
                    float angle = Random.Range(0f, Mathf.PI * 2f);
                    float away = stand.Radius * Mathf.Sqrt(Random.value);

                    var at = new Vector3(stand.X + Mathf.Cos(angle) * away, 0f,
                                         stand.Z + Mathf.Sin(angle) * away);

                    // The lane south of the yard stays clear, that is where the deliveries go.
                    if (at.z < 0f && Mathf.Abs(at.x) < 6f && at.z > -12f) continue;

                    string wood = stand.Woods[planted % stand.Woods.Count];
                    var tree = Tree(forest, at, Random.Range(4.5f, 7.5f), wood, stand.SectorId,
                                    stand.Id);

                    MakeFellable(tree);
                    planted++;
                }

                Landing(forest, stand);
            }

            Undergrowth(forest);
        }

        /// <summary>
        /// The collection point in a patch of wood, if the firm has built one there. A frame
        /// of beams with a floor, a post with a sign, and the harvester beside it once it is
        /// bought. A belt may start here.
        /// </summary>
        static void Landing(Transform forest, Core.World.Stand stand)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Company == null) return;

            var landing = runtime.Company.Landings.Of(stand.Id);
            if (landing == null) return;

            var at = new Vector3(stand.X, 0f, stand.Z);

            var place = new GameObject("Sammelplatz " + stand.Id).transform;
            place.SetParent(forest, false);
            place.localPosition = at;

            Box(place, "Boden", new Vector3(0f, 0.08f, 0f), new Vector3(2.2f, 0.16f, 1.6f),
                Materials.Floorboards);

            foreach (var side in new[] { -1f, 1f })
            {
                Box(place, "Bord " + side, new Vector3(side * 1.05f, 0.34f, 0f),
                    new Vector3(0.1f, 0.4f, 1.6f), Materials.Planks);
            }

            Box(place, "Rueckwand", new Vector3(0f, 0.34f, 0.75f), new Vector3(2.2f, 0.4f, 0.1f),
                Materials.Planks);

            var post = Box(place, "Pfosten", new Vector3(-1.2f, 0.8f, -0.8f),
                           new Vector3(0.12f, 1.6f, 0.12f), Materials.DarkWood);

            Box(post.transform, "Schild", new Vector3(0f, 0.4f, 0f), new Vector3(3.6f, 0.2f, 1.4f),
                Materials.Sheet);

            var spot = Box(place, "Platz", new Vector3(0f, 0.2f, 0f), new Vector3(2.0f, 0.1f, 1.4f),
                           Materials.Floorboards);

            var thing = spot.AddComponent<ForestLanding>();
            thing.StandId = stand.Id;

            if (!landing.Harvester) return;

            // The harvester: a tracked machine with an arm, parked next to the landing.
            var machine = new GameObject("Harvester").transform;
            machine.SetParent(place, false);
            machine.localPosition = new Vector3(2.6f, 0f, 0.4f);
            machine.localRotation = Quaternion.Euler(0f, -35f, 0f);

            Box(machine, "Kette links", new Vector3(-0.6f, 0.3f, 0f), new Vector3(0.4f, 0.6f, 2.6f),
                Materials.Flat("kette", new Color(0.18f, 0.18f, 0.19f)));

            Box(machine, "Kette rechts", new Vector3(0.6f, 0.3f, 0f), new Vector3(0.4f, 0.6f, 2.6f),
                Materials.Flat("kette", new Color(0.18f, 0.18f, 0.19f)));

            Box(machine, "Rumpf", new Vector3(0f, 0.9f, -0.2f), new Vector3(1.5f, 0.8f, 2.2f),
                Materials.Flat("harvester", new Color(0.78f, 0.5f, 0.14f)));

            Box(machine, "Kabine", new Vector3(0f, 1.6f, -0.7f), new Vector3(1.1f, 0.8f, 1.0f),
                Materials.Glass);

            var arm = Box(machine, "Ausleger", new Vector3(0f, 1.5f, 1.2f), new Vector3(0.25f, 0.25f, 2.6f),
                          Materials.Flat("harvester", new Color(0.78f, 0.5f, 0.14f)));
            arm.transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);

            Box(arm.transform, "Kopf", new Vector3(0f, 0f, 0.56f), new Vector3(2.4f, 2.4f, 0.3f),
                Materials.Metal);
        }

        /// <summary>
        /// What grows between the trees: bushes, stumps left from an earlier felling, and a
        /// band of trees far out so the meadow ends in a wood and not in nothing.
        /// </summary>
        static void Undergrowth(Transform forest)
        {
            var low = new GameObject("Unterholz").transform;
            low.SetParent(forest, false);

            for (int i = 0; i < 70; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float distance = Random.Range(11f, 40f);

                var at = new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
                if (at.z < 0f && Mathf.Abs(at.x) < 7f && at.z > -13f) continue;

                float wide = Random.Range(0.8f, 1.8f);

                var bush = Meshes.Shape(low, "Busch", Meshes.Lump(200 + i, 0.3f),
                                        at + new Vector3(0f, wide * 0.3f, 0f),
                                        new Vector3(wide, wide * 0.7f, wide),
                                        i % 3 == 0 ? Materials.Needles : Materials.Leaves);

                Object.Destroy(bush.GetComponent<Collider>());
            }

            for (int i = 0; i < 14; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float distance = Random.Range(13f, 34f);

                Meshes.Shape(low, "Stumpf",
                             Meshes.Trunk(0.9f),
                             new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance),
                             new Vector3(0.5f, 0.4f, 0.5f), Materials.Bark);
            }

            // The far wood: a ring of trees out where nobody walks. Two boxes each, a trunk and
            // a crown, because a ring of crowns floating over the meadow was the one thing
            // everybody saw. Not fellable, and no colliders: it is scenery.
            for (int i = 0; i < 80; i++)
            {
                float angle = i / 80f * Mathf.PI * 2f + Random.Range(-0.03f, 0.03f);
                float distance = Random.Range(52f, 64f);
                float tall = Random.Range(5f, 9f);
                bool fir = i % 2 == 0;

                var at = new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
                int shade = (i * 7) % Materials.Shades;

                var trunk = Meshes.Shape(low, "Fernstamm", Meshes.Trunk(0.5f), at,
                                         new Vector3(0.5f, tall * 0.75f, 0.5f),
                                         Materials.BarkOf(shade));

                Object.Destroy(trunk.GetComponent<Collider>());

                var crown = fir
                    ? Meshes.Shape(low, "Fernwald", Meshes.Cone(),
                                   at + new Vector3(0f, tall * 0.62f, 0f),
                                   new Vector3(tall * 0.62f, tall * 0.8f, tall * 0.62f),
                                   Materials.Foliage(true, shade + 2))
                    : Meshes.Shape(low, "Fernwald", Meshes.Lump(300 + i, 0.22f),
                                   at + new Vector3(0f, tall * 0.78f, 0f),
                                   new Vector3(tall * 0.8f, tall * 0.7f, tall * 0.8f),
                                   Materials.Foliage(false, shade));

                Object.Destroy(crown.GetComponent<Collider>());
            }
        }

        /// <summary>
        /// One tree, trunk and crown, without the axe part. A sapling is the same thing at a
        /// smaller scale, which is why this stands on its own.
        /// </summary>
        public static Transform Tree(Transform forest, Vector3 at, float height, string woodId,
                                     string sectorId = null, string standId = null)
        {
            var tree = new GameObject("Baum").transform;
            tree.SetParent(forest, false);
            tree.localPosition = at;

            // A trunk that is thinner at the top, bark on it, and a crown of lumps instead of
            // one ball: that is the difference between a tree and a lollipop. Every tree draws
            // its own numbers, so no two stand alike in a row.
            float thick = Random.Range(0.3f, 0.58f);
            bool needles = woodId == "spruce" || woodId == "pine";

            int shade = Random.Range(0, Materials.Shades);

            Meshes.Shape(tree, "Stamm", Meshes.Trunk(Random.Range(0.46f, 0.66f)), Vector3.zero,
                         new Vector3(thick, height, thick), Materials.BarkOf(shade));

            var leaf = Materials.Foliage(needles, shade + (needles ? 2 : 0));
            var bark = Materials.BarkOf(shade);

            if (needles)
            {
                // A fir: skirts of branches, each one narrower than the one below, which is the
                // whole shape of a conifer and nothing a ball can do. How many, and how steep,
                // is what tells one fir from the next.
                int skirts = Random.Range(3, 6);
                float spread = Random.Range(2.3f, 3.4f);
                float step = Random.Range(0.16f, 0.24f);
                float lose = Random.Range(0.16f, 0.26f);

                for (int i = 0; i < skirts; i++)
                {
                    float up = height * (0.3f + i * step);
                    float wide = spread * (1f - i * lose);
                    float tall = height * Random.Range(0.26f, 0.36f);

                    Meshes.Shape(tree, "Krone " + i, Meshes.Cone(),
                                 new Vector3(0f, up, 0f),
                                 new Vector3(wide, tall, wide), leaf);
                }
            }
            else
            {
                int lumps = Random.Range(2, 5);
                float size = Random.Range(1.9f, 3.4f);

                for (int i = 0; i < lumps; i++)
                {
                    float wide = size * Random.Range(0.8f, 1.2f);

                    Meshes.Shape(tree, "Krone " + i, Meshes.Lump(_treeNumber * 7 + i * 13 + shade),
                                 new Vector3(Random.Range(-0.9f, 0.9f),
                                             height + Random.Range(-0.4f, 1.1f),
                                             Random.Range(-0.9f, 0.9f)),
                                 new Vector3(wide, wide * Random.Range(0.62f, 1.05f), wide), leaf);
                }

                // Branches, so the crown has something to sit on. Two or three, at their own
                // angles: a pair at the same height on both sides looks like a mast.
                int arms = Random.Range(2, 4);

                for (int i = 0; i < arms; i++)
                {
                    float turn = Random.Range(0f, 360f);
                    float up = height * Random.Range(0.52f, 0.84f);

                    var branch = Meshes.Shape(tree, "Ast " + i, Meshes.Trunk(0.4f),
                                              new Vector3(0f, up, 0f),
                                              new Vector3(thick * Random.Range(0.3f, 0.5f),
                                                          Random.Range(1.1f, 1.9f),
                                                          thick * Random.Range(0.3f, 0.5f)),
                                              bark);

                    branch.transform.localRotation = Quaternion.Euler(0f, turn, Random.Range(32f, 64f));
                }
            }

            // Nothing in a wood stands perfectly straight, and some lean more than others.
            float lean = Random.value < 0.25f ? 7f : 3f;
            tree.localRotation = Quaternion.Euler(Random.Range(-lean, lean), Random.Range(0f, 360f),
                                                  Random.Range(-lean, lean));

            Wind.Take(tree, height);

            var mark = tree.gameObject.AddComponent<TreeShape>();
            mark.Height = height;
            mark.WoodId = woodId;
            if (!string.IsNullOrEmpty(sectorId)) mark.SectorId = sectorId;
            if (!string.IsNullOrEmpty(standId)) mark.StandId = standId;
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

            // How often the texture repeats is the thing's own business, and it travels on the
            // renderer so every surface can share one material.
            Materials.Tile(go, size);
            return go;
        }
    }
}
