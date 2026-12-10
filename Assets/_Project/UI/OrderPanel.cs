using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// The board beside the door. Offers above, what you took below, and the only button that
    /// does anything is the one on an order the box can really cover.
    /// </summary>
    public sealed class OrderPanel : MonoBehaviour
    {
        GUIStyle _line;
        GUIStyle _small;
        GUIStyle _head;

        void OnGUI()
        {
            var board = Noticeboard.Open;
            if (board == null) return;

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
                board.Close();
                return;
            }

            var panel = new Rect(Screen.width * 0.5f - 360f, Screen.height * 0.5f - 250f, 720f, 500f);
            Draw.Fill(panel, new Color(0.07f, 0.07f, 0.08f, 0.94f));
            Draw.Frame(panel, new Color(1f, 1f, 1f, 0.25f));

            GUI.Label(new Rect(panel.x + 24f, panel.y + 14f, 420f, 26f), Lang.T("ui.board.title"), _head);
            GUI.Label(new Rect(panel.xMax - 220f, panel.y + 18f, 200f, 24f),
                      Lang.T("ui.board.reputation", runtime.Company.Reputation), _line);

            float y = panel.y + 52f;
            y = Section(runtime, panel, y, false, Lang.T("ui.board.offers"));
            y = Section(runtime, panel, y, true, Lang.T("ui.board.taken"));

            if (!string.IsNullOrEmpty(Noticeboard.Notice))
                GUI.Label(new Rect(panel.x + 24f, panel.yMax - 58f, 660f, 22f), Noticeboard.Notice, _small);

            // A button, like every other panel has. The word alone sat there and did nothing.
            if (GUI.Button(new Rect(panel.xMax - 134f, panel.yMax - 46f, 110f, 30f), Lang.T("ui.close")))
            {
                board.Close();
                return;
            }
        }

        /// <summary>One half of the board: the offers, or what was taken on.</summary>
        float Section(GameRuntime runtime, Rect panel, float y, bool taken, string title)
        {
            GUI.Label(new Rect(panel.x + 24f, y, 300f, 24f), title, _line);
            y += 26f;

            int shown = 0;

            foreach (var order in runtime.Company.Orders.All)
            {
                if (order.Taken != taken) continue;

                var row = new Rect(panel.x + 20f, y, panel.width - 40f, 44f);
                Draw.Fill(row, new Color(1f, 1f, 1f, 0.04f));

                GUI.Label(new Rect(row.x + 10f, row.y + 3f, 420f, 22f),
                          Noticeboard.Name(runtime, order), _line);

                double hours = order.HoursLeft(runtime.Company.Clock);
                int have = runtime.Company.Store.CountOf(order.Key);

                GUI.Label(new Rect(row.x + 10f, row.y + 23f, 420f, 20f),
                          Lang.T("ui.board.due", hours.ToString("0.0")) + "   " +
                          Lang.T("ui.board.have", have, order.Count), _small);

                GUI.Label(new Rect(row.xMax - 270f, row.y + 11f, 120f, 22f),
                          new Money(order.PayCents).ToString(), _line);

                var button = new Rect(row.xMax - 140f, row.y + 6f, 130f, 32f);

                if (!taken)
                {
                    if (GUI.Button(button, Lang.T("ui.board.take"))) Noticeboard.Take(order.Id);
                }
                else
                {
                    GUI.enabled = OrderBoard.Ready(order, runtime.Company);
                    if (GUI.Button(button, Lang.T("ui.board.hand"))) Noticeboard.Hand(order.Id);
                    GUI.enabled = true;
                }

                y += 50f;
                shown++;
            }

            if (shown == 0)
            {
                GUI.Label(new Rect(panel.x + 24f, y, 500f, 22f),
                          taken ? Lang.T("ui.board.none.taken") : Lang.T("ui.board.none.offers"), _small);
                y += 26f;
            }

            return y + 14f;
        }
    }
}
