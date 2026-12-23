using UnityEngine.UIElements;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// The board beside the door. Offers above, what you took on below, and the only button
    /// that does anything is the one on an order the store can really cover.
    /// </summary>
    public sealed class OrderSheet : Sheet
    {
        protected override bool Wanted => Noticeboard.Open != null;

        Label _name, _note;
        VisualElement _offers, _taken;
        Label _noOffers, _noTaken;

        protected override VisualElement Raise()
        {
            var veil = Bits.Box("veil");
            var page = Bits.Box("page");
            page.style.maxWidth = 1100f;
            veil.Add(page);

            var top = Bits.Row("bar-top");
            top.Add(Bits.Head(Lang.T("ui.board.title")));
            top.Add(Bits.Grow());
            _name = Bits.Text();
            top.Add(_name);
            page.Add(top);

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexShrink = 1f;

            var head = Bits.Row("group");
            head.Add(Bits.Head(Lang.T("ui.board.offers")));
            scroll.Add(head);

            _offers = Bits.Box();
            scroll.Add(_offers);
            _noOffers = Bits.Dim(Lang.T("ui.board.none.offers"));
            scroll.Add(_noOffers);

            var head2 = Bits.Row("group");
            head2.Add(Bits.Head(Lang.T("ui.board.taken")));
            scroll.Add(head2);

            _taken = Bits.Box();
            scroll.Add(_taken);
            _noTaken = Bits.Dim(Lang.T("ui.board.none.taken"));
            scroll.Add(_noTaken);

            page.Add(scroll);

            var bottom = Bits.Row("bar-bottom");
            _note = Bits.Dim();
            bottom.Add(_note);
            bottom.Add(Bits.Grow());
            bottom.Add(Bits.Knob(Lang.T("ui.close"), Shut));
            page.Add(bottom);

            return veil;
        }

        static void Shut()
        {
            var board = Noticeboard.Open;
            if (board != null) board.Close();
        }

        public override bool Away()
        {
            Shut();
            return true;
        }

        protected override void Paint()
        {
            var runtime = GameRuntime.Instance;
            if (Noticeboard.Open == null || runtime == null) return;

            Bits.Say(_name, Lang.T("ui.board.reputation", runtime.Company.Reputation));

            int offers = Fill(_offers, runtime, false);
            int taken = Fill(_taken, runtime, true);

            Bits.Only(_noOffers, offers == 0);
            Bits.Only(_noTaken, taken == 0);

            Says(Noticeboard.Notice);
        }

        void Says(string line)
        {
            bool shown = !string.IsNullOrEmpty(line);
            Bits.Only(_note, shown);
            if (shown) Bits.Say(_note, line);
        }

        /// <summary>One half of the board, rebuilt only when the list of orders changed.</summary>
        int Fill(VisualElement into, GameRuntime runtime, bool taken)
        {
            int at = 0;

            foreach (var order in runtime.Company.Orders.All)
            {
                if (order.Taken != taken) continue;

                if (at >= into.childCount) into.Add(Line(taken));
                var row = into[at++];
                Bits.Only(row, true);

                var words = row[0];
                Bits.Say((Label)words[0], Noticeboard.Name(runtime, order));

                double hours = order.HoursLeft(runtime.Company.Clock);
                int have = OrderBoard.Stock(order, runtime.Company);
                Bits.Say((Label)words[1], Lang.T("ui.board.due", hours.ToString("0.0")) + "   "
                                          + Lang.T("ui.board.have", have, order.Count));

                string from = Noticeboard.From(runtime, order);
                Bits.Only(words[2], from.Length > 0);
                Bits.Say((Label)words[2], from);

                Bits.Say((Label)row[1], new Money(order.PayCents).ToString());

                // The button keeps its click and only learns which order it stands for. A new
                // click every frame would throw away the press before the finger is up again.
                var button = (Button)row[2];
                button.userData = order.Id;

                if (taken) Bits.Able(button, OrderBoard.Ready(order, runtime.Company));
            }

            for (int i = at; i < into.childCount; i++) Bits.Only(into[i], false);
            return at;
        }

        static VisualElement Line(bool taken)
        {
            var row = Bits.Row("line");

            var words = Bits.Box();
            words.style.flexGrow = 1f;
            words.Add(Bits.Text());
            words.Add(Bits.Dim());
            words.Add(Bits.Dim());
            row.Add(words);

            var pay = Bits.Text("", "t--right");
            pay.style.width = 140f;
            row.Add(pay);

            Button button = null;
            button = Bits.Knob(Lang.T(taken ? "ui.board.hand" : "ui.board.take"), () =>
            {
                string id = button.userData as string;
                if (string.IsNullOrEmpty(id)) return;

                if (taken) Noticeboard.Hand(id);
                else Noticeboard.Take(id);
            });
            row.Add(button);
            return row;
        }
    }
}
