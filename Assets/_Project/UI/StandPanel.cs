using WoodWorkshop.Core;
using UnityEngine;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// The counter. Only what lies here is for sale, so laying it out is the work, and the
    /// button only turns it into money.
    /// </summary>
    public sealed class StandPanel : MonoBehaviour
    {
        const float Cell = 52f;
        const int Columns = 6;

        GUIStyle _line;
        GUIStyle _small;
        GUIStyle _head;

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
                Slots.PutBack();
                stand.Close();
                return;
            }

            float width = 24f + 9f * (Cell + 4f) + 46f;
            var panel = new Rect(Screen.width * 0.5f - width / 2f, Screen.height * 0.5f - 230f, width, 460f);
            Draw.Fill(panel, new Color(0.07f, 0.07f, 0.08f, 0.94f));
            Draw.Frame(panel, new Color(1f, 1f, 1f, 0.25f));

            GUI.Label(new Rect(panel.x + 24f, panel.y + 14f, 300f, 26f), Lang.T("ui.stand.title"), _head);

            var counter = new Rect(panel.x + 24f, panel.y + 52f, Columns * (Cell + 4f), 2f * (Cell + 4f));
            Slots.Grid(counter, runtime.Company.Stand, Columns, Cell, runtime.Content, where: (int)Holder.Stand);

            var total = SalesStand.Value(runtime);
            GUI.Label(new Rect(counter.xMax + 20f, counter.y + 4f, 220f, 24f), Lang.T("ui.stand.counter"), _line);
            GUI.Label(new Rect(counter.xMax + 20f, counter.y + 30f, 220f, 24f), total.ToString(), _head);

            if (runtime.Company.Stand.TotalItems == 0)
                GUI.Label(new Rect(panel.x + 24f, counter.yMax + 10f, 520f, 22f),
                          Lang.T("ui.stand.empty"), _small);

            GUI.Label(new Rect(panel.x + 24f, counter.yMax + 36f, 300f, 22f), Lang.T("ui.pack"), _line);

            var pack = runtime.Company.Pack;
            var mine = new Rect(panel.x + 24f, counter.yMax + 62f, 9f * (Cell + 4f), Cell);
            Slots.Grid(mine, pack.Items, 9, Cell, runtime.Content,
                       runtime.Company.CarryLimit, pack, pack.Selected, (int)Holder.Pack);

            GUI.enabled = total.Cents > 0 && !Slots.Dragging;
            if (GUI.Button(new Rect(panel.x + 24f, mine.yMax + 22f, 320f, 36f), Lang.T("ui.stand.sell", total)))
            {
                // The money belongs to the company, so the host counts it.
                if (NetGame.IsGuest) NetGame.Ask(Net.IntentKind.Sell);
                else SalesStand.Sell();
            }
            GUI.enabled = true;

            if (SalesStand.Notice != null)
                GUI.Label(new Rect(panel.x + 360f, mine.yMax + 30f, 240f, 22f), SalesStand.Notice, _small);

            if (GUI.Button(new Rect(panel.xMax - 134f, panel.yMax - 46f, 110f, 30f), Lang.T("ui.close")))
            {
                Slots.PutBack();
                stand.Close();
            }

            Slots.PaintHeld(runtime.Content);
        }
    }
}
