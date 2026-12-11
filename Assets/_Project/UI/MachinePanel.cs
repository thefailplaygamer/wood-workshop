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
                      def != null ? def.Display : machine.KindId, _head);

            GUI.Label(new Rect(panel.x + 24f, panel.y + 44f, 500f, 22f),
                      MachineThing.Says(machine, def), _line);

            // The wire needs to know which machine these boxes belong to.
            Slots.Named = thing.NetId;

            // Input on the left, output on the right, the way the piece travels.
            float column = 4f * (Cell + 4f);

            // The input is the side the pack throws to, the output and the input both throw
            // back into the pack.
            Slots.Pair(machine.Input, (int)Holder.MachineIn, runtime.Company.Pack.Items,
                       (int)Holder.Pack, runtime.Company.CarryLimit, runtime.Company.Pack);

            GUI.Label(new Rect(panel.x + 24f, panel.y + 76f, 200f, 22f), Lang.T("machine.in"), _small);
            var inside = new Rect(panel.x + 24f, panel.y + 100f, column, 2f * (Cell + 4f));
            Slots.Grid(inside, machine.Input, 4, Cell, runtime.Content, where: (int)Holder.MachineIn);

            GUI.Label(new Rect(panel.xMax - 24f - column, panel.y + 76f, 200f, 22f), Lang.T("machine.out"), _small);
            var outside = new Rect(panel.xMax - 24f - column, panel.y + 100f, column, 2f * (Cell + 4f));
            Slots.Grid(outside, machine.Output, 4, Cell, runtime.Content, where: (int)Holder.MachineOut);

            float y = panel.y + 100f + 2f * (Cell + 4f) + 14f;

            GUI.Label(new Rect(panel.x + 24f, y, 520f, 22f), Numbers(runtime, machine, def), _small);
            y += 28f;

            GUI.Label(new Rect(panel.x + 24f, y, 300f, 22f), Lang.T("ui.pack"), _line);
            y += 26f;

            var pack = runtime.Company.Pack;
            var mine = new Rect(panel.x + 24f, y, 9f * (Cell + 4f), Cell);
            Slots.Grid(mine, pack.Items, 9, Cell, runtime.Content,
                       runtime.Company.CarryLimit, pack, pack.Selected, (int)Holder.Pack);

            y = mine.yMax + 10f;

            GUI.Label(new Rect(panel.x + 24f, y, 480f, 22f),
                      MachineThing.Notice ?? Lang.T("ui.drag.hint"), _small);

            Hand(runtime, machine, panel);

            // Service is only worth a button once it is worth doing.
            bool worn = def != null && machine.Wear(def) > 0.5f;

            if (worn && GUI.Button(new Rect(panel.x + 24f, panel.yMax - 46f, 110f, 30f), Lang.T("machine.service")))
                Service(thing);

            if (GUI.Button(new Rect(panel.x + 142f, panel.yMax - 46f, 130f, 30f), Lang.T("machine.remove")))
                Scrap(thing);

            if (GUI.Button(new Rect(panel.xMax - 134f, panel.yMax - 46f, 110f, 30f), Lang.T("ui.close")))
            {
                Slots.PutBack();
                thing.Close();
            }

            Slots.PaintHeld(runtime.Content);
        }

        /// <summary>
        /// Who stands at this machine. The button walks through everybody who is free and then
        /// back to nobody, which is one button instead of a list of names.
        /// </summary>
        void Hand(GameRuntime runtime, Machine machine, Rect panel)
        {
            int index = Index(runtime, machine);
            if (index < 0) return;

            var hands = runtime.Company.Hands;
            if (hands.Count == 0) return;

            var there = hands.At(index);
            string says = there != null
                          ? Lang.T("machine.hand.at", there.Name)
                          : Lang.T("machine.hand.none");

            GUI.Label(new Rect(panel.x + 24f, panel.yMax - 76f, 420f, 22f), says, _small);

            if (!GUI.Button(new Rect(panel.xMax - 190f, panel.yMax - 82f, 166f, 30f),
                            Lang.T("machine.hand.next"))) return;

            // Through the list from whoever stands here, to the next one who is free.
            var all = hands.All;
            int start = 0;
            if (there != null)
                for (int i = 0; i < all.Count; i++)
                    if (all[i] == there) start = i + 1;

            for (int step = 0; step < all.Count; step++)
            {
                var hand = all[(start + step) % all.Count];
                if (hand == there || hand.Posted) continue;

                Shop.PostHand(hand.Id, index);
                return;
            }

            // Nobody else is free, so the machine goes back to standing alone.
            if (there != null) Shop.PostHand(there.Id, -1);
        }

        /// <summary>Which place in the list this machine has, which is what the wire agrees on.</summary>
        static int Index(GameRuntime runtime, Machine machine)
        {
            for (int i = 0; i < runtime.Company.Factory.Count; i++)
                if (runtime.Company.Factory.At(i) == machine) return i;

            return -1;
        }

        /// <summary>The numbers a machine is judged by: wear, current, and what is left over.</summary>
        static string Numbers(GameRuntime runtime, Machine machine, Core.Content.MachineDef def)
        {
            if (def == null) return "";

            string text = Lang.T("machine.wear", (int)(machine.Wear(def) * 100f));

            if (def.PowerKw > 0f)
            {
                var factory = runtime.Company.Factory;
                text += ", " + Lang.T("machine.power.needs",
                                      def.PowerKw.ToString("0.0"),
                                      factory.PowerSupply.ToString("0.0"),
                                      factory.PowerUse.ToString("0.0"));
            }
            else
            {
                text += ", " + Lang.T("machine.power.none");
            }

            return text;
        }

        static void Service(MachineThing thing)
        {
            if (NetGame.IsGuest)
            {
                NetGame.Ask(IntentKind.Service, thing.NetId);
                MachineThing.Say(Lang.T("machine.serviced.guest"));
                return;
            }

            thing.Data.Service();
            MachineThing.Say(Lang.T("machine.serviced"));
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
