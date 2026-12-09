using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Production;
using WoodWorkshop.Game;
using WoodWorkshop.Net;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// The two boxes of a machine, what goes in on the left and what comes out on the right,
    /// with your own slots underneath. Everything the machine has to say stands in one line,
    /// because a machine that stopped should not need a second window to explain itself.
    /// </summary>
    public sealed class MachinePanel : MonoBehaviour
    {
        const float Cell = 52f;

        GUIStyle _line;
        GUIStyle _small;
        GUIStyle _head;

        void OnGUI()
        {
            var thing = MachineThing.Open;
            if (thing == null || thing.Data == null) return;

            var runtime = GameRuntime.Instance;
            if (runtime == null) return;

            var machine = thing.Data;
            var def = thing.Def;

            if (_line == null)
            {
                _line = new GUIStyle(GUI.skin.label) { fontSize = 15, normal = { textColor = Color.white } };
                _small = new GUIStyle(_line) { fontSize = 13, normal = { textColor = new Color(0.72f, 0.72f, 0.72f) } };
                _head = new GUIStyle(_line) { fontSize = 19 };
            }

            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            {
                Slots.PutBack();
                thing.Close();
                return;
            }

            float width = 560f;
            var panel = new Rect(Screen.width * 0.5f - width / 2f, Screen.height * 0.5f - 250f, width, 500f);
            Draw.Fill(panel, new Color(0.07f, 0.07f, 0.08f, 0.94f));
            Draw.Frame(panel, new Color(1f, 1f, 1f, 0.25f));

            GUI.Label(new Rect(panel.x + 24f, panel.y + 14f, 340f, 26f),
                      def != null ? def.Name : machine.KindId, _head);

            GUI.Label(new Rect(panel.x + 24f, panel.y + 44f, 500f, 22f),
                      MachineThing.Says(machine, def), _line);

            // The wire needs to know which machine these boxes belong to.
            Slots.Named = thing.NetId;

            // Input on the left, output on the right, the way the piece travels.
            float column = 4f * (Cell + 4f);

            GUI.Label(new Rect(panel.x + 24f, panel.y + 76f, 200f, 22f), "Hinein", _small);
            var inside = new Rect(panel.x + 24f, panel.y + 100f, column, 2f * (Cell + 4f));
            Slots.Grid(inside, machine.Input, 4, Cell, runtime.Content, where: (int)Holder.MachineIn);

            GUI.Label(new Rect(panel.xMax - 24f - column, panel.y + 76f, 200f, 22f), "Heraus", _small);
            var outside = new Rect(panel.xMax - 24f - column, panel.y + 100f, column, 2f * (Cell + 4f));
            Slots.Grid(outside, machine.Output, 4, Cell, runtime.Content, where: (int)Holder.MachineOut);

            float y = panel.y + 100f + 2f * (Cell + 4f) + 14f;

            GUI.Label(new Rect(panel.x + 24f, y, 520f, 22f), Numbers(runtime, machine, def), _small);
            y += 28f;

            GUI.Label(new Rect(panel.x + 24f, y, 300f, 22f), "Rucksack", _line);
            y += 26f;

            var pack = runtime.Company.Pack;
            var mine = new Rect(panel.x + 24f, y, 9f * (Cell + 4f), Cell);
            Slots.Grid(mine, pack.Items, 9, Cell, runtime.Content,
                       runtime.Company.CarryLimit, pack, pack.Selected, (int)Holder.Pack);

            y = mine.yMax + 10f;

            GUI.Label(new Rect(panel.x + 24f, y, 480f, 22f),
                      MachineThing.Notice ?? "Ziehen legt um, Rechtsklick nimmt ein Stück", _small);

            // Service is only worth a button once it is worth doing.
            bool worn = def != null && machine.Wear(def) > 0.5f;

            if (worn && GUI.Button(new Rect(panel.x + 24f, panel.yMax - 46f, 110f, 30f), "Warten"))
                Service(thing);

            if (GUI.Button(new Rect(panel.x + 142f, panel.yMax - 46f, 130f, 30f), "Wegstellen"))
                Scrap(thing);

            if (GUI.Button(new Rect(panel.xMax - 134f, panel.yMax - 46f, 110f, 30f), "Schließen"))
            {
                Slots.PutBack();
                thing.Close();
            }

            Slots.PaintHeld(runtime.Content);
        }

        /// <summary>The numbers a machine is judged by: wear, current, and what is left over.</summary>
        static string Numbers(GameRuntime runtime, Machine machine, Core.Content.MachineDef def)
        {
            if (def == null) return "";

            string text = "Verschleiß " + (int)(machine.Wear(def) * 100f) + " Prozent";

            if (def.PowerKw > 0f)
            {
                var factory = runtime.Company.Factory;
                text += ", braucht " + def.PowerKw.ToString("0.0") + " kW von "
                      + factory.PowerSupply.ToString("0.0") + ", in Betrieb "
                      + factory.PowerUse.ToString("0.0");
            }
            else
            {
                text += ", braucht keinen Strom";
            }

            return text;
        }

        static void Service(MachineThing thing)
        {
            if (NetGame.IsGuest)
            {
                NetGame.Ask(IntentKind.Service, thing.NetId);
                MachineThing.Say("Gewartet wird, sobald der Gastgeber es hört");
                return;
            }

            thing.Data.Service();
            MachineThing.Say("Gewartet, sie läuft wieder");
        }

        static void Scrap(MachineThing thing)
        {
            if (NetGame.IsGuest)
            {
                NetGame.Ask(IntentKind.Scrap, thing.NetId);
                return;
            }

            var runtime = GameRuntime.Instance;
            if (runtime == null) return;

            string note;
            if (!runtime.Company.Scrap(thing.Data, out note))
            {
                MachineThing.Say(note);
                return;
            }

            Slots.PutBack();
            thing.Close();
        }
    }
}
