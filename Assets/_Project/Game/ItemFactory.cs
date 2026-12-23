using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// Builds a carryable thing out of primitives. Shape comes from the item, colour from the
    /// wood. Real meshes replace this later without touching anything that calls it.
    ///
    /// A piece is a parent with its parts under it and one box collider around the whole thing.
    /// That way an axe can be a shaft and a head instead of a block that happens to be called
    /// an axe.
    /// </summary>
    public static class ItemFactory
    {
        public static CarryableItem Spawn(ItemKey key, Vector3 position, Transform parent = null)
        {
            var runtime = GameRuntime.Instance;
            var content = runtime != null ? runtime.Content : null;
            var def = content != null ? content.Item(key.ItemId) : null;

            var go = new GameObject("Item_" + key);
            go.transform.position = position;
            if (parent != null) go.transform.SetParent(parent, true);

            var wood = content != null ? content.Wood(key.WoodId) : null;
            var material = wood != null
                ? Materials.FromHex("wood_" + wood.Id, wood.ColorHex)
                : Materials.Wood;

            Vector3 size;
            Quaternion inHand;
            Build(key, go.transform, material, out size, out inHand);

            var box = go.AddComponent<BoxCollider>();
            box.size = size;

            var item = go.AddComponent<CarryableItem>();
            item.Key = key;
            item.DisplayName = content != null ? content.DisplayName(key) : key.ItemId;
            item.Heavy = def != null && def.Heavy;
            item.Mass = def != null ? Mathf.Max(0.4f, def.Weight * 0.8f) : 1f;
            item.HoldRotation = inHand;
            item.Girth = size.magnitude * 0.5f;
            item.Size = size;
            item.OneHand = inHand != Lying;
            return item;
        }

        /// <summary>How wood sits in the hand. Anything held another way is a tool.</summary>
        static readonly Quaternion Lying = Quaternion.Euler(0f, 0f, 90f);

        /// <summary>The turn that puts the longer side across the arms.</summary>
        public static Quaternion Across(Vector3 size) =>
            size.z > size.x ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;

        /// <summary>The box around a thing once it lies like that.</summary>
        public static Vector3 Turned(Vector3 size) =>
            size.z > size.x ? new Vector3(size.z, size.y, size.x) : size;

        /// <summary>
        /// An armful of something: a few pieces stacked up, lying across. For somebody who
        /// carries twenty at a time, where one box would say nothing about what it is.
        /// Returns how big the whole armful is.
        /// </summary>
        public static Vector3 Armful(ItemKey key, int count, Transform parent)
        {
            Vector3 one = Vector3.zero;
            int rows = 1, high = 1;

            for (int i = 0; i < 6; i++)
            {
                if (i > 0 && i >= count) break;

                Vector3 size;
                var piece = Look(key, parent, 1.1f, out size);
                piece.localRotation = Across(size);

                if (i == 0)
                {
                    one = Turned(size);

                    // Thin things come in three rows of two, thick ones alone.
                    if (one.z < 0.1f) { rows = 3; high = 2; }
                    else if (one.z < 0.16f) { rows = 2; high = 2; }
                }

                if (i >= rows * high)
                {
                    Object.Destroy(piece.gameObject);
                    break;
                }

                int row = i % rows, layer = i / rows;
                float shift = (Mathf.Min(rows, count) - 1) * 0.5f;
                piece.localPosition = new Vector3(0f, layer * one.y, (row - shift) * one.z);
            }

            int wide = Mathf.Min(rows, Mathf.Max(1, count));
            return new Vector3(one.x, one.y, one.z * wide);
        }

        /// <summary>
        /// The parts of one item. Returns the box that holds them all and the angle it sits at
        /// in the hand, because a tool is held differently from a plank.
        /// </summary>
        static void Build(ItemKey key, Transform root, Material wood,
                          out Vector3 size, out Quaternion inHand)
        {
            string itemId = key.ItemId;

            // Wood lies across the arms, tools point the way they are used.
            inHand = Lying;

            // A dowel is a dowel in every size, and the size is what you see. The numbers come
            // out of sizes.json, so a size nobody has drawn yet still looks like itself.
            var runtime = GameRuntime.Instance;
            var known = runtime != null && runtime.Content != null ? runtime.Content.Item(itemId) : null;
            var shape = known != null ? runtime.Content.Size(known.Size) : null;

            if (shape != null && known.Family == "dowel")
            {
                float thick = shape.Diameter * 0.005f;
                float along = shape.Length * 0.005f;

                Part(root, PrimitiveType.Cylinder, wood, Vector3.zero,
                     new Vector3(thick, along / 2f, thick), Quaternion.Euler(90f, 0f, 0f));

                size = new Vector3(thick, thick, along);
                return;
            }

            if (shape != null && known.Family == "carton")
            {
                float along = shape.Length * 0.005f + 0.1f;
                float wide = shape.Diameter * 0.005f * 9f;

                Part(root, PrimitiveType.Cube, Materials.Cardboard, Vector3.zero,
                     new Vector3(wide, wide, along));

                // The tape across it, so a carton is not just a box.
                Part(root, PrimitiveType.Cube, Materials.Flat("tape", new Color(0.8f, 0.7f, 0.5f), 0.5f), Vector3.zero,
                     new Vector3(wide * 1.04f, wide * 0.12f, along * 1.02f));

                size = new Vector3(wide, wide, along);
                return;
            }

            if (shape != null && known.Family == "pallet")
            {
                float along = shape.Length * 0.005f + 0.3f;
                float wide = shape.Diameter * 0.005f * 20f;

                // Three boards and the load on top, which is what a pallet looks like from afar.
                for (int i = -1; i <= 1; i++)
                    Part(root, PrimitiveType.Cube, Materials.DarkWood,
                         new Vector3(i * wide * 0.36f, -0.06f, 0f),
                         new Vector3(wide * 0.26f, 0.1f, along));

                // Four cartons and the wood of what is in them as a label on the front.
                for (int i = 0; i < 4; i++)
                    Part(root, PrimitiveType.Cube, Materials.Cardboard,
                         new Vector3((i % 2 - 0.5f) * wide * 0.5f, 0.16f, (i / 2 - 0.5f) * along * 0.47f),
                         new Vector3(wide * 0.485f, 0.34f, along * 0.455f));

                Part(root, PrimitiveType.Cube, wood, new Vector3(0f, 0.18f, 0f),
                     new Vector3(wide * 0.5f, 0.14f, along * 0.94f));

                size = new Vector3(wide, 0.5f, along);
                return;
            }

            if (shape != null && known.Family == "bundle")
            {
                float thick = shape.Diameter * 0.005f;
                float along = shape.Length * 0.005f;
                float wide = thick * 3.4f;

                for (int i = -1; i <= 1; i++)
                    Part(root, PrimitiveType.Cylinder, wood, new Vector3(i * thick * 1.1f, 0f, 0f),
                         new Vector3(wide / 2.6f, along / 2f, wide / 2.6f), Quaternion.Euler(90f, 0f, 0f));

                // The band around the middle, which is what makes it a bundle and not a pile.
                Part(root, PrimitiveType.Cube, Materials.DarkWood, Vector3.zero,
                     new Vector3(wide * 1.15f, wide * 1.15f, along * 0.18f));

                size = new Vector3(wide * 1.2f, wide * 1.2f, along);
                return;
            }

            switch (itemId)
            {
                case "log":
                    // Bark around it and the cut wood at both ends, which is where a spruce
                    // and an oak can be told apart.
                    Part(root, PrimitiveType.Cylinder, Materials.BarkFor(key.WoodId), Vector3.zero,
                         new Vector3(0.34f, 0.54f, 0.34f), Quaternion.Euler(90f, 0f, 0f));
                    Part(root, PrimitiveType.Cylinder, wood, Vector3.zero,
                         new Vector3(0.3f, 0.55f, 0.3f), Quaternion.Euler(90f, 0f, 0f));
                    size = new Vector3(0.34f, 0.34f, 1.1f);
                    return;

                case "billet":
                    Part(root, PrimitiveType.Cube, wood, Vector3.zero, new Vector3(0.12f, 0.12f, 1f));
                    size = new Vector3(0.12f, 0.12f, 1f);
                    return;

                case "blank":
                    Part(root, PrimitiveType.Cube, wood, Vector3.zero, new Vector3(0.05f, 0.05f, 0.3f));
                    size = new Vector3(0.05f, 0.05f, 0.3f);
                    return;

                case "axe":
                    // Shaft forward, head across the far end, like it hangs from a hand.
                    // Painted down to the bright edge, so it reads as an axe from any side.
                    Part(root, PrimitiveType.Cube, Materials.Wood, new Vector3(0f, 0f, 0.02f),
                         new Vector3(0.04f, 0.05f, 0.62f));
                    Part(root, PrimitiveType.Cube, Materials.Rubber, new Vector3(0f, 0f, -0.24f),
                         new Vector3(0.046f, 0.056f, 0.14f));
                    Part(root, PrimitiveType.Cube, Materials.Rubber, new Vector3(-0.045f, 0f, 0.28f),
                         new Vector3(0.05f, 0.05f, 0.07f));
                    Part(root, PrimitiveType.Cube, Materials.Flat("axe_head", new Color(0.66f, 0.13f, 0.09f), 0.45f),
                         new Vector3(0.05f, 0f, 0.28f), new Vector3(0.15f, 0.042f, 0.1f));
                    Part(root, PrimitiveType.Cube, Materials.Flat("axe_edge", new Color(0.86f, 0.88f, 0.9f), 0.75f),
                         new Vector3(0.145f, 0f, 0.28f), new Vector3(0.05f, 0.02f, 0.17f));
                    size = new Vector3(0.24f, 0.06f, 0.66f);

                    // The edge looks down, the way somebody carries one who is about to use it.
                    inHand = Quaternion.Euler(-24f, 0f, -90f);
                    return;

                case "chisel":
                    Part(root, PrimitiveType.Cylinder, Materials.DarkWood, new Vector3(0f, 0f, -0.07f),
                         new Vector3(0.035f, 0.09f, 0.035f), Quaternion.Euler(90f, 0f, 0f));
                    Part(root, PrimitiveType.Cube, Materials.Metal, new Vector3(0f, 0f, 0.08f),
                         new Vector3(0.022f, 0.012f, 0.22f));
                    size = new Vector3(0.05f, 0.05f, 0.4f);
                    inHand = Quaternion.Euler(-10f, 0f, 0f);
                    return;

                case "handsaw":
                    Part(root, PrimitiveType.Cube, Materials.Metal, new Vector3(0f, 0.02f, 0.14f),
                         new Vector3(0.012f, 0.11f, 0.46f));
                    Part(root, PrimitiveType.Cube, Materials.DarkWood, new Vector3(0f, 0f, -0.14f),
                         new Vector3(0.04f, 0.13f, 0.12f));
                    size = new Vector3(0.05f, 0.16f, 0.6f);
                    inHand = Quaternion.Euler(-8f, 0f, 0f);
                    return;

                case "chainsaw":
                    Part(root, PrimitiveType.Cube, Materials.Flat("chainsaw", new Color(0.82f, 0.36f, 0.12f), 0.4f),
                         new Vector3(0f, 0f, -0.08f), new Vector3(0.14f, 0.18f, 0.3f));
                    Part(root, PrimitiveType.Cube, Materials.Metal, new Vector3(0f, -0.02f, 0.3f),
                         new Vector3(0.02f, 0.09f, 0.48f));
                    Part(root, PrimitiveType.Cylinder, Materials.Rubber, new Vector3(0f, 0.15f, 0f),
                         new Vector3(0.03f, 0.09f, 0.03f), Quaternion.Euler(0f, 0f, 90f));
                    Part(root, PrimitiveType.Cube, Materials.Rubber, new Vector3(0f, 0.02f, -0.29f),
                         new Vector3(0.04f, 0.12f, 0.14f));
                    size = new Vector3(0.18f, 0.24f, 0.84f);
                    inHand = Quaternion.Euler(-6f, 0f, 0f);
                    return;

                case "firewood":
                    for (int i = 0; i < 3; i++)
                        Part(root, PrimitiveType.Cube, wood,
                             new Vector3((i - 1) * 0.07f, i == 1 ? 0.07f : 0f, 0f),
                             new Vector3(0.08f, 0.08f, 0.32f), Quaternion.Euler(0f, (i - 1) * 7f, 45f));
                    size = new Vector3(0.24f, 0.18f, 0.32f);
                    return;

                case "offcut":
                    Part(root, PrimitiveType.Cube, wood, new Vector3(-0.03f, 0f, 0f),
                         new Vector3(0.05f, 0.05f, 0.12f), Quaternion.Euler(0f, 20f, 0f));
                    Part(root, PrimitiveType.Cube, wood, new Vector3(0.04f, 0f, 0.02f),
                         new Vector3(0.05f, 0.05f, 0.08f), Quaternion.Euler(0f, -35f, 0f));
                    size = new Vector3(0.16f, 0.06f, 0.16f);
                    return;

                case "sawdust":
                    // A sack of it, because a heap does not lie in anybody's hand.
                    Part(root, PrimitiveType.Sphere, Materials.Apron, Vector3.zero, new Vector3(0.24f, 0.28f, 0.24f));
                    Part(root, PrimitiveType.Cylinder, Materials.Apron, new Vector3(0f, 0.15f, 0f),
                         new Vector3(0.08f, 0.04f, 0.08f));
                    size = new Vector3(0.24f, 0.32f, 0.24f);
                    return;

                case "briquette":
                    Part(root, PrimitiveType.Cylinder, Materials.DarkWood, Vector3.zero,
                         new Vector3(0.09f, 0.14f, 0.09f), Quaternion.Euler(90f, 0f, 0f));
                    size = new Vector3(0.09f, 0.09f, 0.28f);
                    return;

                default:
                    Part(root, PrimitiveType.Cube, wood, Vector3.zero, new Vector3(0.25f, 0.25f, 0.25f));
                    size = new Vector3(0.25f, 0.25f, 0.25f);
                    return;
            }
        }

        /// <summary>
        /// The look of a thing and nothing else: no body, no hitbox, nothing anybody can pick
        /// up. For the parcels on a belt, where fifty pieces ride past and none of them is an
        /// object. The shape keeps its proportions, so a log reads as a log and a dowel as a
        /// dowel, and only the longest side is held to a size.
        /// </summary>
        public static Transform Look(ItemKey key, Transform parent, float fit)
        {
            Vector3 size;
            return Look(key, parent, fit, out size);
        }

        public static Transform Look(ItemKey key, Transform parent, float fit, out Vector3 size)
        {
            var runtime = GameRuntime.Instance;
            var content = runtime != null ? runtime.Content : null;

            var wood = content != null ? content.Wood(key.WoodId) : null;
            var material = wood != null
                ? Materials.FromHex("wood_" + wood.Id, wood.ColorHex)
                : Materials.Wood;

            var go = new GameObject("Stueck");
            go.transform.SetParent(parent, false);

            Quaternion inHand;
            Build(key, go.transform, material, out size, out inHand);

            float longest = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            if (longest > fit && longest > 0f)
            {
                go.transform.localScale = Vector3.one * (fit / longest);
                size *= fit / longest;
            }

            return go.transform;
        }

        static void Part(Transform root, PrimitiveType shape, Material material,
                         Vector3 at, Vector3 size, Quaternion? turn = null)
        {
            var go = GameObject.CreatePrimitive(shape);
            go.name = "Teil";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(root, false);
            go.transform.localPosition = at;
            go.transform.localRotation = turn ?? Quaternion.identity;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;

            // A dowel is a handspan long, so the grain has to be tighter on it than on a wall.
            Materials.Tile(go, size, 3f);
        }
    }
}
