using WoodWorkshop.Core;
using UnityEngine;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// The store, slot by slot, with your own nine slots underneath. Things move by dragging,
    /// which is also how tools will be handed over later.
    /// </summary>
    public sealed class CratePanel : MonoBehaviour
    {
        const float Cell = 52f;
        const int Columns = 8;

        GUIStyle _line;
        GUIStyle _small;
        GUIStyle _head;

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
                Slots.PutBack();
                crate.Close();
                return;
            }

            float width = 30f + Columns * (Cell + 4f) + 46f;
            var panel = new Rect(Screen.width * 0.5f - width / 2f, Screen.height * 0.5f - 270f, width, 540f);
            Draw.Fill(panel, new Color(0.07f, 0.07f, 0.08f, 0.94f));
            Draw.Frame(panel, new Color(1f, 1f, 1f, 0.25f));

            GUI.Label(new Rect(panel.x + 24f, panel.y + 14f, 300f, 26f), crate.Label, _head);
            GUI.Label(new Rect(panel.xMax - 240f, panel.y + 18f, 220f, 24f),
                      GameText.Pieces(runtime.Company.Store.TotalItems), _line);

            var pack = runtime.Company.Pack;

            // Both sides are said once, so shift and a click knows where the other one is.
            Slots.Pair(runtime.Company.Store, (int)Holder.Store, pack.Items, (int)Holder.Pack,
                       runtime.Company.CarryLimit, pack, crate.Only, crate.OnlyNote);

            var store = new Rect(panel.x + 24f, panel.y + 52f, Columns * (Cell + 4f), 6f * (Cell + 4f));
            Slots.Grid(store, runtime.Company.Store, Columns, Cell, runtime.Content,
                       where: (int)Holder.Store, only: crate.Only, onlyNote: crate.OnlyNote);

            GUI.Label(new Rect(panel.x + 24f, store.yMax + 10f, 300f, 22f), Lang.T("ui.pack"), _line);

            var mine = new Rect(panel.x + 24f, store.yMax + 36f, 9f * (Cell + 4f), Cell);
            Slots.Grid(mine, pack.Items, 9, Cell, runtime.Content,
                       runtime.Company.CarryLimit, pack, pack.Selected, (int)Holder.Pack);

            GUI.Label(new Rect(panel.x + 24f, mine.yMax + 8f, 460f, 22f),
                      Lang.T("ui.drag.hint"), _small);

            if (Crate.Notice != null)
                GUI.Label(new Rect(panel.x + 24f, mine.yMax + 30f, 420f, 22f), Crate.Notice, _small);

            if (GUI.Button(new Rect(panel.xMax - 134f, panel.yMax - 46f, 110f, 30f), Lang.T("ui.close")))
            {
                Slots.PutBack();
                crate.Close();
            }

            Slots.PaintHeld(runtime.Content);
        }
    }
}
