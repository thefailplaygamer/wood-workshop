using UnityEngine.UIElements;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// What the game remarks: too heavy, not your wood, Jonas is carrying with you. It has a
    /// plate of its own in the upper part of the picture and stays out of the line under the
    /// cross hairs, because that one says what the key does. Over a window it moves up to the
    /// edge, so it is still read there and covers nothing.
    /// </summary>
    public sealed class RemarkSheet : Sheet
    {
        public override bool OnTop => true;

        protected override bool Wanted => Remark.Saying != null && !MenuSheet.Blocking;

        VisualElement _place;
        Label _line;

        protected override VisualElement Raise()
        {
            _place = Bits.Box("remark");
            _place.pickingMode = PickingMode.Ignore;

            var plate = Bits.Box("remark__plate");
            plate.pickingMode = PickingMode.Ignore;
            _place.Add(plate);

            _line = Bits.Text("", "remark__line");
            _line.pickingMode = PickingMode.Ignore;
            plate.Add(_line);

            return _place;
        }

        protected override void Paint()
        {
            Bits.Say(_line, Remark.Saying);
            _place.style.top = InputGate.Mode == InputGate.State.Play
                ? Length.Percent(20f) : new Length(10f);
        }
    }
}
