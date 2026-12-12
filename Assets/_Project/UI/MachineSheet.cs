using UnityEngine.UIElements;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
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
        Label _says, _numbers, _who;
        Button _service, _scrap, _next;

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
            Who(runtime, machine);

            Bits.Only(_service, def != null && machine.Wear(def) > 0.5f);
            Says(MachineThing.Notice ?? Lang.T("ui.drag.hint"));
        }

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

            string note;
            if (!runtime.Company.Scrap(thing.Data, out note))
            {
                MachineThing.Say(note);
                return;
            }

            Hand.PutBack();
            thing.Close();
        }
    }
}
