using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// A symbol per item, drawn from rectangles in the colour of its wood. Placeholder art, but
    /// a shape and a colour are read faster than a word, and a slot full of text tells you
    /// nothing at a glance.
    /// </summary>
    public static class ItemIcon
    {
        /// <summary>Whatever can fill a rectangle in a colour. The element does the painting.</summary>
        public interface ISink
        {
            void Fill(Rect rect, Color colour);
        }

        static ISink _into;

        static void Put(Rect rect, Color colour)
        {
            if (_into != null) _into.Fill(rect, colour);
        }

        public static void Paint(ISink into, Rect box, ItemKey key, ContentDatabase content)
        {
            _into = into;
            if (string.IsNullOrEmpty(key.ItemId)) return;

            Color wood = Colour(key, content);
            Color dark = wood * 0.62f;
            dark.a = 1f;
            Color light = Color.Lerp(wood, Color.white, 0.3f);

            // A square to draw in, centred, so a wide slot does not stretch the symbol.
            float size = Mathf.Min(box.width, box.height);
            var area = new Rect(box.center.x - size / 2f, box.center.y - size / 2f, size, size);

            // Everything that comes in sizes gets the symbol of its family, so a new size in
            // the file needs no new icon here.
            var known = content != null ? content.Item(key.ItemId) : null;

            string family = known != null ? known.Family : null;

            if (family == "dowel") Dowels(area, wood, dark, light);
            else if (family == "bundle") Bundle(area, wood, dark);
            else if (family == "carton") Block(area, 0.72f, 0.6f, dark, dark * 0.8f, wood);
            else if (family == "pallet") Block(area, 0.86f, 0.74f, wood, dark, light);
            else switch (key.ItemId)
            {
                case "log": Log(area, wood, dark); break;
                case "billet": Block(area, 0.62f, 0.44f, wood, dark, light); break;
                case "blank": Block(area, 0.26f, 0.68f, wood, dark, light); break;
                case "offcut": Wedge(area, wood, dark); break;
                case "firewood": Bundle(area, wood, dark); break;
                case "sawdust": Heap(area, wood, dark); break;
                case "axe": Axe(area); break;
                case "chisel": Chisel(area); break;
                case "handsaw": Saw(area); break;
                default: Block(area, 0.5f, 0.5f, wood, dark, light); break;
            }

            if (key.Quality == Quality.Sanded || key.Quality == Quality.Waxed)
                Put(new Rect(area.x + size * 0.08f, area.y + size * 0.08f, size * 0.1f, size * 0.1f),
                          new Color(1f, 0.95f, 0.7f, 0.9f));
        }

        static readonly Color Steel = new Color(0.72f, 0.74f, 0.78f);
        static readonly Color Grip = new Color(0.55f, 0.38f, 0.22f);

        static void Axe(Rect a)
        {
            Put(new Rect(a.center.x - a.width * 0.04f, a.y + a.height * 0.2f,
                               a.width * 0.08f, a.height * 0.62f), Grip);
            Put(new Rect(a.center.x - a.width * 0.26f, a.y + a.height * 0.2f,
                               a.width * 0.26f, a.height * 0.2f), Steel);
            Put(new Rect(a.center.x - a.width * 0.3f, a.y + a.height * 0.24f,
                               a.width * 0.06f, a.height * 0.12f), Steel * 1.2f);
        }

        static void Chisel(Rect a)
        {
            Put(new Rect(a.center.x - a.width * 0.05f, a.y + a.height * 0.5f,
                               a.width * 0.1f, a.height * 0.3f), Grip);
            Put(new Rect(a.center.x - a.width * 0.035f, a.y + a.height * 0.2f,
                               a.width * 0.07f, a.height * 0.3f), Steel);
        }

        static void Saw(Rect a)
        {
            var blade = new Rect(a.x + a.width * 0.16f, a.center.y - a.height * 0.08f,
                                 a.width * 0.6f, a.height * 0.14f);
            Put(blade, Steel);
            Put(new Rect(blade.xMax, blade.y - a.height * 0.04f,
                               a.width * 0.16f, blade.height + a.height * 0.08f), Grip);

            // Teeth, so it reads as a saw and not as a ruler.
            for (int i = 0; i < 8; i++)
                Put(new Rect(blade.x + i * blade.width / 8f, blade.yMax,
                                   blade.width / 16f, a.height * 0.05f), Steel * 0.8f);
        }

        static Color Colour(ItemKey key, ContentDatabase content)
        {
            var item = content != null ? content.Item(key.ItemId) : null;
            if (item != null && !item.HasWood) return new Color(0.78f, 0.72f, 0.58f);

            var wood = content != null && key.WoodId != null ? content.Wood(key.WoodId) : null;
            Color colour;
            if (wood != null && ColorUtility.TryParseHtmlString(wood.ColorHex, out colour)) return colour;
            return new Color(0.76f, 0.58f, 0.36f);
        }

        /// <summary>Lying down, with darker ends for the cut faces.</summary>
        static void Log(Rect a, Color wood, Color dark)
        {
            float height = a.height * 0.38f;
            var body = new Rect(a.x + a.width * 0.04f, a.center.y - height / 2f, a.width * 0.92f, height);
            Put(body, wood);
            Put(new Rect(body.x, body.y, body.width * 0.12f, body.height), dark);
            Put(new Rect(body.xMax - body.width * 0.12f, body.y, body.width * 0.12f, body.height), dark);

            // Bark, a couple of lines along the grain.
            Put(new Rect(body.x, body.y + body.height * 0.22f, body.width, 1f), dark);
            Put(new Rect(body.x, body.y + body.height * 0.7f, body.width, 1f), dark);
        }

        /// <summary>A block with a lighter top face, enough to read as solid.</summary>
        static void Block(Rect a, float wide, float tall, Color wood, Color dark, Color light)
        {
            float width = a.width * wide;
            float height = a.height * tall;
            var face = new Rect(a.center.x - width / 2f, a.center.y - height / 2f + a.height * 0.06f, width, height);

            Put(face, wood);
            Put(new Rect(face.x, face.y - a.height * 0.1f, width, a.height * 0.1f), light);
            Put(new Rect(face.xMax - width * 0.16f, face.y, width * 0.16f, face.height), dark);
        }

        static void Dowels(Rect a, Color wood, Color dark, Color light)
        {
            float width = a.width * 0.13f;
            for (int i = 0; i < 3; i++)
            {
                float height = a.height * (0.62f - i * 0.06f);
                var rod = new Rect(a.x + a.width * (0.26f + i * 0.2f), a.center.y - height / 2f, width, height);
                Put(rod, wood);
                Put(new Rect(rod.x, rod.y, width * 0.3f, rod.height), light);
                Put(new Rect(rod.x, rod.y, width, 2f), dark);
            }
        }

        /// <summary>Offcuts are wedges, the bit nobody wanted.</summary>
        static void Wedge(Rect a, Color wood, Color dark)
        {
            int rows = 9;
            float rowHeight = a.height * 0.5f / rows;
            for (int i = 0; i < rows; i++)
            {
                float width = a.width * 0.72f * (1f - (float)i / rows);
                Put(new Rect(a.x + a.width * 0.14f, a.center.y - a.height * 0.25f + i * rowHeight,
                                   width, rowHeight + 0.5f),
                          i == 0 ? dark : wood);
            }
        }

        static void Bundle(Rect a, Color wood, Color dark)
        {
            for (int i = 0; i < 4; i++)
            {
                float height = a.height * (0.58f + (i % 2) * 0.08f);
                var stick = new Rect(a.x + a.width * (0.22f + i * 0.15f), a.center.y - height / 2f,
                                     a.width * 0.1f, height);
                Put(stick, i % 2 == 0 ? wood : wood * 0.85f);
            }
            Put(new Rect(a.x + a.width * 0.16f, a.center.y - a.height * 0.04f, a.width * 0.68f,
                               a.height * 0.08f), dark);
        }

        /// <summary>A heap of specks. Same every time, because the scatter is seeded.</summary>
        static void Heap(Rect a, Color wood, Color dark)
        {
            int seed = 991;
            for (int i = 0; i < 26; i++)
            {
                seed = seed * 1103515245 + 12345;
                float u = ((seed >> 10) & 0x3FF) / 1023f;
                seed = seed * 1103515245 + 12345;
                float v = ((seed >> 10) & 0x3FF) / 1023f;

                float spread = 0.52f * (1f - v * 0.7f);
                float x = a.center.x + (u - 0.5f) * a.width * spread * 2f;
                float y = a.center.y + a.height * 0.26f - v * a.height * 0.42f;
                float speck = a.width * 0.055f;
                Put(new Rect(x, y, speck, speck), i % 4 == 0 ? dark : wood);
            }
        }
    }
}
