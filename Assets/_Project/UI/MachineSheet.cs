using System.Collections.Generic;
using UnityEngine.UIElements;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Production;
using WoodWorkshop.Game;
using WoodWorkshop.Net;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// The two boxes of a machine, what goes in on the left and what comes out on the right,
    /// with your own slots underneath. What the machine has to say stands in one line, because
    /// a machine that stopped should not need a second window to explain itself.
    /// </summary>
    public sealed class MachineSheet : Pane
    {
        protected override bool Wanted => MachineThing.Open != null && MachineThing.Open.Data != null;

        SlotGrid _in, _out;
        Label _says, _numbers, _who, _size;
        VisualElement _sizes;
        Button _service, _scrap, _next;

        VisualElement _lines;
        readonly List<Row> _rows = new List<Row>();

        /// <summary>One upgrade line in the window: what it stands at, and the next step.</summary>
        sealed class Row
        {
            public string Id;
            public Label Says;
            public Button Buy;
            public Label Done;
        }

        protected override VisualElement Raise()
        {
            var veil = Card("");

            _says = Bits.Text();
            Body.Add(_says);

            var boxes = Bits.Row();
            boxes.style.marginTop = 16f;
            boxes.style.alignItems = Align.FlexStart;

            var left = Bits.Box();
            left.Add(Bits.Dim(Lang.T("machine.in")));
            _in = new SlotGrid(4);
            left.Add(_in);
            boxes.Add(left);

            boxes.Add(Bits.Gap(32f));

            var right = Bits.Box();
            right.Add(Bits.Dim(Lang.T("machine.out")));
            _out = new SlotGrid(4);
            right.Add(_out);
            boxes.Add(right);

            Body.Add(boxes);

            _numbers = Bits.Dim();
            _numbers.style.marginTop = 8f;
            Body.Add(_numbers);

            _lines = Bits.Box();
            _lines.style.marginTop = 14f;
            _lines.Add(Bits.Dim(Lang.T("line.title")));
            Body.Add(_lines);

            // What the machine is changed over to, thickness and length each with a way up and
            // a way down. A machine that makes nothing with a size keeps the row hidden.
            _sizes = Bits.Row();
            _sizes.style.marginTop = 8f;
            _size = Bits.Dim();
            _sizes.Add(_size);
            _sizes.Add(Bits.Grow());
            _sizes.Add(Bits.Text(Lang.T("machine.size.thick")));
            _sizes.Add(Bits.Knob("<", () => Turn(true, -1), "knob--quiet"));
            _sizes.Add(Bits.Knob(">", () => Turn(true, 1), "knob--quiet"));
            _sizes.Add(Bits.Gap(16f));
            _sizes.Add(Bits.Text(Lang.T("machine.size.long")));
            _sizes.Add(Bits.Knob("<", () => Turn(false, -1), "knob--quiet"));
            _sizes.Add(Bits.Knob(">", () => Turn(false, 1), "knob--quiet"));
            Body.Add(_sizes);

            var hand = Bits.Row();
            hand.style.marginTop = 8f;
            _who = Bits.Dim();
            hand.Add(_who);
            hand.Add(Bits.Grow());
            _next = Bits.Knob(Lang.T("machine.hand.next"), Next, "knob--quiet");
            hand.Add(_next);
            Body.Add(hand);

            _service = Bits.Knob(Lang.T("machine.service"), Service);
            _scrap = Bits.Knob(Lang.T("machine.remove"), Scrap);
            Bottom.Insert(0, _service);
            Bottom.Insert(1, _scrap);

            return veil;
        }

        protected override void Shut()
        {
            Hand.PutBack();

            var thing = MachineThing.Open;
            if (thing != null) thing.Close();
        }

        protected override void Paint()
        {
            var thing = MachineThing.Open;
            var runtime = GameRuntime.Instance;
            if (thing == null || runtime == null) return;

            var machine = thing.Data;
            var def = thing.Def;

            Bits.Say(Title, def != null ? def.Display : machine.KindId);
            Bits.Say(_says, MachineThing.Says(machine, def));

            // The wire needs to know which machine these boxes belong to.
            Hand.Named = thing.NetId;

            var company = runtime.Company;
            Hand.Pair(machine.Input, (int)Holder.MachineIn, company.Pack.Items, (int)Holder.Pack,
                      company.CarryLimit, company.Pack);

            _in.Show(machine.Input, runtime.Content, (int)Holder.MachineIn);
            _out.Show(machine.Output, runtime.Content, (int)Holder.MachineOut);
            Pack();

            Bits.Say(_numbers, Numbers(runtime, machine, def));
            Lines(runtime, machine, def);
            Sized(runtime, machine, def);
            Who(runtime, machine);

            Bits.Only(_service, def != null && machine.Wear(def) > 0.5f);
            Says(MachineThing.Notice ?? Lang.T("ui.drag.hint"));
        }

        /// <summary>
        /// The three lines this machine can be raised along. Hand work has none of them, so for
        /// a bench the whole block stays out of the window instead of standing there greyed out.
        /// </summary>
        void Lines(GameRuntime runtime, Machine machine, MachineDef def)
        {
            bool takes = Upgrades.Takes(def);
            Bits.Only(_lines, takes);
            if (!takes) return;

            if (_rows.Count == 0) Build(runtime);

            for (int i = 0; i < _rows.Count; i++)
            {
                var row = _rows[i];
                var line = runtime.Content.MachineLine(row.Id);
                if (line == null) continue;

                int step = Upgrades.StepOf(machine, row.Id);
                int top = Upgrades.Top(runtime.Content, row.Id);

                Bits.Say(row.Says, line.Display + "   " + Lang.T("line.step", step, top));

                bool more = step < top;
                Bits.Only(row.Buy, more);
                Bits.Only(row.Done, !more);

                if (more)
                    row.Buy.text = new Money(Upgrades.Price(runtime.Content, def, machine, row.Id))
                                   .ToString();
            }
        }

        /// <summary>The rows, once. The lines come out of content and do not change after that.</summary>
        void Build(GameRuntime runtime)
        {
            foreach (var id in Upgrades.Lines)
            {
                var line = runtime.Content.MachineLine(id);
                if (line == null) continue;

                var row = Bits.Row();
                row.style.marginTop = 6f;
                row.style.alignItems = Align.Center;

                var text = Bits.Box();
                var says = Bits.Text();
                var note = Bits.Dim(line.Says);
                text.Add(says);
                text.Add(note);
                row.Add(text);
                row.Add(Bits.Grow());

                string which = id;
                var buy = Bits.Knob("", () => Raise(which), "knob--quiet");
                buy.style.minWidth = 118f;
                row.Add(buy);

                var done = Bits.Dim(Lang.T("line.done"));
                done.AddToClassList("t--right");
                done.style.width = 118f;
                row.Add(done);

                _lines.Add(row);
                _rows.Add(new Row { Id = id, Says = says, Buy = buy, Done = done });
            }
        }

        /// <summary>Buys one step. On a guest the host is asked, like every other purchase.</summary>
        static void Raise(string line)
        {
            var thing = MachineThing.Open;
            var runtime = GameRuntime.Instance;
            if (thing == null || runtime == null) return;

            Shop.Order(Shop.LineMark + thing.NetId + "|" + line);
            if (!string.IsNullOrEmpty(Shop.Notice)) MachineThing.Say(Shop.Notice);
        }

        /// <summary>
        /// The size this machine is changed over to. Hidden on everything that has nothing to
        /// change over: a saw cuts billets, and a billet has no diameter.
        /// </summary>
        void Sized(GameRuntime runtime, Machine machine, MachineDef def)
        {
            bool any = Changes(runtime, def);
            Bits.Only(_sizes, any);
            if (!any) return;

            var size = runtime.Content.Size(machine.SizeId);
            if (size == null) size = Plain(runtime, machine);
            if (size == null) return;

            Bits.Say(_size, Lang.T("machine.size.at", size.Display) + "   "
                            + (size.Give > size.Take
                               ? Lang.T("machine.size.gives", size.Give, size.Take)
                               : Lang.T("machine.size.takes", size.Take, size.Give)));
        }

        /// <summary>
        /// The size a machine makes when nobody has changed it over: the one its own recipe
        /// names. Every lathe comes out of the shop set to eight by forty.
        /// </summary>
        static SizeDef Plain(GameRuntime runtime, Machine machine) =>
            runtime.Content.Size(Core.Production.Factory.SizeOf(runtime.Content, machine));

        /// <summary>Whether anything this machine makes comes in sizes.</summary>
        static bool Changes(GameRuntime runtime, MachineDef def)
        {
            if (def == null || runtime.Content.Sizes.Count == 0) return false;

            for (int r = 0; r < def.Recipes.Count; r++)
            {
                var recipe = runtime.Content.Recipe(def.Recipes[r]);
                if (recipe == null) continue;

                for (int o = 0; o < recipe.Output.Count; o++)
                {
                    var item = runtime.Content.Item(recipe.Output[o].Item);
                    if (item != null && !string.IsNullOrEmpty(item.Family)) return true;
                }
            }

            return false;
        }

        /// <summary>
        /// One press, one step thicker, thinner, longer or shorter. The other measure stays,
        /// and at the end of the range it goes round again.
        /// </summary>
        static void Turn(bool thickness, int way)
        {
            var runtime = GameRuntime.Instance;
            var thing = MachineThing.Open;
            if (runtime == null || thing == null) return;

            int index = Index(runtime, thing.Data);
            if (index < 0) return;

            var all = runtime.Content.Sizes;
            var def = thing.Def;

            var now = runtime.Content.Size(thing.Data.SizeId) ?? Plain(runtime, thing.Data);
            if (now == null) return;

            SizeDef next = null, round = null;

            for (int i = 0; i < all.Count; i++)
            {
                var size = all[i];
                if (thickness ? size.Length != now.Length : size.Diameter != now.Diameter) continue;
                if (!Core.Production.Factory.Allows(runtime.Content, def, size.Id)) continue;

                int far = (thickness ? size.Diameter - now.Diameter : size.Length - now.Length) * way;

                if (far > 0 && (next == null || far < Far(next, now, thickness, way))) next = size;
                if (far < 0 && (round == null || far < Far(round, now, thickness, way))) round = size;
            }

            next = next ?? round;
            if (next == null) return;

            if (Shop.SetSize(index, next.Id))
                MachineThing.Say(Lang.T("machine.size.set", next.Display));
        }

        static int Far(SizeDef size, SizeDef now, bool thickness, int way) =>
            (thickness ? size.Diameter - now.Diameter : size.Length - now.Length) * way;

        /// <summary>Who stands at this machine, and one button through everybody who is free.</summary>
        void Who(GameRuntime runtime, Machine machine)
        {
            var hands = runtime.Company.Hands;
            int index = Index(runtime, machine);

            bool any = index >= 0 && hands.Count > 0;
            Bits.Only(_who, any);
            Bits.Only(_next, any);
            if (!any) return;

            var there = hands.At(index);
            Bits.Say(_who, there != null
                ? Lang.T("machine.hand.at", there.Name)
                : Lang.T("machine.hand.none"));
        }

        static void Next()
        {
            var runtime = GameRuntime.Instance;
            var thing = MachineThing.Open;
            if (runtime == null || thing == null) return;

            int index = Index(runtime, thing.Data);
            if (index < 0) return;

            var hands = runtime.Company.Hands;
            var there = hands.At(index);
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
        static string Numbers(GameRuntime runtime, Machine machine, MachineDef def)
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

            float pace = Upgrades.Pace(runtime.Content, machine);
            if (pace > 1.001f) text += ", " + Lang.T("machine.pace", (int)((pace - 1f) * 100f + 0.5f));

            // Where it stands matters as much as what has been put into it.
            if (machine.Rough) text += ", " + Lang.T("machine.open");
            if (machine.Dark) text += ", " + Lang.T("machine.dark");

            return text;
        }

        static void Service()
        {
            var thing = MachineThing.Open;
            if (thing == null) return;

            if (NetGame.IsGuest)
            {
                NetGame.Ask(IntentKind.Service, thing.NetId);
                MachineThing.Say(Lang.T("machine.serviced.guest"));
                return;
            }

            thing.Data.Service();
            MachineThing.Say(Lang.T("machine.serviced"));
        }

        static void Scrap()
        {
            var thing = MachineThing.Open;
            var runtime = GameRuntime.Instance;
            if (thing == null || runtime == null) return;

            if (NetGame.IsGuest)
            {
                NetGame.Ask(IntentKind.Scrap, thing.NetId);
                return;
            }

            string note, kind = thing.Data.KindId;
            if (runtime.Company.Scrap(thing.Data, out note))
                NetGame.Announce(runtime.Company.Crew.Me,
                                 Lang.Pack("did.scrapped", runtime.Company.Crew.Me.Name, "@machine." + kind));
            else
            {
                MachineThing.Say(Lang.T(note));
                return;
            }

            Hand.PutBack();
            thing.Close();
        }
    }
}
