using UnityEngine;
using WoodWorkshop.Core.Minigames;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// Side view of the spinning blank. Each bar is one slice of the wood, the green band is the
    /// target, the red line is where it snaps and the bright line is where the chisel rides.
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

            var panel = new Rect(w * 0.5f - 380f, h - 300f, 760f, 210f);
            Help(lathe, panel);
            Draw.Fill(panel, new Color(0.05f, 0.05f, 0.06f, 0.88f));
            Draw.Frame(panel, new Color(1f, 1f, 1f, 0.25f));

            var stock = new Rect(panel.x + 30f, panel.y + 52f, panel.width - 60f, 112f);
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

            // Where the chisel rides. Red once the next pass would tear instead of cut.
            bool tooDeep = job.TooDeepAt(lathe.Cursor);
            var depthColour = tooDeep
                ? new Color(0.95f, 0.45f, 0.2f, 0.95f)
                : new Color(0.55f, 0.8f, 1f, 0.95f);
            Edge(stock, mid, scale, job.Depth, depthColour);

            float cursorX = stock.x + stock.width * lathe.Cursor;
            Draw.Fill(new Rect(cursorX - 1.5f, stock.y - 14f, 3f, stock.height + 28f),
                      new Color(1f, 0.95f, 0.8f, 0.9f));

            // The bite, drawn where it happens: the wood this pass would take at the chisel.
            float bite = job.BiteAt(lathe.Cursor);
            if (bite > 0f)
            {
                float top = (job.Depth + bite) * scale;
                float bottom = job.Depth * scale;
                var colour = new Color(depthColour.r, depthColour.g, depthColour.b, 0.35f);
                Draw.Fill(new Rect(cursorX - 9f, mid - top, 18f, top - bottom), colour);
                Draw.Fill(new Rect(cursorX - 9f, mid + bottom, 18f, top - bottom), colour);
            }

            Draw.Shadowed(new Rect(panel.x + 30f, panel.y + 18f, 500f, 24f),
                          "Spantiefe " + Mathf.RoundToInt((job.Start - job.Depth) / 0.05f), _line);
            Draw.Shadowed(new Rect(panel.x + 150f, panel.y + 18f, 300f, 24f),
                          "gleichmäßig: " + Mathf.RoundToInt(job.Evenness * 100f) + " %" +
                          (job.Torn > 0 ? ", ausgerissen" : ""), _line);
            Draw.Bar(new Rect(panel.x + panel.width - 290f, panel.y + 22f, 260f, 14f),
                     job.Completion, new Color(0.8f, 0.65f, 0.3f));

            Draw.Shadowed(new Rect(panel.x, panel.yMax - 30f, panel.width, 24f),
                          tooDeep
                              ? "Zu tiefer Span, Mausrad zurückdrehen"
                              : "Maus waagerecht führt den Beitel, Mausrad stellt die Spantiefe. [Esc] abbrechen",
                          _center);
        }

        /// <summary>
        /// Three lines above the bench. Nobody guesses a wheel, and nobody guesses that a deep
        /// cut tears the wood, so it is written down until the piece is well under way.
        /// </summary>
        void Help(Lathe lathe, Rect panel)
        {
            var job = lathe.Job;
            bool fresh = Time.time - lathe.Since < 14f && job.Completion < 0.35f;
            bool tearing = job.Torn > 0;
            bool tooDeep = job.TooDeepAt(lathe.Cursor);

            if (!fresh && !tearing && !tooDeep) return;

            var box = new Rect(panel.x, panel.y - 104f, 440f, 92f);
            Draw.Fill(box, new Color(0.05f, 0.05f, 0.06f, 0.85f));
            Draw.Frame(box, new Color(1f, 1f, 1f, 0.2f));

            Draw.Shadowed(new Rect(box.x + 14f, box.y + 8f, box.width - 28f, 22f),
                          "Mausrad   eine Spanstufe tiefer", _line);
            Draw.Shadowed(new Rect(box.x + 14f, box.y + 30f, box.width - 28f, 22f),
                          "Maus       Beitel über die Länge ziehen", _line);

            // The one thing that ruins a dowel, in the colour it deserves.
            bool blink = Mathf.Repeat(Time.time, 0.7f) < 0.42f;
            GUI.color = tooDeep || tearing
                ? (blink ? new Color(1f, 0.55f, 0.3f) : new Color(1f, 0.8f, 0.6f))
                : new Color(0.85f, 0.85f, 0.85f);

            Draw.Shadowed(new Rect(box.x + 14f, box.y + 58f, box.width - 28f, 24f),
                          tearing
                              ? "Holz ist ausgerissen, das wird kein sauberer Dübel"
                              : (tooDeep
                                  ? "Zu tief auf einmal, so reißt das Holz aus"
                                  : "Höchstens zwei Stufen auf einmal, sonst reißt das Holz aus"),
                          _line);
            GUI.color = Color.white;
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
