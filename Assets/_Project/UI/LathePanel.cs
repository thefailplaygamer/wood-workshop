using UnityEngine;
using WoodWorkshop.Core.Minigames;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// Side view of the spinning blank. Each bar is one slice of the wood, the green band is the
    /// target, the red line is where it snaps.
    /// </summary>
    public sealed class LathePanel : MonoBehaviour
    {
        GUIStyle _line;
        GUIStyle _center;

        void OnGUI()
        {
            var lathe = Lathe.Active;
            if (lathe == null || lathe.Job == null) return;

            if (_line == null)
            {
                _line = new GUIStyle(GUI.skin.label) { fontSize = 15, normal = { textColor = Color.white } };
                _center = new GUIStyle(_line) { alignment = TextAnchor.MiddleCenter, fontSize = 17 };
            }

            var job = lathe.Job;
            float w = Screen.width;
            float h = Screen.height;

            var panel = new Rect(w * 0.5f - 420f, h * 0.5f - 190f, 840f, 380f);
            Draw.Fill(panel, new Color(0.05f, 0.05f, 0.06f, 0.88f));
            Draw.Frame(panel, new Color(1f, 1f, 1f, 0.25f));

            var stock = new Rect(panel.x + 30f, panel.y + 60f, panel.width - 60f, 230f);
            float mid = stock.y + stock.height / 2f;
            float scale = stock.height / 2f / job.Start;

            Band(stock, mid, scale, job.Target + job.Tolerance, job.Target - job.Tolerance,
                 new Color(0.3f, 0.7f, 0.35f, 0.22f));

            float segment = stock.width / job.Radius.Length;
            for (int i = 0; i < job.Radius.Length; i++)
            {
                float r = job.Radius[i];
                float half = r * scale;
                var bar = new Rect(stock.x + i * segment, mid - half, segment - 1f, half * 2f);
                Draw.Fill(bar, Colour(job, r));
            }

            Edge(stock, mid, scale, job.Target - job.Tolerance, new Color(0.85f, 0.3f, 0.25f, 0.9f));

            float cursorX = stock.x + stock.width * lathe.Cursor;
            Draw.Fill(new Rect(cursorX - 1.5f, stock.y - 14f, 3f, stock.height + 28f),
                      new Color(1f, 0.95f, 0.8f, 0.9f));

            Draw.Shadowed(new Rect(panel.x + 30f, panel.y + 18f, 500f, 24f),
                          "Drechseln", _line);
            Draw.Shadowed(new Rect(panel.x + 150f, panel.y + 18f, 260f, 24f),
                          "gleichmäßig: " + Mathf.RoundToInt(job.Evenness * 100f) + " %", _line);
            Draw.Bar(new Rect(panel.x + panel.width - 290f, panel.y + 22f, 260f, 14f),
                     job.Completion, new Color(0.8f, 0.65f, 0.3f));

            Draw.Shadowed(new Rect(panel.x, panel.yMax - 40f, panel.width, 24f),
                          "Maus waagerecht ziehen, ruhig und gleichmäßig. [Esc] abbrechen", _center);
        }

        static Color Colour(LatheJob job, float radius)
        {
            if (radius <= job.Target - job.Tolerance * 0.6f) return new Color(0.85f, 0.45f, 0.35f);
            if (radius <= job.Target + job.Tolerance) return new Color(0.55f, 0.8f, 0.5f);
            return new Color(0.68f, 0.5f, 0.3f);
        }

        static void Band(Rect stock, float mid, float scale, float outer, float inner, Color colour)
        {
            float o = outer * scale;
            float i = inner * scale;
            Draw.Fill(new Rect(stock.x, mid - o, stock.width, o - i), colour);
            Draw.Fill(new Rect(stock.x, mid + i, stock.width, o - i), colour);
        }

        static void Edge(Rect stock, float mid, float scale, float radius, Color colour)
        {
            float r = radius * scale;
            Draw.Fill(new Rect(stock.x, mid - r, stock.width, 1.5f), colour);
            Draw.Fill(new Rect(stock.x, mid + r, stock.width, 1.5f), colour);
        }
    }
}
