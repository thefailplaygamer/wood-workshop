using UnityEngine;
using UnityEngine.UIElements;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// The symbol of a thing, painted straight into the element. Same shapes as before, only
    /// the brush is different: a path per rectangle instead of a texture per rectangle.
    /// </summary>
    public sealed class Icon : VisualElement, ItemIcon.ISink
    {
        ItemKey _key;
        ContentDatabase _content;
        Painter2D _painter;

        public Icon()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Paint;
        }

        public ItemKey Key => _key;

        public void Show(ItemKey key, ContentDatabase content)
        {
            if (_key == key && _content == content) return;

            _key = key;
            _content = content;
            MarkDirtyRepaint();
        }

        void Paint(MeshGenerationContext context)
        {
            if (_key.IsEmpty) return;

            _painter = context.painter2D;
            ItemIcon.Paint(this, new Rect(0f, 0f, contentRect.width, contentRect.height), _key, _content);
            _painter = null;
        }

        public void Fill(Rect rect, Color colour)
        {
            if (_painter == null) return;
            if (rect.width <= 0f || rect.height <= 0f) return;

            _painter.fillColor = colour;
            _painter.BeginPath();
            _painter.MoveTo(new Vector2(rect.xMin, rect.yMin));
            _painter.LineTo(new Vector2(rect.xMax, rect.yMin));
            _painter.LineTo(new Vector2(rect.xMax, rect.yMax));
            _painter.LineTo(new Vector2(rect.xMin, rect.yMax));
            _painter.ClosePath();
            _painter.Fill();
        }
    }
}
