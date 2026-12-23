using System.Collections.Generic;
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
            _bulbs.Clear();

            Ground(root);
            Mountains(root);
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
            factory.Reserve(-2.2f, 2.5f, 1.6f, 1.2f);   // Durchgang zur Scheune, auch vorher
            factory.Reserve(4.4f, -5.85f, 3.0f, 1.5f);  // Verkaufsstand
            factory.Reserve(4.6f, -4.2f, 2.4f, 1.8f);   // Rampe, auch vorher
            factory.Reserve(-4.8f, -6.4f, 1.6f, 1.4f);  // Händler
            factory.Reserve(-4.5f, -4.2f, 1.5f, 3.0f);  // Holzstapel
            factory.Reserve(-2.6f, -4.9f, 1.0f, 2.1f);  // Platz der dritten Bank, auch vorher
            factory.Reserve(1.2f, -2.6f, 1.0f, 0.5f);   // Schleifstein
            factory.Reserve(2.4f, -2.85f, 1.4f, 0.5f);  // Lagerregale, auch vorher
            factory.Reserve(2.75f, 2.6f, 0.7f, 0.7f);   // Tonne
            factory.Reserve(-2.85f, -2.75f, 0.6f, 0.6f); // Besen in der Ecke
        }

        static void Ground(Transform root)
        {
            // The meadow reaches past the mountains, so there is ground under the range and
            // none of it ends in mid air.
            var meadow = Box(root, "Boden", new Vector3(0f, -0.15f, 0f), new Vector3(300f, 0.2f, 300f),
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

        /// <summary>How far out the world is walled off.</summary>
        public const float WorldEdge = 112f;

        /// <summary>
        /// The range around the valley. It closes the world off with something to look at
        /// instead of a drop into nothing, and it is built out of the same cones as a fir:
        /// a tall one for the peak, two lower ones leaning on it, and snow where nothing
        /// grows any more.
        ///
        /// Behind the last ridge stands a wall nobody sees. The mountains themselves are too
        /// steep to walk up, but a workshop full of conveyors is a workshop where somebody
        /// will try, and falling out of the world is worse than bumping into air.
        /// </summary>
        static void Mountains(Transform root)
        {
            var range = new GameObject("Bergkette").transform;
            range.SetParent(root, false);

            const int peaks = 58;

            for (int i = 0; i < peaks; i++)
            {
                float turn = (i + Random.Range(-0.3f, 0.3f)) / peaks * Mathf.PI * 2f;
                float away = Random.Range(86f, 104f);
                float high = Random.Range(28f, 62f);

                // Steeper than a player can walk up, which is what keeps the valley a valley.
                float wide = high * Random.Range(0.62f, 0.82f);

                var at = new Vector3(Mathf.Cos(turn) * away, 0f, Mathf.Sin(turn) * away);

                // What is seen is broken rock, what is bumped into stays a plain cone.
                var rock = Meshes.Shape(range, "Berg " + i, Meshes.Crag(i % 9),
                                        at - new Vector3(0f, 2f, 0f),
                                        new Vector3(wide * 1.1f, high, wide * 1.1f), Materials.Rock);

                rock.GetComponent<MeshRenderer>().sharedMaterials = high < 44f
                    ? new[] { Materials.Rock, Materials.Rock }
                    : new[] { Materials.Rock, Materials.Snow };

                var solid = rock.AddComponent<MeshCollider>();
                solid.sharedMesh = Meshes.Trunk(0.06f, 7);

                // Two shoulders, so the range is a range and not a row of tents. They are as
                // solid as the peak: a shoulder you can walk into is a hole in the wall.
                for (int s = 0; s < 2; s++)
                {
                    float lean = Random.Range(0.3f, 0.55f);
                    float side = Random.Range(0f, Mathf.PI * 2f);

                    var shoulder = Meshes.Shape(range, "Schulter " + i + " " + s,
                                 Meshes.Crag((i + s * 4) % 9),
                                 at + new Vector3(Mathf.Cos(side) * wide * 0.4f, -2f,
                                                  Mathf.Sin(side) * wide * 0.4f),
                                 new Vector3(wide * 0.8f, high * lean, wide * 0.8f), Materials.Rock);

                    shoulder.GetComponent<MeshRenderer>().sharedMaterials =
                        new[] { Materials.Rock, Materials.Rock };

                    shoulder.AddComponent<MeshCollider>().sharedMesh = Meshes.Trunk(0.1f, 6);
                }
            }

            Edge(range);
        }

        /// <summary>
        /// The wall at the end of the world. Collider only, no picture: whoever gets up there
        /// has earned the view and still does not get to leave.
        /// </summary>
        static void Edge(Transform range)
        {
            const int pieces = 40;
            const float high = 200f;

            float width = 2f * Mathf.PI * WorldEdge / pieces * 1.1f;

            for (int i = 0; i < pieces; i++)
            {
                float turn = i / (float)pieces * Mathf.PI * 2f;
                var at = new Vector3(Mathf.Cos(turn) * WorldEdge, high / 2f - 10f,
                                     Mathf.Sin(turn) * WorldEdge);

                var piece = new GameObject("Weltrand " + i);
                piece.transform.SetParent(range, false);
                piece.transform.localPosition = at;
                piece.transform.localRotation = Quaternion.LookRotation(new Vector3(at.x, 0f, at.z));

                var wall = piece.AddComponent<BoxCollider>();
                wall.size = new Vector3(width, high, 1f);
            }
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
                Box(root, "Sims " + (side > 0 ? East_ : West_), new Vector3(out1 * side, 1.14f, 0f),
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
            light.intensity = 0.9f;
            light.range = 6f;
            light.shadows = LightShadows.None;

            Meshes.Shape(lamp.transform, "Schirm", Meshes.Trunk(0.28f, 18), Vector3.zero,
                         new Vector3(0.34f, 0.16f, 0.34f), Materials.Enamel);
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

                Bulb(lamp.transform);
                Shine(lamp, 0.45f, i == 0 ? LightShadows.Soft : LightShadows.None);
            }
        }

        /// <summary>
        /// One lamp the way they hang in a workshop: a cable from the ceiling, an enamelled
        /// shade and the light coming out from under it. The point the light sits on is a
        /// little below the shade, so the shade itself is not what gets lit most.
        /// </summary>
        static void Shine(GameObject lamp, float cable, LightShadows shadows)
        {
            var under = new GameObject("Schein");
            under.transform.SetParent(lamp.transform, false);
            under.transform.localPosition = new Vector3(0f, -0.12f, 0f);

            var light = under.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.91f, 0.76f);
            light.intensity = 1.15f;
            light.range = 10f;

            // A wired workshop has dozens of these. Shadows from one of them in the garage and
            // none anywhere else, or the big halls would cost more to light than to build.
            light.shadows = shadows;

            Meshes.Shape(lamp.transform, "Schirm", Meshes.Trunk(0.28f, 18), Vector3.zero,
                         new Vector3(0.46f, 0.2f, 0.46f), Materials.Enamel);

            Meshes.Shape(lamp.transform, "Birne", Meshes.Trunk(0.6f, 18), new Vector3(0f, -0.03f, 0f),
                         new Vector3(0.36f, 0.04f, 0.36f), Materials.Glow);

            if (cable > 0.2f)
                Meshes.Shape(lamp.transform, "Kabel", Meshes.Trunk(1f, 6), new Vector3(0f, 0.19f, 0f),
                             new Vector3(0.025f, cable - 0.19f, 0.025f), Materials.Rubber);
        }

        static void Interior(Transform root)
        {
            // Both of these are an empty transform with the station on it and the real thing
            // built underneath. A block with a texture on it is a block.
            var bench = new GameObject("Werkbank");
            bench.transform.SetParent(root, false);
            bench.transform.localPosition = new Vector3(0f, 0f, 2.4f);

            Station(bench, "bench", "station.bench", root, new Vector3(0f, 0.5f, 1.5f));
            Bench(bench.transform);

            var horse = new GameObject("Saegebock");
            horse.transform.SetParent(root, false);
            horse.transform.localPosition = new Vector3(2.3f, 0f, 2.2f);

            var sawing = Station(horse, "sawhorse", "station.sawhorse", root, new Vector3(1.6f, 0.5f, 1.4f));
            sawing.Move = HandStation.Motion.Pull;
            Sawhorse(horse.transform, sawing);

            Bank(root, "lathe", "Drechselbank", new Vector3(-2.2f, 0.4f, 0f));

            var board = Box(root, "Werkzeugkatalog", new Vector3(-2.94f, 1.85f, -0.1f),
                            new Vector3(0.1f, 0.9f, 1.0f), Materials.Planks);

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
        }

        /// <summary>
        /// The workbench. A beech top on a frame of legs and aprons, a shelf of offcuts
        /// underneath, a drawer, and a vise at the left end. The top is its own slab, because
        /// the one thing you see of a bench is the wood you work on.
        /// </summary>
        static void Bench(Transform bench)
        {
            Box(bench, "Platte", new Vector3(0f, 0.85f, 0f), new Vector3(2.4f, 0.1f, 0.8f),
                Materials.Worktop);

            // The edge of the top, end grain, a shade darker than the face.
            foreach (var sz in new[] { -1f, 1f })
            {
                Box(bench, "Kante " + sz, new Vector3(0f, 0.85f, sz * 0.41f),
                    new Vector3(2.4f, 0.1f, 0.03f), Materials.DarkWood);
            }

            foreach (var sx in new[] { -1f, 1f })
            {
                foreach (var sz in new[] { -1f, 1f })
                {
                    Box(bench, "Bankbein", new Vector3(sx * 1.08f, 0.4f, sz * 0.3f),
                        new Vector3(0.12f, 0.8f, 0.12f), Materials.DarkWood);
                }

                // The apron across each end, which is what keeps a bench from racking.
                Box(bench, "Zarge " + sx, new Vector3(sx * 1.08f, 0.66f, 0f),
                    new Vector3(0.1f, 0.16f, 0.6f), Materials.DarkWood);
            }

            Box(bench, "Bankzarge", new Vector3(0f, 0.66f, -0.3f), new Vector3(2.1f, 0.16f, 0.08f),
                Materials.DarkWood);

            // A shelf under the bench with what a shelf under a bench holds: offcuts.
            Box(bench, "Ablage", new Vector3(0f, 0.2f, 0f), new Vector3(2.0f, 0.05f, 0.56f),
                Materials.Planks);

            for (int i = 0; i < 3; i++)
            {
                Box(bench, "Abschnitt " + i, new Vector3(-0.6f + i * 0.5f, 0.27f, -0.05f + i * 0.08f),
                    new Vector3(0.7f, 0.08f, 0.14f), i == 1 ? Materials.Wood : Materials.Floorboards)
                    .transform.localRotation = Quaternion.Euler(0f, 6f * i - 6f, 0f);
            }

            Box(bench, "Schublade", new Vector3(0.5f, 0.68f, -0.35f), new Vector3(0.8f, 0.2f, 0.06f),
                Materials.Planks);

            Box(bench, "Griff", new Vector3(0.5f, 0.68f, -0.4f), new Vector3(0.3f, 0.04f, 0.05f),
                Materials.Metal);

            // The vise at the end of the bench: a jaw, the screw through it, and a handle.
            Box(bench, "Schraubstock", new Vector3(-1.1f, 0.74f, -0.2f),
                new Vector3(0.3f, 0.22f, 0.26f), Materials.Metal);

            Cylinder(bench, "Spindel", new Vector3(-1.32f, 0.74f, -0.2f),
                     new Vector3(0.05f, 0.12f, 0.05f), Materials.Metal)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            Cylinder(bench, "Kurbel", new Vector3(-1.44f, 0.74f, -0.2f),
                     new Vector3(0.04f, 0.16f, 0.04f), Materials.DarkWood);

            Solid(bench, "Bankkoerper", new Vector3(0f, 0.45f, 0f), new Vector3(2.4f, 0.9f, 0.8f));
        }

        /// <summary>
        /// The sawhorse. Four splayed legs, a beam across them, a piece of wood waiting on it
        /// and a saw lying in the cut. The saw is what moves while somebody works.
        /// </summary>
        static void Sawhorse(Transform horse, HandStation station)
        {
            foreach (var sx in new[] { -1f, 1f })
            {
                foreach (var sz in new[] { -1f, 1f })
                {
                    var leg = Box(horse, "Bockbein " + sx + " " + sz,
                                  new Vector3(sx * 0.42f, 0.33f, sz * 0.26f),
                                  new Vector3(0.08f, 0.72f, 0.08f), Materials.Wood);

                    // Splayed both ways, which is the whole reason a sawhorse stands up.
                    leg.transform.localRotation = Quaternion.Euler(-sz * 11f, 0f, sx * 13f);
                }

                Box(horse, "Bockstrebe " + sx, new Vector3(sx * 0.46f, 0.26f, 0f),
                    new Vector3(0.06f, 0.06f, 0.66f), Materials.Wood);
            }

            Box(horse, "Bockbalken", new Vector3(0f, 0.7f, 0f), new Vector3(1.25f, 0.11f, 0.13f),
                Materials.Wood);

            // The piece waiting to be cut, lying along the beam with its end over the edge.
            var piece = Meshes.Shape(horse, "Kantholz", Meshes.Trunk(0.94f),
                                     new Vector3(0.18f, 0.78f, 0f), new Vector3(0.24f, 1.3f, 0.24f),
                                     Materials.BarkOf(2));

            piece.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            var saw = new GameObject("Saege").transform;
            saw.SetParent(horse, false);
            saw.localPosition = new Vector3(-0.3f, 0.95f, 0f);

            var blade = Box(saw, "Blatt", new Vector3(0f, 0f, 0f), new Vector3(0.02f, 0.2f, 0.62f),
                            Materials.Metal);

            Object.Destroy(blade.GetComponent<Collider>());

            var grip = Box(saw, "Griff", new Vector3(0f, 0.04f, -0.38f), new Vector3(0.04f, 0.16f, 0.16f),
                           Materials.DarkWood);

            Object.Destroy(grip.GetComponent<Collider>());

            saw.localRotation = Quaternion.Euler(0f, 0f, 7f);

            var motion = horse.gameObject.AddComponent<SawhorseView>();
            motion.Station = station;
            motion.Saw = saw;

            Solid(horse, "Bockkoerper", new Vector3(0f, 0.4f, 0f), new Vector3(1.2f, 0.8f, 0.6f));
        }

        /// <summary>
        /// A box that stops you and is never seen. Things built out of thin parts need one, or
        /// the player walks into the middle of them and stands in the furniture.
        /// </summary>
        static void Solid(Transform parent, string name, Vector3 at, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.AddComponent<BoxCollider>().size = size;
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
                Panel(root, side > 0f ? East_ : West_, true, half * side, -3.15f, 3.15f);
            }

            // The north wall takes the board and the rail in one piece. The south wall has the
            // door in it, so both stop either side of it: at knee height they were a hurdle.
            Panel(root, North_, false, half, -3.15f, 3.15f);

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

        const string East_ = "Ost";
        const string West_ = "West";
        const string North_ = "Nord";

        /// <summary>
        /// Boards and rail along one stretch of wall. Named after the side, so whoever knocks
        /// a doorway through can take them down and put back what is left of them.
        /// </summary>
        static void Panel(Transform root, string side, bool alongZ, float across, float from, float to)
        {
            float run = to - from;
            float middle = (from + to) / 2f;
            if (run < 0.05f) return;

            Box(root, "Sockel " + side,
                alongZ ? new Vector3(across, 0.45f, middle) : new Vector3(middle, 0.45f, across),
                alongZ ? new Vector3(0.06f, 0.9f, run) : new Vector3(run, 0.9f, 0.06f), Materials.Planks);

            Box(root, "Leiste " + side,
                alongZ ? new Vector3(across, 0.93f, middle) : new Vector3(middle, 0.93f, across),
                alongZ ? new Vector3(0.1f, 0.06f, run) : new Vector3(run, 0.06f, 0.1f), Materials.DarkWood);
        }

        /// <summary>
        /// Clears a doorway in one side of the garage: the boards inside stop either side of
        /// it, and the cladding outside goes altogether, because there is a room there now.
        /// Without this the wall had an opening and a bar across it at hip height.
        /// </summary>
        static void Unpanel(Transform root, string side, bool alongZ, float across, float middle, float door)
        {
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                string name = root.GetChild(i).name;
                if (name == "Sockel " + side || name == "Leiste " + side ||
                    name == "Schalung " + side || name == "Sims " + side)
                    Object.DestroyImmediate(root.GetChild(i).gameObject);
            }

            Panel(root, side, alongZ, across, -3.15f, middle - door / 2f);
            Panel(root, side, alongZ, across, middle + door / 2f, 3.15f);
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

        /// <summary>The third one, out in the yard, for a crew that no longer fits at two.</summary>
        public const string ThirdBench = "third_lathe";

        /// <summary>The purchase that opens the north wall and puts the barn behind it.</summary>
        public const string BarnRoom = "barn";

        /// <summary>The purchase that puts shelves on the south wall.</summary>
        public const string Shelves = "shelves";

        /// <summary>
        /// Where the way into the barn goes through the north wall. West of the workbench,
        /// because a doorway in the middle of that wall was a doorway behind a bench.
        /// </summary>
        public const float BarnDoor = -2.2f;
        public const float BarnDoorWide = 1.6f;

        /// <summary>The barn, as a place to stand things: middle, width and depth.</summary>
        public static readonly Vector4 Barn = new Vector4(0f, 5.8f, 6.2f, 5.0f);

        /// <summary>The purchase that breaks through the east wall and puts the annex there.</summary>
        public const string Annex = "annex";

        /// <summary>The purchase that puts the hall in the corner behind annex and barn.</summary>
        public const string BigHall = "big_hall";

        /// <summary>The purchase that breaks through the west wall and puts the second hall there.</summary>
        public const string HallTwo = "hall_two";
        public const string HallThree = "hall_three";

        /// <summary>The purchase that wires every room for light instead of one lamp each.</summary>
        public const string HallLights = "hall_lights";

        /// <summary>
        /// The three purchases that turn grass into ground somebody can build on. Paving comes
        /// first because it is the yard itself, the other two are land next to it.
        /// </summary>
        public const string YardPaved = "yard_paved";
        public const string GroundNorth = "ground_north";
        public const string GroundEast = "ground_east";

        /// <summary>The second hall, mirrored onto the annex so the opening lines up.</summary>
        public static readonly Vector4 HallTwoArea = new Vector4(-9.3f, 0f, 12.0f, 6.2f);

        /// <summary>
        /// The third hall, north of everything. Sixteen by ten, which is what the works still
        /// needed to hold the sixty to eighty machines the design asks for: with this one the
        /// floor inside is three hundred and eighty square metres.
        /// </summary>
        public static readonly Vector4 HallThreeArea = new Vector4(0f, 14.4f, 16.0f, 10.0f);

        /// <summary>
        /// The mezzanine over the third hall: how high its floor lies, how tall the hall has to
        /// stand to carry it, and what the deck is called in the world. Two metres nine is head
        /// room enough underneath, and the same again above it.
        /// </summary>
        public const float DeckTop = 2.9f;
        public const float SteelHeight = 5.8f;
        public const string DeckNode = "Zwischenboden";

        /// <summary>
        /// The deck itself, the hole the stair comes up through, and the flight. All of them in
        /// the coordinates of the works, because that is what the walking grid speaks.
        /// </summary>
        public static readonly Vector4 DeckArea = new Vector4(0f, 15.9f, 16.0f, 7.0f);
        public static readonly Vector4 WellArea = new Vector4(-7f, 14.9f, 2.0f, 5.0f);
        public static readonly Vector4 StairArea = new Vector4(-7f, 14.9f, 1.6f, 4.6f);

        /// <summary>How high above the floor a level lies. Nothing else in the world knows.</summary>
        public static float LevelHeight(int level) =>
            level == Core.Simulation.Walk.Deck ? DeckTop : 0f;

        /// <summary>The purchase that puts the sawmill into the corner behind the works.</summary>
        public const string Sawmill = "sawmill";

        /// <summary>
        /// The sawmill. The only room that is not knocked through a wall: it stands by itself
        /// in the corner between the third hall and the east ground, nine metres by nine, and
        /// five to the ceiling, because a frame saw is taller than anything that ever stood in
        /// the works. A roofed way joins it to the hall, with a gate at each end wide enough to
        /// carry a log through.
        /// </summary>
        public static readonly Vector4 MillArea = new Vector4(14.0f, 18.8f, 9.0f, 9.2f);
        public static readonly Vector4 MillWay = new Vector4(8.75f, 16.8f, 1.5f, 4.0f);
        public const float MillHeight = 5.0f;

        /// <summary>The three pieces of ground, as places to stand things.</summary>
        public static readonly Vector4 YardWide = new Vector4(0f, -5.5f, 15.0f, 5.0f);
        public static readonly Vector4 GroundN = new Vector4(0f, 12.5f, 22.0f, 8.0f);
        public static readonly Vector4 GroundE = new Vector4(14.5f, 3.0f, 8.0f, 22.0f);

        /// <summary>
        /// One rectangle of floor the firm owns, and what has to be bought for it. A room, or
        /// the way through a wall into the next one, which is a place in its own right: a
        /// machine may stand in a doorway, and a doorway without a room behind it is no good
        /// to anybody.
        /// </summary>
        public struct Place
        {
            /// <summary>The purchase that opens it, or empty for what the firm starts with.</summary>
            public string Needs;

            /// <summary>A second purchase it also waits for, for a way between two rooms.</summary>
            public string Also;

            /// <summary>Middle x, middle z, width, depth.</summary>
            public Vector4 Area;

            /// <summary>Whether this piece of floor is outside, where no roof and no lamp go.</summary>
            public bool Outside;
        }

        /// <summary>
        /// Every piece of floor in the works, in the order it is bought. One table, so the
        /// walls, the room a machine may stand in and the trees that may not grow there all
        /// read the same numbers.
        /// </summary>
        public static readonly Place[] Places =
        {
            new Place { Area = new Vector4(0f, 0f, 6.2f, 6.2f) },
            new Place { Area = new Vector4(0f, -5.5f, 7.6f, 4.6f), Outside = true },

            new Place { Needs = Annex, Area = new Vector4(6.3f, 0f, 6.0f, 6.2f) },
            new Place { Needs = Annex, Area = new Vector4(3.1f, -1.6f, 12.4f, 2.0f) },

            new Place { Needs = BarnRoom, Area = Barn },
            new Place { Needs = BarnRoom, Area = new Vector4(BarnDoor, 2.6f, BarnDoorWide, 11.4f) },

            new Place { Needs = BigHall, Area = new Vector4(6.3f, 6.4f, 6.0f, 6.0f) },
            new Place { Needs = BigHall, Area = new Vector4(6.3f, 3.15f, 2.0f, 12.5f) },
            new Place { Needs = BigHall, Also = BarnRoom, Area = new Vector4(3.1f, 5.8f, 12.4f, 2.0f) },

            new Place { Needs = HallTwo, Area = HallTwoArea },
            new Place { Needs = HallTwo, Area = new Vector4(-3.2f, 0f, 0.8f, 6.2f) },

            new Place { Needs = HallThree, Area = HallThreeArea },

            new Place { Needs = Sawmill, Area = MillArea },
            new Place { Needs = Sawmill, Also = HallThree, Area = MillWay },

            new Place { Needs = YardPaved, Area = YardWide, Outside = true },
            new Place { Needs = GroundNorth, Area = GroundN, Outside = true },
            new Place { Needs = GroundEast, Area = GroundE, Outside = true }
        };

        /// <summary>
        /// Whether a spot is out in the open, where a machine works slower and wears faster
        /// unless somebody puts a roof over it. Anything not on a bought piece of ground counts
        /// as outside too, because grass is as open as a yard.
        /// </summary>
        public static bool InTheOpen(float x, float z)
        {
            for (int i = 0; i < Places.Length; i++)
            {
                if (Places[i].Outside) continue;

                var area = Places[i].Area;
                if (x > area.x - area.z / 2f && x < area.x + area.z / 2f &&
                    z > area.y - area.w / 2f && z < area.y + area.w / 2f)
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Whether a spot lies on a piece of floor, bought or not. The wood asks this before
        /// it plants a tree, so a room the firm buys in twenty hours is not full of spruce.
        /// </summary>
        public static bool OnAPlace(float x, float z, float margin)
        {
            for (int i = 0; i < Places.Length; i++)
            {
                var area = Places[i].Area;

                if (x > area.x - area.z / 2f - margin && x < area.x + area.z / 2f + margin &&
                    z > area.y - area.w / 2f - margin && z < area.y + area.w / 2f + margin)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Every lamp built into the works. Light is a question the core asks about a spot, and
        /// this list answers it: a lamp that is built counts, one that is taken down again
        /// stops counting, and nothing else has to be kept in step.
        /// </summary>
        static readonly List<Transform> _bulbs = new List<Transform>();

        static void Bulb(Transform lamp)
        {
            if (lamp != null) _bulbs.Add(lamp);
        }

        /// <summary>How low and how high a wall has to reach to be in somebody's way.</summary>
        const float Shin = 0.4f;
        const float Shoulder = 1.2f;

        /// <summary>
        /// Shuts every cell a wall stands on, so the crew walk through the doorways instead of
        /// through the plaster. Walls are the boxes with wall in the name, and what decides is
        /// how high one reaches: the lintel over a doorway is a wall by name and a way through
        /// by height, so a doorway stays open without anybody listing the doorways.
        /// </summary>
        public static void BlockWalls(Core.Simulation.Walk walk)
        {
            var root = Bootstrap.WorldRoot;
            if (walk == null || root == null) return;

            var parts = root.GetComponentsInChildren<Transform>(true);

            for (int i = 0; i < parts.Length; i++)
            {
                var part = parts[i];
                string name = part.name;

                if (name.IndexOf("Wall", System.StringComparison.Ordinal) < 0 &&
                    name.IndexOf("Wand", System.StringComparison.Ordinal) < 0) continue;

                // The group a wall with windows hangs in has no box of its own.
                if (part.GetComponent<MeshFilter>() == null) continue;

                var size = part.lossyScale;
                var at = part.position;

                float bottom = at.y - size.y / 2f;
                float top = at.y + size.y / 2f;

                if (bottom > Shoulder || top < Shin) continue;

                walk.Block(at.x, at.z, size.x, size.z);
            }

            Decked(walk);
        }

        /// <summary>
        /// Lays the mezzanine into the walking grid, as long as one is standing in the world.
        /// Upstairs is air until this runs: the deck, the hole the stair comes up through, and
        /// the one cell where somebody can change floors.
        /// </summary>
        static void Decked(Core.Simulation.Walk walk)
        {
            var hall = Named(Bootstrap.WorldRoot, "Halle III");
            if (hall == null || Named(hall, DeckNode) == null) return;

            walk.Lay(DeckArea.x, DeckArea.y, DeckArea.z, DeckArea.w);
            walk.Block(WellArea.x, WellArea.y, WellArea.z, WellArea.w, Core.Simulation.Walk.Deck);

            // The top of the flight, where the stair meets the deck. Half a metre of it, which
            // is one cell, and the only cell in the works that joins the two floors.
            walk.Flight(StairArea.x, WellArea.y + WellArea.w / 2f - 0.45f, StairArea.z, 0.6f);
        }

        /// <summary>
        /// Whether somebody can see what they are doing at this spot. Daylight counts, so the
        /// yard never needs a lamp. Indoors it is the lamps: the ones the rooms were built with
        /// and the ones the firm has put up, each with its own reach.
        /// </summary>
        public static bool Lamplit(float x, float z)
        {
            if (InTheOpen(x, z)) return true;

            var runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Company == null) return true;

            if (runtime.Company.Lights.Lights(runtime.Content, x, z)) return true;

            float reach = runtime.Content.Dark.Reach;
            if (reach <= 0f) return true;

            for (int i = 0; i < _bulbs.Count; i++)
            {
                var bulb = _bulbs[i];
                if (bulb == null) continue;

                var where = bulb.position;
                float dx = where.x - x;
                float dz = where.z - z;

                if (dx * dx + dz * dz <= reach * reach) return true;
            }

            return false;
        }

        /// <summary>Whether somebody walks on the floor of a room the firm owns.</summary>
        public static bool Floored(float x, float z)
        {
            var runtime = GameRuntime.Instance;

            for (int i = 0; i < Places.Length; i++)
            {
                if (Places[i].Outside || !Owns(runtime, Places[i])) continue;

                var area = Places[i].Area;
                if (Mathf.Abs(x - area.x) < area.z / 2f && Mathf.Abs(z - area.y) < area.w / 2f) return true;
            }

            return false;
        }

        /// <summary>
        /// Whether a spot has a roof over it: inside the works, or under a canopy out in the
        /// yard. Everything else is open sky, and a machine standing there pays for it.
        /// </summary>
        public static bool Shelters(float x, float z)
        {
            if (!InTheOpen(x, z)) return true;

            var runtime = GameRuntime.Instance;
            return runtime != null && runtime.Company != null &&
                   runtime.Company.Roofs.Covers(runtime.Content, x, z);
        }

        /// <summary>
        /// Makes the workshop match what the firm owns. Called when the world is built, after a
        /// purchase and when a guest hears about the host's upgrades, so all three ways end up
        /// with the same hall instead of three places that each build a bench.
        /// </summary>
        public static void Fit(GameRuntime runtime) => FitInto(Bootstrap.WorldRoot, runtime);

        static void FitInto(Transform root, GameRuntime runtime)
        {
            if (root == null || runtime == null || runtime.Company == null) return;

            int had = root.childCount;

            if (runtime.Company.IsUnlocked(SecondBench) && Find("lathe2") == null)
                Bank(root, "lathe2", "Zweite Drechselbank", new Vector3(-2.2f, 0.4f, -2.0f));

            if (runtime.Company.IsUnlocked(ThirdBench) && Find("lathe3") == null)
                Bank(root, "lathe3", "Dritte Drechselbank", new Vector3(-2.6f, 0.4f, -4.9f));

            if (runtime.Company.IsUnlocked(Annex) && Named(root, "Annex") == null)
                East(root);

            if (runtime.Company.IsUnlocked(BarnRoom) && Named(root, "Barn") == null)
                Shed(root);

            if (runtime.Company.IsUnlocked(BigHall) && Named(root, "Halle") == null)
                Corner(root);

            if (runtime.Company.IsUnlocked(HallTwo) && Named(root, "Halle II") == null)
                West(root);

            // The steel raises the third hall and puts a floor into it, which means the room
            // has to come down and go up again the day it is bought.
            if (runtime.Company.Deckbuilt)
            {
                var standing = Named(root, "Halle III");
                if (standing != null && Named(standing, DeckNode) == null)
                {
                    Object.DestroyImmediate(standing.gameObject);
                    North(root, true);

                    // The new hall stands with all its walls closed, and if the sawmill is
                    // already out there, its way in has just been bricked up.
                    if (runtime.Company.IsUnlocked(Sawmill)) MillDoor(root, true);
                }
            }

            if (runtime.Company.IsUnlocked(HallThree) && Named(root, "Halle III") == null)
                North(root, runtime.Company.Deckbuilt);

            if (runtime.Company.IsUnlocked(Sawmill) && Named(root, "Saegewerk") == null)
                Mill(root, runtime.Company.Deckbuilt);

            // Not called Hof, because that is what the furniture of the yard is called, and a
            // slab that believes it is already there never gets poured.
            if (runtime.Company.IsUnlocked(YardPaved) && Named(root, "Hof fest") == null)
                Pave(root, "Hof fest", YardWide);

            if (runtime.Company.IsUnlocked(GroundNorth) && Named(root, "Grund Nord") == null)
                Pave(root, "Grund Nord", GroundN);

            if (runtime.Company.IsUnlocked(GroundEast) && Named(root, "Grund Ost") == null)
                Pave(root, "Grund Ost", GroundE, 0.004f);

            Doors(root, runtime);
            Fences.Fit(root, runtime);
            Landings(root, runtime);

            // The two rooms at the back are joined as soon as both of them stand, whichever
            // one was bought first.
            if (runtime.Company.IsUnlocked(BigHall) && runtime.Company.IsUnlocked(BarnRoom))
                Through(Named(root, "Barn"));

            if (runtime.Company.IsUnlocked(Shelves) && Named(root, "Shelves") == null)
                Racks(root);

            if (runtime.Company.HasRamp && Named(root, "Ramp") == null)
                Ramp(root);

            if (runtime.Company.IsUnlocked(HallLights) && Named(root, "Hallenbeleuchtung") == null)
                Wire(root, runtime);

            Roofs(root, runtime);
            Lanterns(root, runtime);

            // A bought room takes a wall down, and the ways through the works are a different
            // shape after that. Whatever was built hangs in the world as one more child, so
            // that is what says whether the walking grid has to be built again.
            if (root.childCount != had) runtime.Company.Factory.Moved();
        }

        /// <summary>
        /// The two doors to the bought ground. Whoever pays for a field behind the barn wants
        /// to walk out of the barn into it, and not once round the whole works.
        /// </summary>
        static void Doors(Transform root, GameRuntime runtime)
        {
            const float t = 0.2f;
            var company = runtime.Company;

            if (company.IsUnlocked(GroundNorth) && company.IsUnlocked(BarnRoom))
                Knock(Named(root, "Barn"), "Wall north", false, Barn.y + Barn.w / 2f + t / 2f,
                      Barn.z + 0.4f, 0f);

            if (company.IsUnlocked(GroundEast) && company.IsUnlocked(Annex))
                Knock(Named(root, "Annex"), "Wall east", true, Places[2].Area.z / 2f + t / 2f,
                      Places[2].Area.w + 0.2f, 0f);
        }

        /// <summary>Turns a whole wall into one with a doorway, once.</summary>
        static void Knock(Transform room, string name, bool alongZ, float across, float run, float middle)
        {
            if (room == null) return;

            var wall = Named(room, name);
            if (wall == null || Named(wall, name + " Sturz") != null) return;

            Object.DestroyImmediate(wall.gameObject);
            Pieces(room, name, alongZ, across, run, WallHeight, 0.2f, middle);
        }

        /// <summary>Whether the firm has bought what a piece of floor waits for.</summary>
        public static bool Owns(GameRuntime runtime, Place place)
        {
            if (runtime == null || runtime.Company == null) return false;
            if (!string.IsNullOrEmpty(place.Needs) && !runtime.Company.IsUnlocked(place.Needs)) return false;

            return string.IsNullOrEmpty(place.Also) || runtime.Company.IsUnlocked(place.Also);
        }

        /// <summary>
        /// The collection points out in the wood. They stood there only after the world had
        /// been built again, so somebody who bought one walked out and found grass.
        /// </summary>
        static void Landings(Transform root, GameRuntime runtime)
        {
            var forest = Named(root, "Wald");
            if (forest == null) return;

            var stands = runtime.Company.Forest.Stands;

            for (int i = 0; i < stands.Count; i++)
            {
                var landing = runtime.Company.Landings.Of(stands[i].Id);
                var place = Named(forest, "Sammelplatz " + stands[i].Id);

                if (landing == null) { if (place != null) Object.DestroyImmediate(place.gameObject); continue; }
                if (place != null && (Named(place, "Harvester") != null) == landing.Harvester) continue;

                if (place != null) Object.DestroyImmediate(place.gameObject);
                Landing(forest, stands[i]);
                Belts.ForgetEnds();
            }
        }

        /// <summary>
        /// Light in every room at once, which is what the wiring is bought for. A lamp every
        /// few metres under the ceiling, worked out from the same table the walls come from, so
        /// a room that is added later gets its own when the works are fitted again.
        /// </summary>
        static void Wire(Transform root, GameRuntime runtime)
        {
            float reach = runtime.Content.Dark.Reach;
            if (reach < 2f) reach = 2f;

            var all = new GameObject("Hallenbeleuchtung").transform;
            all.SetParent(root, false);

            for (int i = 0; i < Places.Length; i++)
            {
                var place = Places[i];
                if (place.Outside) continue;
                if (!string.IsNullOrEmpty(place.Needs) && !runtime.Company.IsUnlocked(place.Needs)) continue;
                if (!string.IsNullOrEmpty(place.Also) && !runtime.Company.IsUnlocked(place.Also)) continue;

                var area = place.Area;

                int across = Mathf.Max(1, Mathf.CeilToInt(area.z / reach));
                int along = Mathf.Max(1, Mathf.CeilToInt(area.w / reach));

                for (int a = 0; a < across; a++)
                    for (int b = 0; b < along; b++)
                    {
                        float x = area.x - area.z / 2f + area.z * (a + 0.5f) / across;
                        float z = area.y - area.w / 2f + area.w * (b + 0.5f) / along;

                        // Passages overlap the rooms they join. One lamp per spot is enough.
                        if (Lit(x, z, reach * 0.28f)) continue;

                        Lamp(all, new Vector3(x, 0f, z), Ceiling(x, z));
                    }
            }
        }

        /// <summary>How high the ceiling is over a spot. The halls differ, and one has a deck in it.</summary>
        static float Ceiling(float x, float z)
        {
            Physics.SyncTransforms();

            RaycastHit hit;
            return Physics.Raycast(new Vector3(x, 2.1f, z), Vector3.up, out hit, 9f)
                   ? hit.point.y : WallHeight;
        }

        /// <summary>Whether a lamp hangs this close already.</summary>
        static bool Lit(float x, float z, float near)
        {
            for (int i = 0; i < _bulbs.Count; i++)
            {
                if (_bulbs[i] == null) continue;

                float dx = _bulbs[i].position.x - x;
                float dz = _bulbs[i].position.z - z;
                if (dx * dx + dz * dz < near * near) return true;
            }

            return false;
        }

        static int _roofsBuilt = -1;

        /// <summary>
        /// The canopies in the yard, all of them at once. Built again whenever one goes up or
        /// comes down, which is rare enough that throwing the lot away is cheaper than keeping
        /// track of which post belongs to which roof.
        /// </summary>
        static void Roofs(Transform root, GameRuntime runtime)
        {
            var roofs = runtime.Company.Roofs;
            var had = Named(root, "Vordaecher");

            if (had != null && _roofsBuilt == roofs.Layout) return;
            if (had != null) Object.DestroyImmediate(had.gameObject);

            _roofsBuilt = roofs.Layout;
            if (roofs.Count == 0) return;

            var all = new GameObject("Vordaecher").transform;
            all.SetParent(root, false);

            for (int i = 0; i < roofs.Count; i++)
            {
                var canopy = roofs.At(i);
                var def = runtime.Content.Canopy(canopy.KindId);
                if (def == null) continue;

                float wide, deep;
                Core.Production.Canopies.Span(def, canopy.Yaw, out wide, out deep);
                Awning(all, canopy, wide, deep);
            }
        }

        static int _lampsBuilt = -1;

        /// <summary>
        /// The lamps the firm has put up, all of them at once, the same way as the canopies:
        /// a lamp goes up rarely, and throwing the lot away is cheaper than keeping track.
        /// </summary>
        static void Lanterns(Transform root, GameRuntime runtime)
        {
            var lamps = runtime.Company.Lights;
            var had = Named(root, "Lampen");

            if (had != null && _lampsBuilt == lamps.Layout) return;
            if (had != null) Object.DestroyImmediate(had.gameObject);

            _lampsBuilt = lamps.Layout;
            if (lamps.Count == 0) return;

            var all = new GameObject("Lampen").transform;
            all.SetParent(root, false);

            for (int i = 0; i < lamps.Count; i++)
            {
                var lamp = lamps.At(i);
                var def = runtime.Content.Lamp(lamp.KindId);
                if (def == null) continue;

                Lantern(all, lamp, def);
            }
        }

        /// <summary>
        /// One lamp on its post: a foot, a mast and a shade with the bulb under it. What the
        /// content calls the reach is the floor somebody can work on, and the light itself
        /// throws further than that, because a lamp that stops at a line looks like a bug.
        /// </summary>
        public static void Lantern(Transform all, Core.Production.Lamp lamp, Core.Content.LampDef def)
        {
            float head = def.Height > 0.6f ? def.Height : 0.6f;

            var one = new GameObject("Lampe").transform;
            one.SetParent(all, false);
            one.localPosition = new Vector3(lamp.X, 0f, lamp.Z);

            Box(one, "Fuss", new Vector3(0f, 0.05f, 0f), new Vector3(0.42f, 0.1f, 0.42f),
                Materials.Concrete);

            Box(one, "Mast", new Vector3(0f, head / 2f, 0f), new Vector3(0.09f, head, 0.09f),
                Materials.Metal);

            Meshes.Shape(one, "Schirm", Meshes.Trunk(0.28f, 18), new Vector3(0f, head - 0.05f, 0f),
                         new Vector3(0.44f, 0.2f, 0.44f), Materials.Enamel);

            Meshes.Shape(one, "Birne", Meshes.Trunk(0.6f, 18), new Vector3(0f, head - 0.08f, 0f),
                         new Vector3(0.34f, 0.04f, 0.34f), Materials.Glow);

            var bulb = new GameObject("Light");
            bulb.transform.SetParent(one, false);
            bulb.transform.localPosition = new Vector3(0f, head - 0.2f, 0f);

            var light = bulb.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.95f, 0.85f);
            light.intensity = 0.35f * def.Reach;
            light.range = Mathf.Max(def.Reach * 1.8f, 6f);
            light.shadows = LightShadows.None;
        }

        /// <summary>
        /// One canopy: a sheet on four posts, high enough to walk a machine in under it. The
        /// roof is a hair narrower than the span it covers, or two of them edge to edge would
        /// fight over the same millimetre and flicker.
        /// </summary>
        public static void Awning(Transform all, Core.Production.Canopy canopy, float wide, float deep)
        {
            const float head = 3.2f;

            var one = new GameObject("Vordach").transform;
            one.SetParent(all, false);
            one.localPosition = new Vector3(canopy.X, 0f, canopy.Z);

            Box(one, "Dach", new Vector3(0f, head, 0f),
                new Vector3(wide - 0.02f, 0.16f, deep - 0.02f), Materials.Sheet);

            // A beam along each long side, so the sheet has something to lie on.
            foreach (var side in new[] { -1f, 1f })
                Box(one, "Pfette", new Vector3(0f, head - 0.16f, (deep / 2f - 0.2f) * side),
                    new Vector3(wide - 0.4f, 0.16f, 0.14f), Materials.DarkWood);

            foreach (var ex in new[] { -1f, 1f })
                foreach (var ez in new[] { -1f, 1f })
                {
                    var at = new Vector3((wide / 2f - 0.2f) * ex, head / 2f, (deep / 2f - 0.2f) * ez);
                    Box(one, "Pfosten", at, new Vector3(0.16f, head, 0.16f), Materials.DarkWood);

                    // A small foot, because a post standing on concrete without one looks
                    // like it was dropped there.
                    Box(one, "Fuss", new Vector3(at.x, 0.06f, at.z),
                        new Vector3(0.34f, 0.12f, 0.34f), Materials.Concrete);
                }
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

            Pieces(root, "Wall north", false, half, 6.4f, h, t, BarnDoor, 0f, BarnDoorWide);
            Unpanel(root, North_, false, HallHalf - 0.04f, BarnDoor, BarnDoorWide);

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
            Box(barn, "Decke", new Vector3(0f, h + 0.1f, middle),
                new Vector3(wide + 0.6f, 0.2f, deep + 0.6f), Materials.Floorboards);

            // The same roof the annex and the hall have, so the four of them read as one
            // building from the road and not as a garage with sheds around it.
            Box(barn, "Roof", new Vector3(0f, h + 0.34f, middle),
                new Vector3(wide + 0.9f, 0.26f, deep + 0.9f), Materials.Sheet);

            Lamp(barn, new Vector3(0f, 0f, middle), WallHeight);
        }

        /// <summary>
        /// The workshop east of the garage. The first wall to come down, and the room behind
        /// it is the same room: the floor runs through, the opening is a doorway two metres
        /// wide, and from the bench you see all the way to the far wall.
        /// </summary>
        static void East(Transform root)
        {
            const float t = 0.2f;
            float h = WallHeight;
            float half = HallHalf + t / 2f;

            var old = Named(root, "Wand Ost");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            // The opening sits south of the middle. The box stands at the wall by the
            // bench, and a doorway behind a box is a doorway nobody uses.
            Pieces(root, "Wand Ost", true, half, 6.4f, h, t, -1.6f);
            Unpanel(root, East_, true, HallHalf - 0.04f, -1.6f, 2f);

            var area = Places[2].Area;
            var annex = Shell(root, "Annex", area, "west north", "east south");

            // The wall the hall is knocked through later. Whole until then.
            Box(annex, "Wand Nord", new Vector3(0f, h / 2f, area.w / 2f + t / 2f),
                new Vector3(area.z + 0.4f, h, t), Materials.Plaster);
        }

        /// <summary>
        /// The hall in the corner, behind the annex and beside the barn. The last room, so it
        /// is the one with the room for a line of machines that does not have to turn a
        /// corner, and both its ways in are open.
        /// </summary>
        static void Corner(Transform root)
        {
            const float t = 0.2f;
            float h = WallHeight;

            var annex = Named(root, "Annex");

            // Without the annex there is no wall to break through, so the hall waits. The
            // purchase asks for the annex first, and this is the same rule said twice.
            if (annex == null) return;

            var gone = Named(annex, "Wand Nord");
            if (gone != null) Object.DestroyImmediate(gone.gameObject);

            var area = Places[2].Area;
            Pieces(annex, "Wand Nord", false, area.w / 2f + t / 2f, area.z + 0.4f, h, t);

            var mine = Places[6].Area;
            var hall = Shell(root, "Halle", mine, "south west", "north east");

            // The way to the barn, across from the barn's own opening and not across from
            // the middle of the wall, or the two of them would leave a passage a shoulder
            // wide.
            Pieces(hall, "Wand West", true, -mine.z / 2f - t / 2f, mine.w + 0.4f, h, t,
                   Barn.y - mine.y);

            Through(Named(root, "Barn"));
        }

        /// <summary>
        /// Takes the barn's east wall out once there is something behind it. Called from both
        /// sides, so the order the two rooms were bought in does not matter.
        /// </summary>
        static void Through(Transform barn)
        {
            if (barn == null) return;

            var wall = Named(barn, "Wall east");
            if (wall == null) return;

            const float t = 0.2f;
            Object.DestroyImmediate(wall.gameObject);

            float side = Barn.z / 2f + t / 2f;
            Pieces(barn, "Wall east", true, side, Barn.w + 0.2f, WallHeight, t, Barn.y, Barn.y);
        }

        /// <summary>
        /// A wall with a doorway in it: two pieces and a lintel over them. Two metres wide,
        /// because that is what a man with a board on his shoulder needs, and the opening sits
        /// where it is asked for along the wall.
        /// </summary>
        /// <summary>
        /// The second hall, through the west wall. Mirrors the annex: the same depth as the
        /// garage, so the opening lines up and the two rooms read as one.
        /// </summary>
        static void West(Transform root)
        {
            const float t = 0.2f;
            float h = WallHeight;
            float half = HallHalf + t / 2f;

            var old = Named(root, "Wand West");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            // North of the middle this time. The second bench stands at the south end of that
            // wall, and a doorway behind a bench is a doorway nobody uses.
            Pieces(root, "Wand West", true, -half, 6.4f, h, t, 1.6f);
            Unpanel(root, West_, true, -HallHalf + 0.04f, 1.6f, 2f);

            Shell(root, "Halle II", HallTwoArea, "east", "west north south");
        }

        /// <summary>
        /// The third hall, north of the big one. Sixteen metres by ten, with the way in through
        /// the hall window, which stops being a window the day somebody builds behind it.
        /// </summary>
        static void North(Transform root, bool tall = false)
        {
            const float t = 0.2f;
            float h = WallHeight;

            var hall = Named(root, "Halle");
            if (hall != null)
            {
                var pane = Named(hall, "Wall north");
                if (pane != null) Object.DestroyImmediate(pane.gameObject);

                var mine = Places[6].Area;

                // Half a metre west of the hall middle, so the doorway lines up with the one
                // on the other side and the two of them read as one passage.
                Pieces(hall, "Wall north", false, mine.w / 2f + t / 2f, mine.z + 0.4f, h, t,
                       5.5f - mine.x);
            }

            float inside = tall ? SteelHeight : WallHeight;
            var room = Shell(root, "Halle III", HallThreeArea, "south", "north east west", inside);

            // The south side faces the big hall over six metres and open ground over the other
            // ten, so it is a wall with a doorway and not an open side.
            Pieces(room, "Wall south", false, -HallThreeArea.w / 2f - t / 2f,
                   HallThreeArea.z + 0.4f, inside, t, 5.5f - HallThreeArea.x);

            // One bulb lights thirteen metres, and this room is sixteen across.
            Lamp(room, new Vector3(-5.5f, 0f, 0f), inside);
            Lamp(room, new Vector3(5.5f, 0f, 0f), inside);

            if (tall) Decking(room);
        }

        /// <summary>
        /// The sawmill in the corner. Its own building, so nothing of the works comes down for
        /// it: the hall keeps its wall, a doorway goes through it, and a roofed way leads over.
        /// </summary>
        static void Mill(Transform root, bool tall)
        {
            const float t = 0.2f;

            MillDoor(root, tall);

            var room = Shell(root, "Saegewerk", MillArea, "west", "north east", MillHeight);

            // The gate towards the works, three metres sixty, which is a log on a belt with
            // room to spare. The rest of that side stays a wall.
            Pieces(room, "Wand West", true, -MillArea.z / 2f - t / 2f, MillArea.w + 0.2f,
                   MillHeight, t, MillWay.y - MillArea.y, 0f, 3.6f, 3.4f);

            // Nine metres across is two bulbs, and the one in the middle of the shell makes
            // three, which is what a room this tall needs.
            Lamp(room, new Vector3(-2.8f, 0f, 0f), MillHeight);
            Lamp(room, new Vector3(2.8f, 0f, 0f), MillHeight);

            Crossing(root);
        }

        /// <summary>
        /// The doorway in the east wall of the third hall. That wall was glass, and a window is
        /// no way through, so it comes down and goes up again with an opening in it. The steel
        /// puts the hall up again from scratch, and then this has to run a second time.
        /// </summary>
        static void MillDoor(Transform root, bool tall)
        {
            const float t = 0.2f;

            var hall = Named(root, "Halle III");
            if (hall == null) return;

            var pane = Named(hall, "Wall east");
            if (pane != null) Object.DestroyImmediate(pane.gameObject);

            Pieces(hall, "Wall east", true, HallThreeArea.z / 2f + t / 2f,
                   HallThreeArea.w + 0.2f, tall ? SteelHeight : WallHeight, t,
                   MillWay.y - HallThreeArea.y, 0f, 2.4f);
        }

        /// <summary>
        /// The way between hall and sawmill. Concrete, a sheet roof on four posts, and no wall,
        /// because what goes through here is six metres long.
        /// </summary>
        static void Crossing(Transform root)
        {
            var way = new GameObject("Weg zum Saegewerk").transform;
            way.SetParent(root, false);
            way.localPosition = new Vector3(MillWay.x, 0f, MillWay.y);

            // The concrete runs the whole way from one building to the other, not only under
            // the roof: a strip of grass between two walls looks like something unfinished.
            Box(way, "Floor", new Vector3(0f, -0.03f, 0f),
                new Vector3(MillWay.z + 0.8f, 0.1f,
                            MillArea.w / 2f + HallThreeArea.w / 2f
                            + (HallThreeArea.y - MillArea.y) + 0.6f), Materials.Concrete);

            Box(way, "Dach", new Vector3(0f, 3.5f, 0f),
                new Vector3(MillWay.z + 1.2f, 0.2f, MillWay.w + 0.6f), Materials.Sheet);

            foreach (float along in new[] { -1f, 1f })
                foreach (float across in new[] { -1f, 1f })
                    Box(way, "Pfosten",
                        new Vector3(across * (MillWay.z / 2f + 0.3f), 1.7f,
                                    along * (MillWay.w / 2f + 0.1f)),
                        new Vector3(0.14f, 3.4f, 0.14f), Materials.Metal);
        }

        /// <summary>
        /// The mezzanine: posts, a beam, the deck itself and the stair up to it. The hall is
        /// twice as tall as the others once the steel is bought, so the floor goes in at head
        /// height and the works grow upwards instead of sideways.
        ///
        /// Built in the room's own coordinates, which have the hall's middle at nought.
        /// </summary>
        static void Decking(Transform room)
        {
            var deck = new GameObject(DeckNode).transform;
            deck.SetParent(room, false);

            float south = DeckArea.y - DeckArea.w / 2f - HallThreeArea.y;   // the deck's near edge
            float north = DeckArea.y + DeckArea.w / 2f - HallThreeArea.y;
            float wellEast = WellArea.x + WellArea.z / 2f;
            float wellNorth = WellArea.y + WellArea.w / 2f - HallThreeArea.y;

            // The floor in two pieces, because the stair comes up through the third.
            Box(deck, "Boden", new Vector3((wellEast + 8f) / 2f, DeckTop - 0.1f, (south + north) / 2f),
                new Vector3(8f - wellEast, 0.2f, north - south), Materials.Floorboards);

            Box(deck, "Boden Treppenseite",
                new Vector3(WellArea.x, DeckTop - 0.1f, (wellNorth + north) / 2f),
                new Vector3(WellArea.z, 0.2f, north - wellNorth), Materials.Floorboards);

            // What carries it: a beam along the open edge and posts under the beam.
            Box(deck, "Traeger", new Vector3(0f, DeckTop - 0.35f, south + 0.1f),
                new Vector3(16f, 0.3f, 0.2f), Materials.Sheet);

            for (int i = 0; i < 4; i++)
            {
                float x = -6f + i * 4.6f;
                Box(deck, "Stuetze " + (i + 1), new Vector3(x, DeckTop / 2f - 0.25f, south + 0.1f),
                    new Vector3(0.18f, DeckTop - 0.5f, 0.18f), Materials.Sheet);
                Box(deck, "Stuetze Mitte " + (i + 1),
                    new Vector3(x, DeckTop / 2f - 0.25f, (south + north) / 2f),
                    new Vector3(0.18f, DeckTop - 0.5f, 0.18f), Materials.Sheet);
            }

            Rail(deck, "Gelaender", new Vector3((wellEast + 8f) / 2f, 0f, south + 0.05f),
                 8f - wellEast, false);
            Rail(deck, "Gelaender Treppe", new Vector3(wellEast - 0.05f, 0f, (south + wellNorth) / 2f),
                 wellNorth - south, true);
            Rail(deck, "Gelaender Treppe Nord", new Vector3(WellArea.x, 0f, wellNorth - 0.05f),
                 WellArea.z, false);

            Stair(deck, south, wellNorth);

            // Under the deck the big lamps hang above it, so this half of the hall needs its
            // own. Two of them, since a bulb lights about thirteen metres.
            Lamp(room, new Vector3(-2.5f, 0f, (south + north) / 2f), DeckTop - 0.1f);
            Lamp(room, new Vector3(5.5f, 0f, (south + north) / 2f), DeckTop - 0.1f);
        }

        /// <summary>
        /// A railing along an open edge of the deck: a top rail, a knee rail and uprights every
        /// two metres. A metre high, which is what a rail is for.
        /// </summary>
        static void Rail(Transform deck, string name, Vector3 at, float run, bool alongZ)
        {
            const float high = 1.0f;
            const float t = 0.06f;

            var rail = new GameObject(name).transform;
            rail.SetParent(deck, false);
            rail.localPosition = at;

            var along = alongZ ? new Vector3(t, t, run) : new Vector3(run, t, t);

            Box(rail, "Holm", new Vector3(0f, DeckTop + high, 0f), along, Materials.Sheet);
            Box(rail, "Knieholm", new Vector3(0f, DeckTop + high / 2f, 0f), along, Materials.Sheet);

            int posts = (int)(run / 2f) + 1;
            for (int i = 0; i <= posts; i++)
            {
                float step = -run / 2f + run * i / posts;
                Box(rail, "Pfosten " + (i + 1),
                    new Vector3(alongZ ? 0f : step, DeckTop + high / 2f, alongZ ? step : 0f),
                    new Vector3(t, high, t), Materials.Sheet);
            }
        }

        /// <summary>
        /// The flight up, under the deck and out through the hole: twelve steps of a quarter
        /// metre, which is a works stair and not a ladder. A ramp carries whoever walks it, the
        /// treads on top of it are what it looks like.
        /// </summary>
        static void Stair(Transform deck, float south, float wellNorth)
        {
            const int steps = 12;

            float bottom = south + 0.2f;
            float run = wellNorth - 0.2f - bottom;
            float wide = StairArea.z;

            var stair = new GameObject("Treppe").transform;
            stair.SetParent(deck, false);
            stair.localPosition = new Vector3(StairArea.x, 0f, bottom + run / 2f);

            float slope = Mathf.Atan2(DeckTop, run) * Mathf.Rad2Deg;
            float length = Mathf.Sqrt(run * run + DeckTop * DeckTop);

            var ramp = Box(stair, "Lauf", new Vector3(0f, DeckTop / 2f, 0f),
                           new Vector3(wide, 0.12f, length), Materials.Sheet);
            ramp.transform.localRotation = Quaternion.Euler(-slope, 0f, 0f);

            for (int i = 1; i <= steps; i++)
            {
                float rise = DeckTop * i / steps;
                float tread = run * (i - 0.5f) / steps - run / 2f;

                Box(stair, "Stufe " + i, new Vector3(0f, rise - 0.04f, tread),
                    new Vector3(wide, 0.08f, run / steps + 0.02f), Materials.Floorboards);
            }
        }

        /// <summary>
        /// A piece of the yard with a hard surface on it. Grass is no ground to build on, so a
        /// stage of the yard is a slab and an edge, and nothing else: no walls, no roof, no
        /// lamp. A machine standing here works in the open until a canopy goes over it.
        /// </summary>
        static void Pave(Transform root, string name, Vector4 area, float lower = 0f)
        {
            var ground = new GameObject(name).transform;
            ground.SetParent(root, false);
            ground.localPosition = new Vector3(area.x, 0f, area.y);

            // A finger above the grass, so the edge is visible from inside the hall.
            // Two pieces that meet are not quite level, or they flicker where they overlap.
            Box(ground, "Floor", new Vector3(0f, 0.02f - lower, 0f),
                new Vector3(area.z, 0.1f, area.w), Materials.Concrete);
        }

        static void Pieces(Transform root, string name, bool alongZ, float across, float length,
                           float h, float t, float middle = 0f, float centre = 0f,
                           float door = 2f, float head = 2.3f)
        {
            float from = centre - length / 2f;
            float to = centre + length / 2f;
            float left = middle - door / 2f;
            float right = middle + door / 2f;

            Vector3 At(float along, float up) =>
                alongZ ? new Vector3(across, up, along) : new Vector3(along, up, across);

            Vector3 Size(float run, float tall) =>
                alongZ ? new Vector3(t, tall, run) : new Vector3(run, tall, t);

            var wall = new GameObject(name).transform;
            wall.SetParent(root, false);

            // Each piece runs from its end of the wall to the opening, so the opening may sit
            // anywhere along the wall and the wall still ends where it ended.
            if (left - from > 0.05f)
                Box(wall, name + " links", At((from + left) / 2f, h / 2f),
                    Size(left - from, h), Materials.Plaster);

            if (to - right > 0.05f)
                Box(wall, name + " rechts", At((right + to) / 2f, h / 2f),
                    Size(to - right, h), Materials.Plaster);

            // Above the opening the wall carries on to the ceiling, however high that is.
            if (h - head > 0.05f)
                Box(wall, name + " Sturz", At(middle, (head + h) / 2f), Size(door, h - head),
                    Materials.Plaster);
        }

        /// <summary>
        /// A bought room: floor, the walls it has, a ceiling, a lamp and the dust in the air.
        /// The sides that are left out are the ones with a wall of their own: the opening in
        /// the old wall is the way in, and a second wall behind it would close it again.
        /// </summary>
        static Transform Shell(Transform root, string name, Vector4 area, string without,
                               string glass = "", float height = 0f)
        {
            const float t = 0.2f;
            float h = height > 0f ? height : WallHeight;

            // The room stands on its own middle, so every wall in it is measured from nought
            // and a window sits the way it sits in the garage.
            var room = new GameObject(name).transform;
            room.SetParent(root, false);
            room.localPosition = new Vector3(area.x, 0f, area.y);

            float wide = area.z;
            float deep = area.w;

            Box(room, "Floor", new Vector3(0f, -0.03f, 0f),
                new Vector3(wide + 0.4f, 0.1f, deep + 0.4f), Materials.Concrete);

            // A wall of the room: glass where it looks outside, plain where the next room is
            // behind it, and nothing at all where the way in was knocked through.
            void Side(string side, bool alongZ, float across, float run)
            {
                if (without.Contains(side)) return;

                if (glass.Contains(side))
                {
                    Wall(room, "Wall " + side, alongZ, across, run, h, t, 1.35f, 2.45f,
                         -1.3f, 1.4f, 1.3f, 1.4f);
                    return;
                }

                Box(room, "Wall " + side,
                    alongZ ? new Vector3(across, h / 2f, 0f) : new Vector3(0f, h / 2f, across),
                    alongZ ? new Vector3(t, h, run) : new Vector3(run, h, t), Materials.Plaster);
            }

            Side("north", false, deep / 2f + t / 2f, wide + 0.4f);
            Side("south", false, -deep / 2f - t / 2f, wide + 0.4f);
            Side("east", true, wide / 2f + t / 2f, deep + 0.2f);
            Side("west", true, -wide / 2f - t / 2f, deep + 0.2f);

            Box(room, "Decke", new Vector3(0f, h + 0.1f, 0f),
                new Vector3(wide + 0.6f, 0.2f, deep + 0.6f), Materials.Floorboards);

            Box(room, "Dach", new Vector3(0f, h + 0.34f, 0f),
                new Vector3(wide + 0.9f, 0.26f, deep + 0.9f), Materials.Sheet);

            Lamp(room, Vector3.zero, h);

            Haze.Hang(room, new Vector3(0f, h / 2f + 0.1f, 0f),
                      new Vector3(wide - 0.4f, h - 0.4f, deep - 0.4f));

            return room;
        }

        /// <summary>
        /// A lamp under a ceiling of this height. In the tall halls it comes down on a longer
        /// cable, because light from six metres up does not reach a workbench.
        /// </summary>
        static void Lamp(Transform room, Vector3 at, float ceiling)
        {
            float high = Mathf.Min(ceiling - 0.45f, 3.5f);

            // Over the deck people walk where the lamp would hang.
            var spot = room.position + at;
            if (ceiling > DeckTop + 2f &&
                Mathf.Abs(spot.x - DeckArea.x) < DeckArea.z / 2f &&
                Mathf.Abs(spot.z - DeckArea.y) < DeckArea.w / 2f)
                high = ceiling - 0.5f;

            var lamp = new GameObject("Light");
            lamp.transform.SetParent(room, false);
            lamp.transform.localPosition = new Vector3(at.x, high, at.z);

            Bulb(lamp.transform);
            Shine(lamp, ceiling - high, LightShadows.None);
        }

        /// <summary>
        /// The shelves on the south wall. They hold nothing you can pick off them: the box is
        /// where the stock lies, and the shelves are why more of it fits.
        /// </summary>
        static void Racks(Transform root)
        {
            var shelves = new GameObject("Shelves").transform;
            shelves.SetParent(root, false);

            Box(shelves, "Side left", new Vector3(1.75f, 0.8f, -2.85f), new Vector3(0.06f, 1.6f, 0.4f),
                Materials.DarkWood);
            Box(shelves, "Side right", new Vector3(3.05f, 0.8f, -2.85f), new Vector3(0.06f, 1.6f, 0.4f),
                Materials.DarkWood);

            for (int i = 0; i < 4; i++)
                Box(shelves, "Board " + i, new Vector3(2.4f, 0.25f + i * 0.45f, -2.85f),
                    new Vector3(1.3f, 0.04f, 0.4f), Materials.Wood);

            // The shelves hold what the box holds: they are the same store, reached from the
            // other side of the room. Standing there and finding nothing to do was worse than
            // having no shelves at all.
            var reach = new GameObject("Regalgriff");
            reach.transform.SetParent(shelves, false);
            reach.transform.localPosition = new Vector3(2.4f, 0.9f, -2.85f);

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
        }

        /// <summary>
        /// The yard: a stack of logs waiting to be cut, a fence along the road, a bench, a
        /// barrel of rain water. None of it does anything, all of it says somebody works here.
        /// </summary>
        static void Props(Transform root)
        {
            var yard = new GameObject("Hof").transform;
            yard.SetParent(root, false);

            Woodpile(yard);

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
            Box(yard, "Bank", new Vector3(-2.3f, 0.44f, -3.45f), new Vector3(1.4f, 0.08f, 0.4f),
                Materials.Floorboards);

            foreach (var side in new[] { -1f, 1f })
                Box(yard, "Bankbein " + side, new Vector3(-2.3f + side * 0.5f, 0.2f, -3.45f),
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
        /// The log frame at the west edge of the yard. Two sleepers, four posts, and room for eight
        /// logs to be seen lying across it. What is put on it lies on it, and the box indoors
        /// knows nothing about it.
        ///
        /// The old stack stood with its logs pointing at the hall and half of it inside the
        /// wall, which is what a stack looks like when it is built the wrong way round.
        /// </summary>
        static void Woodpile(Transform yard)
        {
            var pile = new GameObject("Holzstapel").transform;
            pile.SetParent(yard, false);

            // West of the yard, where the old stack stood. One metre further south it was
            // standing in the trader, and a man with a van does not sell from inside a log.
            pile.localPosition = new Vector3(-4.5f, 0f, -4.2f);

            // The board is the back and stands to the field. The open side looks at the yard,
            // where people come from with a log on their shoulder.
            pile.localRotation = Quaternion.Euler(0f, 270f, 0f);

            foreach (var side in new[] { -1f, 1f })
            {
                Box(pile, "Schwelle " + side, new Vector3(side * 1.1f, 0.07f, 0f),
                    new Vector3(0.3f, 0.14f, 1.5f), Materials.DarkWood);

                foreach (var across in new[] { -1f, 1f })
                {
                    Box(pile, "Pfosten " + side + " " + across,
                        new Vector3(side * 1.42f, 0.64f, across * 0.58f),
                        new Vector3(0.09f, 1.28f, 0.09f), Materials.DarkWood);
                }

                // A tie across the top, or the posts would lean apart under the load.
                Box(pile, "Riegel " + side, new Vector3(side * 1.42f, 1.24f, 0f),
                    new Vector3(0.07f, 0.07f, 1.25f), Materials.DarkWood);
            }

            // A board along the back, so an empty frame still looks like something somebody
            // built and not like two gates in a field.
            Box(pile, "Ruecklehne", new Vector3(0f, 0.9f, 0.58f), new Vector3(2.9f, 0.14f, 0.05f),
                Materials.Planks);

            var stack = pile.gameObject.AddComponent<LogPile>();

            // Three lying side by side, two in the hollows above them, and so on up.
            int[] rows = { 3, 2, 3 };
            int number = 0;

            for (int row = 0; row < rows.Length; row++)
            {
                float y = 0.33f + row * 0.37f;

                for (int i = 0; i < rows[row]; i++)
                {
                    float z = (i - (rows[row] - 1) * 0.5f) * 0.46f;

                    var log = new GameObject("Stammholz " + row + " " + i);
                    log.transform.SetParent(pile, false);
                    log.transform.localPosition = new Vector3(0f, y, z);

                    // Lying along the frame, and every one rolled a little differently, so the
                    // ends do not line up like a printed pattern.
                    log.transform.localRotation = Quaternion.Euler(Random.Range(0f, 360f), 0f, 90f);

                    Meshes.Shape(log.transform, "Holz", Meshes.Trunk(0.88f),
                                 new Vector3(0f, -1.45f, 0f), new Vector3(0.44f, 2.9f, 0.44f),
                                 Materials.BarkOf(number));

                    // Both ends were cut this week, so they are bright wood and not bark.
                    Meshes.Shape(log.transform, "Schnitt unten", Meshes.Trunk(1f),
                                 new Vector3(0f, -1.45f, 0f), new Vector3(0.4f, 0.02f, 0.4f),
                                 Materials.Worktop);

                    Meshes.Shape(log.transform, "Schnitt oben", Meshes.Trunk(1f),
                                 new Vector3(0f, 1.43f, 0f), new Vector3(0.35f, 0.02f, 0.35f),
                                 Materials.Worktop);

                    stack.Slot(log);
                    number++;
                }
            }

            // What you look at and open. The logs themselves come and go, so the way in cannot
            // hang on any one of them.
            var reach = new GameObject("Stapelgriff");
            reach.transform.SetParent(pile, false);

            reach.transform.localPosition = new Vector3(0f, 0.7f, 0f);

            var solid = reach.AddComponent<BoxCollider>();
            solid.size = new Vector3(3.0f, 1.4f, 1.4f);

            var crate = reach.AddComponent<Crate>();
            crate.Id = "woodpile";
            crate.Label = "station.woodpile";

            // A frame of logs holds logs. Dowels in it would lie in mid air, and a store you
            // can see has to show the truth or it is a picture.
            crate.Only = "log";
            crate.IsPile = true;

            // Whoever fetches a log stands on the side the yard is on.
            var owner = GameRuntime.Instance;
            if (owner != null && owner.Company != null)
            {
                owner.Company.PileX = pile.position.x + 1.4f;
                owner.Company.PileZ = pile.position.z;
            }

            Belts.ForgetEnds();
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
        /// The board beside the door, once on the inside of the south wall and once outside.
        /// Flat against the wall, so it takes no floor and nothing has to be reserved for it.
        /// </summary>
        static void Board(Transform root)
        {
            Orders(root, "Noticeboard", new Vector3(-2.0f, 1.55f, -2.97f), 180f, "board");

            // The same board again on the outside, over the bench. From the yard nobody saw
            // the one indoors, and that is where the logs come from.
            Orders(root, "Noticeboard Hof", new Vector3(-2.2f, 1.78f, -3.2f), 0f, "board.yard");
        }

        /// <summary>
        /// A board with a painted head, a little roof and slips of paper on it. It looks along
        /// minus z, so a turn of nought hangs it on the outside of the south wall.
        /// </summary>
        static void Orders(Transform root, string name, Vector3 at, float turn, string id)
        {
            var place = new GameObject(name).transform;
            place.SetParent(root, false);
            place.localPosition = at;
            place.localRotation = Quaternion.Euler(0f, turn, 0f);

            const float wide = 1.5f, high = 0.86f;

            var plate = Box(place, "Platte", Vector3.zero, new Vector3(wide, high, 0.05f), Materials.Cork);

            foreach (var side in new[] { -1f, 1f })
                Box(place, "Leiste " + side, new Vector3(side * (wide * 0.5f + 0.02f), 0f, -0.015f),
                    new Vector3(0.07f, high + 0.06f, 0.09f), Materials.DarkWood);

            Box(place, "Leiste unten", new Vector3(0f, -high * 0.5f - 0.02f, -0.015f),
                new Vector3(wide + 0.11f, 0.07f, 0.09f), Materials.DarkWood);

            var head = Box(place, "Kopf", new Vector3(0f, high * 0.5f + 0.13f, -0.02f),
                           new Vector3(wide + 0.11f, 0.28f, 0.08f),
                           Materials.Flat("board_head", new Color(0.72f, 0.2f, 0.12f), 0.3f));
            Object.Destroy(head.GetComponent<Collider>());

            var roof = Box(place, "Dach", new Vector3(0f, high * 0.5f + 0.31f, -0.08f),
                           new Vector3(wide + 0.3f, 0.04f, 0.3f), Materials.DarkWood);
            roof.transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);

            Nameplate.Paint(place, new Vector3(0f, high * 0.5f + 0.13f, -0.07f), "sign.orders",
                            1.45f, 0.6f, 60f, new Color(1f, 0.96f, 0.85f));

            // Slips in rows, none of them hung with a spirit level.
            var paper = new[]
            {
                Materials.Flat("slip_white", new Color(0.93f, 0.91f, 0.84f), 0.05f),
                Materials.Flat("slip_yellow", new Color(0.95f, 0.82f, 0.42f), 0.05f),
                Materials.Flat("slip_blue", new Color(0.62f, 0.76f, 0.85f), 0.05f)
            };
            var ink = Materials.Flat("slip_ink", new Color(0.3f, 0.28f, 0.26f), 0.05f);
            var pin = Materials.Flat("slip_pin", new Color(0.8f, 0.12f, 0.1f), 0.5f);

            for (int i = 0; i < 8; i++)
            {
                var slip = new GameObject("Zettel " + i).transform;
                slip.SetParent(place, false);
                slip.localPosition = new Vector3(-0.54f + (i % 4) * 0.36f, 0.2f - (i / 4) * 0.4f, -0.032f);
                slip.localRotation = Quaternion.Euler(0f, 0f, ((i * 37) % 9) - 4f);

                Bare(slip, "Papier", Vector3.zero, new Vector3(0.25f, 0.32f, 0.006f), paper[(i * 5) % 3]);
                Bare(slip, "Nadel", new Vector3(0f, 0.13f, -0.008f), new Vector3(0.025f, 0.025f, 0.02f), pin);

                for (int line = 0; line < 4; line++)
                    Bare(slip, "Zeile " + line, new Vector3(line == 3 ? -0.04f : 0f, 0.07f - line * 0.05f, -0.004f),
                         new Vector3(line == 3 ? 0.1f : 0.18f, line == 0 ? 0.022f : 0.01f, 0.004f), ink);
            }

            var board = plate.AddComponent<Noticeboard>();
            board.Named = id;
        }

        /// <summary>A box that is only there to be looked at.</summary>
        static void Bare(Transform parent, string name, Vector3 at, Vector3 size, Material material)
        {
            var box = Box(parent, name, at, size, material);
            Object.Destroy(box.GetComponent<Collider>());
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
            var grove = forest.gameObject.AddComponent<Grove>();

            // The wind has to be there before the first tree, or the first tree stands still.
            if (Wind.Instance == null) forest.gameObject.AddComponent<Wind>();
            Wind.Clear();

            var runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Company == null) return;

            // The wood is laid out in the core, out of the seed, so every machine in the
            // game agrees about where it stands. Here it only gets built.
            var spots = runtime.Company.Forest.Spots;
            for (int i = 0; i < spots.Count; i++) grove.Plant(spots[i]);

            var stands = runtime.Company.Forest.Stands;

            for (int s = 0; s < stands.Count; s++)
            {
                if (stands[s].Woods.Count > 0) Landing(forest, stands[s]);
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
                if (OnAPlace(at.x, at.z, 1f)) continue;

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
                var at = new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);

                if (OnAPlace(at.x, at.z, 1f)) continue;

                Meshes.Shape(low, "Stumpf", Meshes.Trunk(0.9f), at,
                             new Vector3(0.5f, 0.4f, 0.5f), Materials.Bark);
            }

            // The far wood: a ring of trees between the sectors and the range. Two shapes
            // each, a trunk and a crown, because a ring of crowns floating over the meadow
            // was the one thing everybody saw. Not fellable, but solid: nobody walks through
            // eighty trees and still believes in the wood.
            for (int i = 0; i < 80; i++)
            {
                float angle = i / 80f * Mathf.PI * 2f + Random.Range(-0.03f, 0.03f);
                float distance = Random.Range(52f, 64f);
                float tall = Random.Range(5f, 9f);
                bool fir = i % 2 == 0;

                var at = new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
                int shade = (i * 7) % Materials.Shades;

                Meshes.Shape(low, "Fernstamm", Meshes.Trunk(0.5f), at,
                                         new Vector3(0.5f, tall * 0.75f, 0.5f),
                                         Materials.BarkOf(shade));

                // The scale sits on the shape, so the hitbox goes on a holder of its own and
                // keeps the measurements of a trunk instead of the measurements of a mesh
                // that was pulled into shape.
                var stem = new GameObject("Fernstamm fest");
                stem.transform.SetParent(low, false);
                stem.transform.localPosition = at;

                var hitbox = stem.AddComponent<CapsuleCollider>();
                hitbox.center = new Vector3(0f, tall * 0.375f, 0f);
                hitbox.height = tall * 0.75f;
                hitbox.radius = 0.26f;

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

            Backdrop(low);
            Meadow(low);
        }

        /// <summary>
        /// A second and a third row behind the far wood, where nobody gets close enough to
        /// see that they are one single mesh. This is what makes a wood out of a row of trees.
        /// </summary>
        static void Backdrop(Transform low)
        {
            var firs = new List<CombineInstance>();
            var broad = new List<CombineInstance>();

            for (int i = 0; i < 260; i++)
            {
                float angle = i / 260f * Mathf.PI * 2f + Random.Range(-0.02f, 0.02f);
                float distance = Random.Range(64f, 82f);
                float tall = Random.Range(7f, 13f);

                var at = new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
                var turn = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

                if (i % 3 != 0)
                {
                    for (int skirt = 0; skirt < 3; skirt++)
                        firs.Add(Meshes.Placed(Meshes.Cone(),
                                 at + new Vector3(0f, tall * (0.12f + skirt * 0.24f), 0f), turn,
                                 new Vector3(tall * (0.56f - skirt * 0.13f), tall * 0.42f,
                                             tall * (0.56f - skirt * 0.13f))));
                }
                else
                {
                    broad.Add(Meshes.Placed(Meshes.Lump(300 + i % 20, 0.22f),
                              at + new Vector3(0f, tall * 0.46f, 0f), turn,
                              new Vector3(tall * 0.7f, tall * 0.8f, tall * 0.7f)));
                }
            }

            Meshes.Shape(low, "Hinterwald Nadel", Meshes.Weld("hinterwald_nadel", firs), Vector3.zero,
                         Vector3.one, Materials.Foliage(true, 2));
            Meshes.Shape(low, "Hinterwald Laub", Meshes.Weld("hinterwald_laub", broad), Vector3.zero,
                         Vector3.one, Materials.Foliage(false, 1));
        }

        /// <summary>
        /// Grass, flowers and knee high firs, so the meadow is not a green table. All of it is
        /// welded into a handful of meshes and none of it is solid.
        /// </summary>
        static void Meadow(Transform low)
        {
            const int plots = 6;

            for (int plot = 0; plot < plots; plot++)
            {
                var tufts = new List<CombineInstance>();

                for (int i = 0; i < 420; i++)
                {
                    float angle = (plot + Random.value) / plots * Mathf.PI * 2f;
                    float distance = Mathf.Sqrt(Random.Range(36f, 1500f));
                    var at = new Vector3(Mathf.Cos(angle) * distance, -0.05f, Mathf.Sin(angle) * distance);
                    if (Trodden(at)) continue;

                    float high = Random.Range(0.14f, 0.34f);
                    tufts.Add(Meshes.Placed(Meshes.Tuft(i % 6), at,
                                            Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                                            new Vector3(high * 1.7f, high, high * 1.7f)));
                }

                var grass = Meshes.Shape(low, "Gras " + plot, Meshes.Weld("gras_" + plot, tufts),
                                         Vector3.zero, Vector3.one, Materials.Tuft(plot));
                grass.GetComponent<MeshRenderer>().shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            for (int i = 0; i < 46; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float distance = Random.Range(12f, 46f);
                var at = new Vector3(Mathf.Cos(angle) * distance, -0.05f, Mathf.Sin(angle) * distance);
                if (Trodden(at)) continue;

                float tall = Random.Range(0.6f, 1.2f);
                for (int skirt = 0; skirt < 2; skirt++)
                    Meshes.Shape(low, "Jungfichte", Meshes.Cone(),
                                 at + new Vector3(0f, tall * (0.05f + skirt * 0.38f), 0f),
                                 new Vector3(tall * (0.75f - skirt * 0.25f), tall * 0.62f,
                                             tall * (0.75f - skirt * 0.25f)),
                                 Materials.Foliage(true, i));
            }
        }

        /// <summary>Where people walk and lorries turn, nothing grows.</summary>
        static bool Trodden(Vector3 at)
        {
            if (Mathf.Abs(at.x) < 2.8f && at.z < 0f && at.z > -19f) return true;
            if (Mathf.Abs(at.x) < 7f && at.z < 0f && at.z > -9f) return true;

            return OnAPlace(at.x, at.z, 0.6f);
        }

        /// <summary>
        /// The trunk and what grows on it, one build for every kind of wood. Returns how thick
        /// the trunk came out.
        /// </summary>
        static float Crown(Transform tree, float height, string woodId)
        {
            int shade = Random.Range(0, 3);
            var bark = Materials.BarkFor(woodId);

            switch (woodId)
            {
                case "spruce":
                {
                    // A steeple: skirts from the knee up, close together, each narrower.
                    float thick = Stem(tree, height, 0.32f, 0.46f, 0.4f, bark);
                    int skirts = Random.Range(5, 7);
                    float spread = Random.Range(2.5f, 3.1f);

                    for (int i = 0; i < skirts; i++)
                    {
                        float share = i / (float)skirts;
                        float wide = spread * (1f - share * 0.8f);

                        Meshes.Shape(tree, "Krone " + i, Meshes.Cone(),
                                     new Vector3(0f, height * (0.16f + share * 0.92f), 0f),
                                     new Vector3(wide, height * Random.Range(0.27f, 0.33f), wide),
                                     Materials.LeavesFor(woodId, shade));
                    }

                    return thick;
                }

                case "pine":
                {
                    // A bare red mast with a few flat clouds right at the top.
                    float thick = Stem(tree, height * 1.12f, 0.3f, 0.42f, 0.6f, bark);

                    for (int i = 0; i < 4; i++)
                    {
                        float turn = i * 2.4f + Random.Range(-0.4f, 0.4f);
                        float out_ = i == 3 ? 0f : Random.Range(0.5f, 0.95f);
                        float wide = Random.Range(1.5f, 2.2f);

                        Puff(tree, i, new Vector3(Mathf.Cos(turn) * out_, height * (0.88f + i * 0.085f),
                                                  Mathf.Sin(turn) * out_),
                             new Vector3(wide, wide * 0.38f, wide), woodId, shade + i);
                    }

                    Boughs(tree, 2, height * 0.72f, height * 0.86f, 0.8f, 1.1f, 58f, 74f, thick * 0.3f, bark);
                    return thick;
                }

                case "birch":
                {
                    // Slender and white, with a narrow light crown that hangs down the sides.
                    float thick = Stem(tree, height, 0.2f, 0.28f, 0.5f, bark);
                    int puffs = Random.Range(6, 8);

                    for (int i = 0; i < puffs; i++)
                    {
                        float share = i / (float)(puffs - 1);
                        float turn = i * 2.1f + Random.Range(-0.3f, 0.3f);
                        float side = Mathf.Lerp(0.62f, 0f, share);
                        float wide = Mathf.Lerp(1.05f, 0.75f, share);

                        Puff(tree, i, new Vector3(Mathf.Cos(turn) * side, height * Mathf.Lerp(0.56f, 1.14f, share),
                                                  Mathf.Sin(turn) * side),
                             new Vector3(wide, wide * 1.5f, wide), woodId, shade + i);
                    }

                    return thick;
                }

                case "beech":
                {
                    // Smooth and grey, under one big closed dome.
                    float thick = Stem(tree, height, 0.44f, 0.58f, 0.62f, bark);
                    float size = Random.Range(3.1f, 3.7f);

                    Puff(tree, 0, new Vector3(0f, height * 1.02f, 0f), new Vector3(size, size * 0.95f, size), woodId, shade);
                    Puff(tree, 1, new Vector3(0.5f, height * 0.84f, 0.3f), new Vector3(size * 0.86f, size * 0.6f, size * 0.86f), woodId, shade);
                    Puff(tree, 2, new Vector3(-0.5f, height * 0.88f, -0.4f), new Vector3(size * 0.8f, size * 0.6f, size * 0.8f), woodId, shade + 1);
                    return thick;
                }

                case "oak":
                {
                    // Short, thick and spread out: heavy arms carrying one lump each.
                    float thick = Stem(tree, height * 0.86f, 0.62f, 0.78f, 0.6f, bark);
                    int arms = 5;

                    for (int i = 0; i < arms; i++)
                    {
                        float turn = i * 360f / arms + Random.Range(-16f, 16f);
                        float tilt = Random.Range(52f, 66f);
                        float far = Random.Range(1.6f, 2.0f);
                        float up = height * Random.Range(0.5f, 0.62f);

                        var arm = Meshes.Shape(tree, "Ast " + i, Meshes.Trunk(0.5f), new Vector3(0f, up, 0f),
                                               new Vector3(thick * 0.42f, far, thick * 0.42f), bark);
                        arm.transform.localRotation = Quaternion.Euler(0f, turn, tilt);

                        var tip = arm.transform.localRotation * new Vector3(0f, far, 0f);
                        float wide = Random.Range(1.7f, 2.2f);
                        Puff(tree, i, tip + new Vector3(0f, up + 0.25f, 0f),
                             new Vector3(wide, wide * 0.72f, wide), woodId, shade + i);
                    }

                    Puff(tree, arms, new Vector3(0f, height * 0.98f, 0f), new Vector3(2.6f, 1.7f, 2.6f), woodId, shade);
                    return thick;
                }

                case "ash":
                {
                    // Tall, with steep arms and air between the lumps they end in.
                    float thick = Stem(tree, height * 1.05f, 0.34f, 0.46f, 0.55f, bark);

                    for (int i = 0; i < 4; i++)
                    {
                        float turn = i * 90f + Random.Range(-20f, 20f);
                        float up = height * (0.52f + i * 0.07f);
                        float far = Random.Range(1.9f, 2.4f);

                        var arm = Meshes.Shape(tree, "Ast " + i, Meshes.Trunk(0.4f), new Vector3(0f, up, 0f),
                                               new Vector3(thick * 0.36f, far, thick * 0.36f), bark);
                        arm.transform.localRotation = Quaternion.Euler(0f, turn, Random.Range(28f, 38f));

                        var tip = arm.transform.localRotation * new Vector3(0f, far, 0f);
                        float wide = Random.Range(1.05f, 1.35f);
                        Puff(tree, i, tip + new Vector3(0f, up, 0f), new Vector3(wide, wide * 1.15f, wide), woodId, shade + i);
                    }

                    Puff(tree, 4, new Vector3(0f, height * 1.16f, 0f), new Vector3(1.4f, 1.7f, 1.4f), woodId, shade);
                    return thick;
                }

                case "walnut":
                {
                    // Nearly black, forked low, under a loose yellow green ball with nuts in it.
                    float thick = Stem(tree, height * 0.72f, 0.46f, 0.58f, 0.7f, bark);
                    Boughs(tree, 3, height * 0.6f, height * 0.7f, 1.4f, 1.8f, 34f, 48f, thick * 0.5f, bark);

                    float size = Random.Range(2.5f, 3f);
                    for (int i = 0; i < 4; i++)
                    {
                        float turn = i * Mathf.PI * 0.5f + Random.Range(-0.3f, 0.3f);
                        Puff(tree, i, new Vector3(Mathf.Cos(turn) * 0.95f, height * 0.94f + (i % 2) * 0.4f, Mathf.Sin(turn) * 0.95f),
                             new Vector3(size * 0.8f, size * 0.66f, size * 0.8f), woodId, shade + i);
                    }

                    var nut = Materials.Flat("walnut_nut", new Color(0.62f, 0.76f, 0.28f), 0.25f);
                    for (int i = 0; i < 9; i++)
                    {
                        float turn = i * 2.4f;
                        Meshes.Shape(tree, "Nuss " + i, Meshes.Lump(3, 0.05f),
                                     new Vector3(Mathf.Cos(turn) * 1.75f, height * (0.82f + (i % 3) * 0.1f), Mathf.Sin(turn) * 1.75f),
                                     Vector3.one * 0.19f, nut);
                    }

                    return thick;
                }

                case "teak":
                {
                    // Straight and pale, a rust coloured crown up high and cream flowers on it.
                    float thick = Stem(tree, height * 1.1f, 0.38f, 0.48f, 0.78f, bark);

                    for (int i = 0; i < 5; i++)
                    {
                        float turn = i * 1.3f;
                        float side = i == 4 ? 0f : 0.85f;
                        float wide = Random.Range(1.3f, 1.7f);
                        var at = new Vector3(Mathf.Cos(turn) * side, height * (i == 4 ? 1.24f : 1.02f + (i % 2) * 0.07f), Mathf.Sin(turn) * side);

                        Puff(tree, i, at, new Vector3(wide, wide * 0.8f, wide), woodId, shade + i);
                        Meshes.Shape(tree, "Bluete " + i, Meshes.Lump(i + 5),
                                     at + new Vector3(0f, wide * 0.36f, 0f), new Vector3(0.6f, 0.26f, 0.6f),
                                     Materials.Flat("teak_flower", new Color(0.93f, 0.89f, 0.72f), 0.05f));
                    }

                    return thick;
                }

                default:
                {
                    float thick = Stem(tree, height, 0.3f, 0.5f, 0.55f, bark);
                    Puff(tree, 0, new Vector3(0f, height, 0f), Vector3.one * 2.6f, woodId, shade);
                    return thick;
                }
            }
        }

        static float Stem(Transform tree, float height, float from, float to, float top, Material bark)
        {
            float thick = Random.Range(from, to);
            Meshes.Shape(tree, "Stamm", Meshes.Trunk(top), Vector3.zero,
                         new Vector3(thick, height, thick), bark);
            return thick;
        }

        /// <summary>One mass of leaves.</summary>
        static void Puff(Transform tree, int number, Vector3 at, Vector3 size, string woodId, int shade)
        {
            var puff = Meshes.Shape(tree, "Krone " + number, Meshes.Lump(Random.Range(0, 40)), at,
                                    size * Random.Range(0.93f, 1.07f), Materials.LeavesFor(woodId, shade));
            puff.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        }

        /// <summary>Branches at their own angles: a pair at one height looks like a mast.</summary>
        static void Boughs(Transform tree, int many, float low, float high, float shortest, float longest,
                           float steep, float flat, float thick, Material bark)
        {
            for (int i = 0; i < many; i++)
            {
                var bough = Meshes.Shape(tree, "Ast " + i, Meshes.Trunk(0.4f),
                                         new Vector3(0f, Random.Range(low, high), 0f),
                                         new Vector3(thick, Random.Range(shortest, longest), thick), bark);
                bough.transform.localRotation = Quaternion.Euler(0f, i * 360f / many + Random.Range(-30f, 30f),
                                                                 Random.Range(steep, flat));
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

            // Bark, crown and build all come from the wood, so a birch can be told from a
            // beech before anybody has walked over to it. Within that every tree draws its own
            // numbers, and no two stand alike in a row.
            float thick = Crown(tree, height, woodId);

            // Nothing in a wood stands perfectly straight, and some lean more than others.
            float lean = Random.value < 0.25f ? 7f : 3f;
            tree.localRotation = Quaternion.Euler(Random.Range(-lean, lean), Random.Range(0f, 360f),
                                                  Random.Range(-lean, lean));

            Wind.Take(tree, height);

            // A trunk you can walk through is scenery. This one stops the player, catches the
            // axe and grows with the sapling, because it sits on the tree itself.
            var solid = tree.gameObject.AddComponent<CapsuleCollider>();
            solid.center = new Vector3(0f, height / 2f, 0f);
            solid.height = height;
            solid.radius = Mathf.Max(thick * 0.5f, 0.22f);

            var mark = tree.gameObject.AddComponent<TreeShape>();
            mark.Height = height;
            mark.WoodId = woodId;
            if (!string.IsNullOrEmpty(sectorId)) mark.SectorId = sectorId;
            if (!string.IsNullOrEmpty(standId)) mark.StandId = standId;
            return tree;
        }

        /// <summary>Turns a grown tree into one that can be felled.</summary>
        public static FellableTree MakeFellable(Transform tree, string id)
        {
            var shape = tree.GetComponent<TreeShape>();
            float height = shape != null ? shape.Height : 6f;

            var fellable = tree.gameObject.AddComponent<FellableTree>();
            fellable.NetId = id;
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
