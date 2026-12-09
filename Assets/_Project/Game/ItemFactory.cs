using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// Builds a carryable thing out of primitives. Shape comes from the item, colour from the
    /// wood. Real meshes replace this later without touching anything that calls it.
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

            PrimitiveType shape;
            Vector3 size;
            switch (key.ItemId)
            {
                case "log": shape = PrimitiveType.Cylinder; size = new Vector3(0.34f, 1.1f, 0.34f); break;
                case "billet": shape = PrimitiveType.Cube; size = new Vector3(0.12f, 0.12f, 1.0f); break;
                case "blank": shape = PrimitiveType.Cube; size = new Vector3(0.05f, 0.05f, 0.3f); break;
                case "dowel_8x40": shape = PrimitiveType.Cylinder; size = new Vector3(0.04f, 0.1f, 0.04f); break;
                default: shape = PrimitiveType.Cube; size = new Vector3(0.25f, 0.25f, 0.25f); break;
            }

            var go = GameObject.CreatePrimitive(shape);
            go.name = "Item_" + key;
            go.transform.localScale = size;
            go.transform.position = position;
            if (parent != null) go.transform.SetParent(parent, true);

            var wood = content != null ? content.Wood(key.WoodId) : null;
            var material = wood != null
                ? Materials.FromHex("wood_" + wood.Id, wood.ColorHex)
                : Materials.Wood;
            go.GetComponent<Renderer>().sharedMaterial = material;

            var item = go.AddComponent<CarryableItem>();
            item.Key = key;
            item.DisplayName = content != null ? content.DisplayName(key) : key.ItemId;
            item.Heavy = def != null && def.Heavy;
            item.Mass = def != null ? Mathf.Max(0.4f, def.Weight * 0.8f) : 1f;
            return item;
        }
    }
}
