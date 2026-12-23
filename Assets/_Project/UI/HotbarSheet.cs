using UnityEngine;
using UnityEngine.UIElements;
using WoodWorkshop.Core;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// Nine slots along the bottom edge. The lit one is in your hand, and the bar beside them
    /// is how loaded you are, which is what decides your walking speed.
    /// </summary>
    public sealed class HotbarSheet : Sheet
    {
        public override bool Quietly => true;

        protected override bool Wanted =>
            !MenuSheet.Blocking && Lathe.Active == null && GameRuntime.Instance != null;

        const float Size = 74f;

        readonly Icon[] _icons = new Icon[PlayerPack.SlotCount];
        readonly Label[] _counts = new Label[PlayerPack.SlotCount];
        readonly VisualElement[] _cells = new VisualElement[PlayerPack.SlotCount];

        Label _name, _load;
        Meter _bar;

        protected override VisualElement Raise()
        {
            var sheet = Bits.Box("sheet--quiet");

            var foot = Bits.Box();
            foot.style.position = Position.Absolute;
            foot.style.left = 0f;
            foot.style.right = 0f;
            foot.style.bottom = 54f;
            foot.style.alignItems = Align.Center;

            var row = Bits.Row();
            row.style.alignItems = Align.FlexEnd;

            for (int i = 0; i < _cells.Length; i++)
            {
                var cell = new VisualElement();
                cell.AddToClassList("slot");
                cell.style.width = Size;
                cell.style.height = Size;
                cell.style.marginRight = 6f;
                cell.style.marginBottom = 0f;

                var icon = new Icon();
                icon.style.position = Position.Absolute;
                icon.style.left = 6f;
                icon.style.top = 10f;
                icon.style.right = 6f;
                icon.style.bottom = 16f;
                cell.Add(icon);

                var count = new Label();
                count.AddToClassList("slot__count");
                cell.Add(count);

                var number = new Label((i + 1).ToString());
                number.AddToClassList("slot__index");
                cell.Add(number);

                _cells[i] = cell;
                _icons[i] = icon;
                _counts[i] = count;
                row.Add(cell);
            }

            var side = Bits.Box();
            side.style.marginLeft = 8f;
            side.style.marginBottom = 4f;

            _load = Bits.Dim();
            side.Add(_load);

            _bar = new Meter();
            _bar.Root.style.width = 120f;
            side.Add(_bar.Root);

            row.Add(side);
            foot.Add(row);

            _name = Bits.Text("", "t--centre");
            _name.AddToClassList("shadow");
            _name.style.marginTop = 4f;
            foot.Add(_name);

            sheet.Add(foot);
            return sheet;
        }

        protected override void Paint()
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Company == null) return;

            var pack = runtime.Company.Pack;

            for (int i = 0; i < _cells.Length; i++)
            {
                var slot = pack.Items.Slot(i);
                bool picked = i == pack.Selected;

                _cells[i].EnableInClassList("slot--lit", picked);
                _icons[i].Show(slot.Key, runtime.Content);
                Bits.Say(_counts[i], slot.Count > 1 ? "x" + slot.Count : "");
            }

            // The name only for the one in hand. Nine names at once is a wall of text.
            var held = pack.Items.Slot(pack.Selected);
            Bits.Only(_name, !held.IsEmpty);
            if (!held.IsEmpty) Bits.Say(_name, runtime.Content.DisplayName(held.Key));

            float limit = runtime.Company.CarryLimit;
            float load = pack.Load(limit);

            // Who takes the other end stands in the same line as the weight, because that is
            // the line somebody looks at when the trunk will not go in.
            var me = runtime.Company.Crew.Me;
            string helping = me != null && me.Helpers > 0 ? "  " + Lang.T("ui.pack.together") : "";

            Bits.Say(_load, Lang.T("ui.pack.load", Mathf.RoundToInt(pack.Weight),
                                   Mathf.RoundToInt(limit)) + helping);
            _bar.Set(load);
            _bar.Tone(load < 0.6f ? "bar__fill--good" : (load < 0.95f ? null : "bar__fill--bad"));
        }
    }
}
