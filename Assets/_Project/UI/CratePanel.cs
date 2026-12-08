using UnityEngine;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>What lies in the store, with a way to take one piece back into your hands.</summary>
    public sealed class CratePanel : MonoBehaviour
    {
        GUIStyle _line;
        GUIStyle _small;
        GUIStyle _head;
        Vector2 _scroll;

        void OnGUI()
        {
            var crate = Crate.Open;
            if (crate == null) return;

            var runtime = GameRuntime.Instance;
            if (runtime == null) return;

            if (_line == null)
            {
                _line = new GUIStyle(GUI.skin.label) { fontSize = 15, normal = { textColor = Color.white } };
                _small = new GUIStyle(_line) { fontSize = 13, normal = { textColor = new Color(0.72f, 0.72f, 0.72f) } };
                _head = new GUIStyle(_line) { fontSize = 19 };
            }

            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            {
                crate.Close();
                return;
            }

            var panel = new Rect(Screen.width * 0.5f - 290f, Screen.height * 0.5f - 210f, 580f, 420f);
            Draw.Fill(panel, new Color(0.07f, 0.07f, 0.08f, 0.94f));
            Draw.Frame(panel, new Color(1f, 1f, 1f, 0.25f));

            GUI.Label(new Rect(panel.x + 20f, panel.y + 14f, 300f, 26f), crate.Label, _head);
            GUI.Label(new Rect(panel.xMax - 220f, panel.y + 18f, 200f, 24f),
                      GameText.Pieces(runtime.Company.Store.TotalItems), _line);

            var view = new Rect(panel.x + 16f, panel.y + 52f, panel.width - 32f, 300f);
            int rows = 0;
            foreach (var slot in runtime.Company.Store.Used()) rows++;

            _scroll = GUI.BeginScrollView(view, _scroll, new Rect(0f, 0f, view.width - 20f, rows * 40f));

            float y = 0f;
            foreach (var slot in runtime.Company.Store.Used())
            {
                var row = new Rect(0f, y, view.width - 24f, 36f);
                Draw.Fill(row, new Color(1f, 1f, 1f, 0.04f));

                GUI.Label(new Rect(row.x + 10f, row.y + 8f, 330f, 22f),
                          runtime.Content.DisplayName(slot.Key), _line);
                GUI.Label(new Rect(row.xMax - 200f, row.y + 9f, 60f, 20f), "x" + slot.Count, _small);

                if (GUI.Button(new Rect(row.xMax - 120f, row.y + 4f, 110f, 28f), "Nehmen"))
                {
                    if (Crate.Take(slot.Key)) crate.Close();
                    GUI.EndScrollView();
                    return;
                }

                y += 40f;
            }

            GUI.EndScrollView();

            if (rows == 0)
                GUI.Label(new Rect(panel.x + 24f, panel.y + 60f, 400f, 22f), "Nichts drin", _small);

            if (Crate.Notice != null)
                GUI.Label(new Rect(panel.x + 20f, panel.yMax - 62f, 400f, 22f), Crate.Notice, _small);

            if (GUI.Button(new Rect(panel.xMax - 130f, panel.yMax - 46f, 110f, 30f), "Schließen"))
                crate.Close();
        }
    }
}
