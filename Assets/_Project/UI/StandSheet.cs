using System.Collections.Generic;
using UnityEngine.UIElements;
using WoodWorkshop.Core;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// The counter. Only what lies here is for sale, so laying it out is the work and the
    /// button only turns it into money.
    /// </summary>
    public sealed class StandSheet : Pane
    {
        protected override bool Wanted => SalesStand.Open != null;

        SlotGrid _counter;
        Label _worth, _empty;
        VisualElement _prices;
        Button _sell;

        protected override VisualElement Raise()
        {
            var veil = Card(Lang.T("ui.stand.title"));

            var row = Bits.Row();
            row.style.alignItems = Align.FlexStart;

            _counter = new SlotGrid(6);
            row.Add(_counter);

            var side = Bits.Box();
            side.style.marginLeft = 24f;
            side.Add(Bits.Dim(Lang.T("ui.stand.counter")));

            _worth = Bits.Number();
            side.Add(_worth);

            _prices = Bits.Box();
            _prices.style.marginTop = 8f;
            side.Add(_prices);

            row.Add(side);
            Body.Add(row);

            _empty = Bits.Dim(Lang.T("ui.stand.empty"));
            Body.Add(_empty);

            _sell = Bits.Knob("", Sell, "knob--strong");
            Bottom.Insert(0, _sell);

            return veil;
        }

        protected override void Shut()
        {
            Hand.PutBack();

            var stand = SalesStand.Open;
            if (stand != null) stand.Close();
        }

        static void Sell()
        {
            // The money belongs to the company, so the host counts it.
            if (NetGame.IsGuest) NetGame.Ask(Net.IntentKind.Sell);
            else SalesStand.Sell();
        }

        protected override void Paint()
        {
            var runtime = GameRuntime.Instance;
            if (SalesStand.Open == null || runtime == null) return;

            var company = runtime.Company;

            Hand.Pair(company.Stand, (int)Holder.Stand, company.Pack.Items, (int)Holder.Pack,
                      company.CarryLimit, company.Pack);

            _counter.Show(company.Stand, runtime.Content, (int)Holder.Stand);
            Pack();

            var total = SalesStand.Value(runtime);
            Bits.Say(_worth, total.ToString());
            Bits.Only(_empty, company.Stand.TotalItems == 0);

            _sell.text = Lang.T("ui.stand.sell", total);
            Bits.Able(_sell, total.Cents > 0 && !Hand.Dragging);

            Prices(runtime);
            Says(SalesStand.Notice);
        }

        /// <summary>
        /// What the trade pays today for what lies on the counter. Only for that, because a
        /// list of every price in the game is a list nobody reads.
        /// </summary>
        void Prices(GameRuntime runtime)
        {
            var company = runtime.Company;
            var seen = new List<string>();
            int at = 0;

            foreach (var slot in company.Stand.Used())
            {
                if (seen.Contains(slot.Key.ItemId)) continue;
                seen.Add(slot.Key.ItemId);

                float factor = company.Market.Factor(slot.Key.ItemId, company.Clock);
                int glut = company.Market.Glut(slot.Key.ItemId);

                var item = runtime.Content.Item(slot.Key.ItemId);
                string name = item != null ? item.Display : slot.Key.ItemId;

                string text = Lang.T("ui.market.price", name, (int)(factor * 100f));
                if (glut > 0) text += " " + Lang.T("ui.market.glut", glut);

                if (at >= _prices.childCount) _prices.Add(Bits.Dim());
                var line = (Label)_prices[at++];
                Bits.Only(line, true);
                Bits.Say(line, text);

                if (at >= 5) break;
            }

            for (int i = at; i < _prices.childCount; i++) Bits.Only(_prices[i], false);
        }
    }
}
