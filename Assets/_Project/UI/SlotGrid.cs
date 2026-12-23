using UnityEngine;
using UnityEngine.UIElements;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// A grid of slots you move things between. Left button takes a whole stack, right button
    /// one piece, shift throws a stack to the other side of the window. Dragging and clicking
    /// twice both work: whoever lets go over another slot has put the stack down, whoever lets
    /// go over the same one carries it until the next click. The rules are all in
    /// <see cref="Hand"/>; this only shows them and takes the clicks.
    /// </summary>
    public sealed class SlotGrid : VisualElement
    {
        Inventory _inventory;
        ContentDatabase _content;
        int _where = -1;
        string _only, _onlyNote;
        float _limit;
        PlayerPack _pack;
        bool _numbered;

        /// <summary>The selected slot, for the pack. Below zero means none.</summary>
        public int Lit = -1;

        /// <summary>Where the button went down, so letting go there again is a plain click.</summary>
        static SlotGrid _pressed;
        static int _pressedAt = -1;

        /// <summary>The slot under the mouse, for the name that hangs beside it.</summary>
        static SlotGrid _over;
        static int _overAt = -1;

        /// <summary>What lies under the mouse right now. Empty over nothing.</summary>
        public static ItemKey Pointed
        {
            get
            {
                if (_over == null || _over.panel == null || _over._inventory == null) return default;
                if (_overAt < 0 || _overAt >= _over._inventory.SlotCount) return default;

                // A window that was closed under the mouse never says that the mouse left.
                for (VisualElement e = _over; e != null; e = e.parent)
                    if (e.style.display == DisplayStyle.None) return default;

                return _over._inventory.Slot(_overAt).Key;
            }
        }

        /// <summary>Puts the mouse over a slot of the first grid in there, for a picture or a test.</summary>
        public static void Point(VisualElement inside, int index)
        {
            var grid = inside.Q<SlotGrid>(className: "grid");
            if (grid == null || index >= grid.childCount) return;

            _over = grid;
            _overAt = index;
            HandSheet.At = grid[index].worldBound.center;
        }

        public SlotGrid(int columns, bool numbered = false)
        {
            AddToClassList("grid");
            style.maxWidth = columns * 56f;
            _numbered = numbered;
        }

        public void Show(Inventory inventory, ContentDatabase content, int where,
                         float weightLimit = 0f, PlayerPack pack = null,
                         string only = null, string onlyNote = null)
        {
            _inventory = inventory;
            _content = content;
            _where = where;
            _limit = weightLimit;
            _pack = pack;
            _only = only;
            _onlyNote = onlyNote;

            int want = inventory != null ? inventory.SlotCount : 0;

            while (childCount < want) Add(Cell(childCount));
            for (int i = childCount - 1; i >= want; i--) RemoveAt(i);

            Paint();
        }

        VisualElement Cell(int index)
        {
            var cell = new VisualElement();
            cell.AddToClassList("slot");

            var icon = new Icon();
            icon.style.position = Position.Absolute;
            icon.style.left = 4f;
            icon.style.top = 4f;
            icon.style.right = 4f;
            icon.style.bottom = 12f;
            cell.Add(icon);

            var count = new Label();
            count.AddToClassList("slot__count");
            cell.Add(count);

            if (_numbered)
            {
                var number = new Label((index + 1).ToString());
                number.AddToClassList("slot__index");
                cell.Add(number);
            }

            cell.RegisterCallback<PointerDownEvent>(e => Down(index, e));
            cell.RegisterCallback<PointerUpEvent>(e => Up(index, e));
            cell.RegisterCallback<PointerEnterEvent>(e => { _over = this; _overAt = index; });
            cell.RegisterCallback<PointerLeaveEvent>(e =>
            {
                if (_over == this && _overAt == index) _over = null;
            });

            return cell;
        }

        public void Paint()
        {
            if (_inventory == null) return;

            for (int i = 0; i < childCount && i < _inventory.SlotCount; i++)
            {
                var cell = this[i];
                var slot = _inventory.Slot(i);

                ((Icon)cell[0]).Show(slot.Key, _content);
                Bits.Say((Label)cell[1], slot.Count > 1 ? "x" + slot.Count : "");
                cell.EnableInClassList("slot--lit", i == Lit);
            }
        }

        void Down(int index, PointerDownEvent e)
        {
            if (_inventory == null) return;

            HandSheet.At = e.position;
            _pressed = Hand.Dragging ? null : this;
            _pressedAt = index;

            if (e.button == 0 && e.shiftKey && !Hand.Dragging)
            {
                Hand.Throw(_inventory, _where, index);
            }
            else if (e.button == 0)
            {
                if (Hand.Dragging)
                {
                    if (!Hand.Fits(_only, Hand.Held)) { Refuse(); e.StopPropagation(); return; }
                    Hand.Place(_inventory, _where, index, _limit, _pack);
                }
                else Hand.Lift(_inventory, _where, index, false);
            }
            else if (e.button == 1)
            {
                if (Hand.Dragging)
                {
                    if (!Hand.Fits(_only, Hand.Held)) { Refuse(); e.StopPropagation(); return; }
                    Hand.PlaceOne(_inventory, _where, index, _limit, _pack);
                }
                else Hand.Lift(_inventory, _where, index, true);
            }
            else return;

            Paint();
            e.StopPropagation();
        }

        /// <summary>Letting go over another slot than the one it came from puts the stack down.</summary>
        void Up(int index, PointerUpEvent e)
        {
            if (_inventory == null) return;
            e.StopPropagation();

            // Without a press that picked something up this is the end of a plain click.
            var pressed = _pressed;
            _pressed = null;
            if (pressed == null || !Hand.Dragging) return;
            if (pressed == this && _pressedAt == index) return;

            if (Hand.Fits(_only, Hand.Held)) Hand.Drop(_inventory, _where, index, _limit, _pack);
            else { Refuse(); Hand.PutBack(); }

            Paint();
            pressed.Paint();
        }

        /// <summary>
        /// Letting go over nothing at all. The slots stop the event, so whatever arrives at the
        /// window missed every one of them, and the stack goes back home.
        /// </summary>
        public static void Missed(PointerUpEvent e)
        {
            var pressed = _pressed;
            _pressed = null;
            if (pressed == null || !Hand.Dragging) return;

            Hand.PutBack();
            pressed.Paint();
        }

        void Refuse() =>
            Game.Remark.Say(Lang.T(string.IsNullOrEmpty(_onlyNote) ? "ui.only" : _onlyNote));
    }

    /// <summary>The stack hanging on the cursor, over every window.</summary>
    public sealed class HandSheet : Sheet
    {
        public override bool OnTop => true;

        protected override bool Wanted => Hand.Dragging;

        /// <summary>Where the mouse is, in the numbers of the panel.</summary>
        public static Vector2 At;

        VisualElement _box;
        Icon _icon;
        Label _count;

        protected override VisualElement Raise()
        {
            var sheet = Bits.Box("sheet--quiet");

            _box = new VisualElement();
            _box.AddToClassList("slot");
            _box.AddToClassList("slot--lit");
            _box.style.position = Position.Absolute;
            _box.style.width = 52f;
            _box.style.height = 52f;

            _icon = new Icon();
            _icon.style.position = Position.Absolute;
            _icon.style.left = 3f;
            _icon.style.top = 3f;
            _icon.style.right = 3f;
            _icon.style.bottom = 12f;
            _box.Add(_icon);

            _count = new Label();
            _count.AddToClassList("slot__count");
            _box.Add(_count);

            sheet.Add(_box);

            // It hangs exactly under the mouse. If it took clicks, no slot would ever see one.
            Bits.Air(sheet);
            return sheet;
        }

        protected override void Paint()
        {
            _icon.Show(Hand.Held, Content());
            Bits.Say(_count, Hand.HeldCount > 1 ? "x" + Hand.HeldCount : "");

            _box.style.left = At.x - 26f;
            _box.style.top = At.y - 26f;
        }

        static ContentDatabase Content()
        {
            var runtime = Game.GameRuntime.Instance;
            return runtime != null ? runtime.Content : null;
        }
    }

    /// <summary>The name of what lies under the mouse, for every slot in every window.</summary>
    public sealed class TipSheet : Sheet
    {
        public override bool OnTop => true;

        protected override bool Wanted => !Hand.Dragging && !SlotGrid.Pointed.IsEmpty;

        VisualElement _box;
        Label _name;

        protected override VisualElement Raise()
        {
            var sheet = Bits.Box("sheet--quiet");

            _box = Bits.Box("tip");
            _name = Bits.Text();
            _box.Add(_name);
            sheet.Add(_box);

            Bits.Air(sheet);
            return sheet;
        }

        protected override void Paint()
        {
            var runtime = Game.GameRuntime.Instance;
            if (runtime == null) return;

            Bits.Say(_name, runtime.Content.DisplayName(SlotGrid.Pointed));

            // Beside the mouse, and on its other side where the screen ends.
            float width = _box.layout.width, wide = Root.layout.width;
            float left = HandSheet.At.x + 18f;
            if (!float.IsNaN(width) && !float.IsNaN(wide) && left + width > wide - 8f)
                left = HandSheet.At.x - width - 12f;

            _box.style.left = left;
            _box.style.top = HandSheet.At.y + 18f;
        }
    }
}
