using UnityEngine;

namespace WoodWorkshop.UI
{
    /// <summary>Shared drawing for the placeholder interface. Rectangles and text, nothing else.</summary>
    public static class Draw
    {
        public static void Fill(Rect rect, Color color)
        {
            var keep = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = keep;
        }

        /// <summary>Frame drawn as four thin rectangles, because IMGUI has no outline.</summary>
        public static void Frame(Rect rect, Color color, float thickness = 1f)
        {
            Fill(new Rect(rect.x, rect.y, rect.width, thickness), color);
            Fill(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            Fill(new Rect(rect.x, rect.y, thickness, rect.height), color);
            Fill(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }

        public static void Bar(Rect rect, float fill, Color color)
        {
            Fill(rect, new Color(0f, 0f, 0f, 0.5f));
            Fill(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(fill), rect.height), color);
            Frame(rect, new Color(1f, 1f, 1f, 0.35f));
        }

        public static void Shadowed(Rect rect, string text, GUIStyle style)
        {
            var shadow = new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height);
            var keep = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f * keep.a);
            GUI.Label(shadow, text, style);
            GUI.color = keep;
            GUI.Label(rect, text, style);
        }
    }
}
