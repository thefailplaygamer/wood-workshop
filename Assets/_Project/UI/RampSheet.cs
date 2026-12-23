using UnityEngine.UIElements;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// The ramp. Nothing here sells: what lies on it is already sold. The window is for laying
    /// something on by hand and for seeing what the line brings in.
    /// </summary>
    public sealed class RampSheet : Pane
    {
        protected override bool Wanted => ShippingRamp.Open != null;

        SlotGrid _bed;
        Label _waiting, _sofar, _empty;

        protected override VisualElement Raise()
        {
            var veil = Card(Lang.T("ui.ramp.title"));

            Body.Add(Bits.Dim(Lang.T("ui.ramp.note",
                                    (int)(Pricing.Rules(GameRuntime.Instance != null
                                                        ? GameRuntime.Instance.Content : null)
                                          .RampCut * 100f))));

            var row = Bits.Row();
            row.style.alignItems = Align.FlexStart;
            row.style.marginTop = 8f;

            _bed = new SlotGrid(6);
            row.Add(_bed);

            var side = Bits.Box();
            side.style.marginLeft = 24f;
            side.Add(Bits.Dim(Lang.T("ui.ramp.waiting")));

            _waiting = Bits.Number();
            side.Add(_waiting);

            _sofar = Bits.Dim();
            _sofar.style.marginTop = 8f;
            side.Add(_sofar);

            row.Add(side);
            Body.Add(row);

            _empty = Bits.Dim(Lang.T("ui.ramp.empty"));
            Body.Add(_empty);

            return veil;
        }

        protected override void Shut()
        {
            Hand.PutBack();

            var ramp = ShippingRamp.Open;
            if (ramp != null) ramp.Close();
        }

        protected override void Paint()
        {
            var runtime = GameRuntime.Instance;
            if (ShippingRamp.Open == null || runtime == null) return;

            var company = runtime.Company;

            Hand.Pair(company.Ramp, (int)Holder.Ramp, company.Pack.Items, (int)Holder.Pack,
                      company.CarryLimit, company.Pack);

            _bed.Show(company.Ramp, runtime.Content, (int)Holder.Ramp);
            Pack();

            Bits.Say(_waiting, Shipping.Waiting(company, runtime.Content).ToString());
            Bits.Say(_sofar, Lang.T("ui.ramp.sofar", GameText.Pieces(company.Shipped),
                                    new Money(company.ShippedCents)));
            Bits.Only(_empty, company.Ramp.TotalItems == 0);
            Says(null);
        }
    }
}
