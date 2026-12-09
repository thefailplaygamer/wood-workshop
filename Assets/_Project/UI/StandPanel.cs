using UnityEngine;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>What lies on the counter, what it brings, and the button that sells it.</summary>
    public sealed class StandPanel : MonoBehaviour
    {
        GUIStyle _line;
        GUIStyle _small;
        GUIStyle _head;
        Vector2 _scroll;

        void OnGUI()
        {
            var stand = SalesStand.Open;
            if (stand == null) return;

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
                stand.Close();
                return;
            }

            var panel = new Rect(Screen.width * 0.5f - 300f, Screen.height * 0.5f - 210f, 600f, 420f);
            Draw.Fill(panel, new Color(0.07f, 0.07f, 0.08f, 0.94f));
            Draw.Frame(panel, new Color(1f, 1f, 1f, 0.25f));

            GUI.Label(new Rect(panel.x + 20f, panel.y + 14f, 300f, 26f), "Verkaufsstand", _head);

            var view = new Rect(panel.x + 16f, panel.y + 52f, panel.width - 32f, 272f);
            int rows = 0;
            foreach (var slot in runtime.Company.Stand.Used()) rows++;

            _scroll = GUI.BeginScrollView(view, _scroll, new Rect(0f, 0f, view.width - 20f, rows * 40f));

            float y = 0f;
            foreach (var slot in runtime.Company.Stand.Used())
            {
                var row = new Rect(0f, y, view.width - 24f, 36f);
                Draw.Fill(row, new Color(1f, 1f, 1f, 0.04f));

                GUI.Label(new Rect(row.x + 10f, row.y + 8f, 280f, 22f),
                          runtime.Content.DisplayName(slot.Key), _line);
                GUI.Label(new Rect(row.x + 290f, row.y + 9f, 60f, 20f), "x" + slot.Count, _small);
                GUI.Label(new Rect(row.x + 350f, row.y + 9f, 120f, 20f),
                          Pricing.ValueOf(slot.Key, runtime.Content, slot.Count).ToString(), _small);

                if (GUI.Button(new Rect(row.xMax - 110f, row.y + 4f, 100f, 28f), "Zurück"))
                {
                    SalesStand.TakeBack(slot.Key);
                    GUI.EndScrollView();
                    return;
                }

                y += 40f;
            }

            GUI.EndScrollView();

            if (rows == 0)
                GUI.Label(new Rect(panel.x + 24f, panel.y + 60f, 400f, 22f),
                          "Nichts ausgelegt. Nimm etwas in die Hand und drück [E] am Stand.", _small);

            var total = SalesStand.Value(runtime);
            GUI.enabled = total.Cents > 0;
            if (GUI.Button(new Rect(panel.x + 20f, panel.yMax - 54f, 300f, 36f), "Alles verkaufen für " + total))
                SalesStand.Sell();
            GUI.enabled = true;

            if (SalesStand.Notice != null)
                GUI.Label(new Rect(panel.x + 330f, panel.yMax - 46f, 140f, 22f), SalesStand.Notice, _small);

            if (GUI.Button(new Rect(panel.xMax - 130f, panel.yMax - 50f, 110f, 30f), "Schließen"))
                stand.Close();
        }
    }
}
