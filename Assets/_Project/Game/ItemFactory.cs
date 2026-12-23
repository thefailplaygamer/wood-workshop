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
        /// <summary>Puts a thing down where the floor actually is, so nothing hangs in the air.</summary>
        public static CarryableItem SpawnOnGround(ItemKey key, Vector3 around, Transform parent = null)
        {
            Vector3 at = around;
            RaycastHit hit;
            if (Physics.Raycast(around + Vector3.up * 2f, Vector3.down, out hit, 6f))
                at = hit.point + Vector3.up * 0.25f;

            var item = Spawn(key, at, parent);
            item.MakePhysical(Vector3.zero, Random.insideUnitSphere * 0.8f);
            return item;
        }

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
            Build(key.ItemId, go.transform, material, out size, out inHand);

            var box = go.AddComponent<BoxCollider>();
            box.size = size;

            var item = go.AddComponent<CarryableItem>();
            item.Key = key;
            item.DisplayName = content != null ? content.DisplayName(key) : key.ItemId;
            item.Heavy = def != null && def.Heavy;
            item.Mass = def != null ? Mathf.Max(0.4f, def.Weight * 0.8f) : 1f;
            item.HoldRotation = inHand;
            item.Girth = size.magnitude * 0.5f;
            return item;
        }

        /// <summary>
        /// The parts of one item. Returns the box that holds them all and the angle it sits at
        /// in the hand, because a tool is held differently from a plank.
        /// </summary>
        static void Build(string itemId, Transform root, Material wood,
                          out Vector3 size, out Quaternion inHand)
        {
            // Wood lies across the arms, tools point the way they are used.
            inHand = Quaternion.Euler(0f, 0f, 90f);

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

                Part(root, PrimitiveType.Cube, Materials.DarkWood, Vector3.zero,
                     new Vector3(wide, wide, along));

                // The band across it, so a carton is not just a box.
                Part(root, PrimitiveType.Cube, Materials.Metal, Vector3.zero,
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

                Part(root, PrimitiveType.Cube, wood, new Vector3(0f, 0.16f, 0f),
                     new Vector3(wide, 0.34f, along * 0.94f));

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
                    Part(root, PrimitiveType.Cylinder, wood, Vector3.zero,
                         new Vector3(0.34f, 0.55f, 0.34f), Quaternion.Euler(90f, 0f, 0f));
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
                    Part(root, PrimitiveType.Cube, Materials.DarkWood, new Vector3(0f, 0f, 0.02f),
                         new Vector3(0.045f, 0.045f, 0.62f));
                    Part(root, PrimitiveType.Cube, Materials.Metal, new Vector3(0.05f, 0f, 0.3f),
                         new Vector3(0.14f, 0.1f, 0.06f));
                    Part(root, PrimitiveType.Cube, Materials.Metal, new Vector3(0.13f, 0f, 0.3f),
                         new Vector3(0.05f, 0.06f, 0.09f));
                    size = new Vector3(0.2f, 0.1f, 0.66f);
                    inHand = Quaternion.Euler(-18f, 0f, 0f);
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
            var runtime = GameRuntime.Instance;
            var content = runtime != null ? runtime.Content : null;

            var wood = content != null ? content.Wood(key.WoodId) : null;
            var material = wood != null
                ? Materials.FromHex("wood_" + wood.Id, wood.ColorHex)
                : Materials.Wood;

            var go = new GameObject("Stueck");
            go.transform.SetParent(parent, false);

            Vector3 size;
            Quaternion inHand;
            Build(key.ItemId, go.transform, material, out size, out inHand);

            float longest = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            if (longest > fit && longest > 0f) go.transform.localScale = Vector3.one * (fit / longest);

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
