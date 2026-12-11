using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// The ramp. There is no button that sells: what lies here is already sold, and the window
    /// is only there to put something on it by hand and to see what the line is bringing in.
    /// </summary>
    public sealed class RampPanel : MonoBehaviour
    {
        const float Cell = 52f;

        GUIStyle _line;
        GUIStyle _small;
        GUIStyle _head;

        void OnGUI()
        {
            var ramp = ShippingRamp.Open;
            if (ramp == null) return;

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
                ramp.Close();
                return;
            }

            var company = runtime.Company;

            float width = 24f + 9f * (Cell + 4f) + 46f;
            var panel = new Rect(Screen.width * 0.5f - width / 2f, Screen.height * 0.5f - 210f, width, 420f);
            Draw.Fill(panel, new Color(0.07f, 0.07f, 0.08f, 0.94f));
            Draw.Frame(panel, new Color(1f, 1f, 1f, 0.25f));

            GUI.Label(new Rect(panel.x + 24f, panel.y + 14f, 420f, 26f), Lang.T("ui.ramp.title"), _head);
            GUI.Label(new Rect(panel.x + 24f, panel.y + 42f, 560f, 22f),
                      Lang.T("ui.ramp.note", (int)(Shipping.Cut * 100f)), _small);

            Slots.Pair(company.Ramp, (int)Holder.Ramp, company.Pack.Items, (int)Holder.Pack,
                       company.CarryLimit, company.Pack);

            var bed = new Rect(panel.x + 24f, panel.y + 72f, 6f * (Cell + 4f), 2f * (Cell + 4f));
            Slots.Grid(bed, company.Ramp, 6, Cell, runtime.Content, where: (int)Holder.Ramp);

            var waiting = Shipping.Waiting(company, runtime.Content);

            GUI.Label(new Rect(bed.xMax + 20f, bed.y + 4f, 220f, 22f), Lang.T("ui.ramp.waiting"), _line);
            GUI.Label(new Rect(bed.xMax + 20f, bed.y + 28f, 220f, 26f), waiting.ToString(), _head);

            GUI.Label(new Rect(bed.xMax + 20f, bed.y + 62f, 240f, 22f),
                      Lang.T("ui.ramp.sofar", GameText.Pieces(company.Shipped),
                             new Money(company.ShippedCents)), _small);

            if (company.Ramp.TotalItems == 0)
                GUI.Label(new Rect(panel.x + 24f, bed.yMax + 8f, 560f, 22f), Lang.T("ui.ramp.empty"), _small);

            GUI.Label(new Rect(panel.x + 24f, bed.yMax + 34f, 300f, 22f), Lang.T("ui.pack"), _line);

            var pack = company.Pack;
            var mine = new Rect(panel.x + 24f, bed.yMax + 60f, 9f * (Cell + 4f), Cell);
            Slots.Grid(mine, pack.Items, 9, Cell, runtime.Content,
                       company.CarryLimit, pack, pack.Selected, (int)Holder.Pack);

            if (GUI.Button(new Rect(panel.xMax - 134f, panel.yMax - 46f, 110f, 30f), Lang.T("ui.close")))
            {
                Slots.PutBack();
                ramp.Close();
            }

            Slots.PaintHeld(runtime.Content);
        }
    }
}
