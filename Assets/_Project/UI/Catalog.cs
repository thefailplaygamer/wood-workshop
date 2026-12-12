using System.Collections.Generic;
using UnityEngine.UIElements;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// A page of things to buy. The list is built again when something about the workshop
    /// changed, never every frame, because a list that is rebuilt every frame loses the place
    /// you scrolled to. Only what a price makes of it, able or not, is looked at all the time.
    /// </summary>
    public abstract class Catalog : Sheet
    {
        protected VisualElement List;
        protected Label Money;
        protected Label Note;

        readonly List<Button> _knobs = new List<Button>();
        readonly List<long> _prices = new List<long>();

        string _stamp;

        protected abstract string Headline { get; }
        protected abstract void Shut();
        protected abstract void Build();

        /// <summary>A short word for the state of the workshop. Changes, and the list is new.</summary>
        protected abstract string Stamp(CompanyState company);

        public override bool Away()
        {
            Shut();
            return true;
        }

        protected override VisualElement Raise()
        {
            var veil = Bits.Box("veil");
            var page = Bits.Box("page");
            page.style.maxWidth = 1200f;
            veil.Add(page);

            var top = Bits.Row("bar-top");
            top.Add(Bits.Head(Headline));
            top.Add(Bits.Grow());
            Money = Bits.Text();
            top.Add(Money);
            page.Add(top);

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexShrink = 1f;
            List = scroll.contentContainer;
            page.Add(scroll);

            var bottom = Bits.Row("bar-bottom");
            Note = Bits.Dim();
            bottom.Add(Note);
            bottom.Add(Bits.Grow());
            bottom.Add(Bits.Knob(Lang.T("ui.close"), Shut));
            page.Add(bottom);

            return veil;
        }

        protected override void Opened()
        {
            _stamp = null;
        }

        protected override void Paint()
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Company == null) return;

            var company = runtime.Company;
            Bits.Say(Money, company.Wallet.Balance.ToString());

            string stamp = Stamp(company);
            if (stamp != _stamp)
            {
                _stamp = stamp;
                _knobs.Clear();
                _prices.Clear();
                List.Clear();
                Build();
            }

            long purse = company.Wallet.Balance.Cents;
            for (int i = 0; i < _knobs.Count; i++) Bits.Able(_knobs[i], purse >= _prices[i]);

            Says(Notice());
        }

        protected abstract string Notice();

        void Says(string line)
        {
            bool shown = !string.IsNullOrEmpty(line);
            Bits.Only(Note, shown);
            if (shown) Bits.Say(Note, line);
        }

        protected void Group(string title, string note)
        {
            var group = Bits.Row("group");
            group.Add(Bits.Head(title));

            if (!string.IsNullOrEmpty(note))
            {
                var says = Bits.Dim(note);
                says.style.marginLeft = 16f;
                group.Add(says);
            }

            List.Add(group);
        }

        /// <summary>One line: what it is, what it says for itself, and what happens on the right.</summary>
        protected VisualElement Line(string name, string note, out VisualElement right,
                                     string second = null)
        {
            var row = Bits.Row("line");

            var words = Bits.Box();
            words.style.flexGrow = 1f;
            words.style.flexShrink = 1f;
            words.Add(Bits.Text(name));
            if (!string.IsNullOrEmpty(note)) words.Add(Bits.Dim(note));
            if (!string.IsNullOrEmpty(second)) words.Add(Bits.Dim(second));
            row.Add(words);

            right = Bits.Row();
            right.style.flexShrink = 0f;
            row.Add(right);

            List.Add(row);
            return row;
        }

        /// <summary>A button with a price on it, switched off when the purse is too light.</summary>
        protected Button Price(VisualElement into, long cents, System.Action hit)
        {
            var knob = Bits.Knob(new Money(cents).ToString(), hit);
            knob.style.minWidth = 118f;
            into.Add(knob);

            _knobs.Add(knob);
            _prices.Add(cents);
            return knob;
        }

        protected void State(VisualElement into, string text, string style = "t--dim")
        {
            var label = Bits.Text(text, style);
            label.AddToClassList("t--right");
            label.style.marginRight = 16f;
            label.style.width = 190f;
            into.Add(label);
        }
    }
}
