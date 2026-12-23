using UnityEngine.UIElements;
using WoodWorkshop.Core;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// The store, slot by slot, with your own slots underneath. Shift and a click throws a
    /// stack across, which is how most things travel once you know the window.
    /// </summary>
    public sealed class CrateSheet : Pane
    {
        protected override bool Wanted => Crate.Open != null;

        SlotGrid _store;
        Label _count;

        protected override VisualElement Raise()
        {
            var veil = Card("");

            _count = Bits.Text();
            Top.Add(_count);

            _store = new SlotGrid(8);
            Body.Add(_store);

            return veil;
        }

        protected override void Shut()
        {
            Hand.PutBack();

            var crate = Crate.Open;
            if (crate != null) crate.Close();
        }

        protected override void Paint()
        {
            var crate = Crate.Open;
            var runtime = GameRuntime.Instance;
            if (crate == null || runtime == null) return;

            var company = runtime.Company;

            Bits.Say(Title, Lang.T(crate.Label));
            var inside = crate.In(company);

            Bits.Say(_count, GameText.Pieces(inside.TotalItems));

            Hand.Pair(inside, (int)crate.Holds, company.Pack.Items, (int)Holder.Pack,
                      company.CarryLimit, company.Pack, crate.Only, crate.OnlyNote);

            _store.Show(inside, runtime.Content, (int)crate.Holds,
                        only: crate.Only, onlyNote: crate.OnlyNote);
            Pack();
            Says(Crate.Notice ?? Lang.T("ui.drag.hint"));
        }
    }
}
