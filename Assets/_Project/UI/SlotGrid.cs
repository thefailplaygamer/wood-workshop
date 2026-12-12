using UnityEngine;
using UnityEngine.UIElements;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// A grid of slots you move things between. Left button takes a whole stack, right button
    /// one piece, shift throws a stack to the other side of the window. The rules are all in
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

        /// <summary>Letting go over another window's slot puts the stack down there.</summary>
        void Up(int index, PointerUpEvent e)
        {
            if (_inventory == null || e.button != 0) return;
            if (!Hand.Dragging || Hand.From == _inventory) return;
            if (!Hand.Fits(_only, Hand.Held)) { Refuse(); return; }

            Hand.Place(_inventory, _where, index, _limit, _pack);
            Paint();
            e.StopPropagation();
        }

        void Refuse() =>
            Game.Remark.Say(Lang.T(string.IsNullOrEmpty(_onlyNote) ? "ui.only" : _onlyNote));
    }

    /// <summary>The stack hanging on the cursor, over every window.</summary>
    public sealed class HandSheet : Sheet
    {
        public override bool OnTop => true;

        protected override bool Wanted => Hand.Dragging;

        VisualElement _box;
        Icon _icon;
        Label _count;
        Vector2 _at;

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

            var ui = Ui.Instance;
            if (ui != null && ui.Root != null)
                ui.Root.RegisterCallback<PointerMoveEvent>(e => _at = e.position);

            return sheet;
        }

        protected override void Paint()
        {
            _icon.Show(Hand.Held, Content());
            Bits.Say(_count, Hand.HeldCount > 1 ? "x" + Hand.HeldCount : "");

            _box.style.left = _at.x - 26f;
            _box.style.top = _at.y - 26f;
        }

        static ContentDatabase Content()
        {
            var runtime = Game.GameRuntime.Instance;
            return runtime != null ? runtime.Content : null;
        }
    }
}
