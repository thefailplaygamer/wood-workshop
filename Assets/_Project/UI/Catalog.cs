using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// Things to buy, a page for every sort of thing. The pages stand on the left, and the one
    /// that is open shows what can be bought now as cards with a picture, then what is still
    /// locked and what is owned already as short lines. A page is built again when something
    /// about the workshop changed and never every frame, or it would lose its scroll place.
    /// </summary>
    public abstract class Catalog : Sheet
    {
        /// <summary>One entry on the left and the page behind it.</summary>
        protected sealed class Tab
        {
            public string Title;
            public string Note;
            public System.Action Build;
        }

        /// <summary>One thing that can be bought right now.</summary>
        protected sealed class Offer
        {
            public string Name;
            public string Says;

            /// <summary>What the picture shows, see <see cref="Portraits"/>.</summary>
            public string Picture;

            public long Cents;
            public System.Action Buy;

            /// <summary>How many of these there are already, or nothing.</summary>
            public string State;

            /// <summary>What it costs to run, in one short line.</summary>
            public string Facts;

            /// <summary>What goes in and what comes out, for a machine.</summary>
            public ItemKey From, To;

            /// <summary>A second thing to do with it, beside buying one.</summary>
            public string Other;
            public System.Action Otherwise;
        }

        VisualElement _list;
        ScrollView _scroll;
        Label _money, _note, _title, _about;

        readonly List<Tab> _tabs = new List<Tab>();
        readonly List<Button> _rail = new List<Button>();

        readonly List<Button> _knobs = new List<Button>();
        readonly List<long> _prices = new List<long>();

        readonly List<Offer> _offers = new List<Offer>();
        readonly List<KeyValuePair<string, string>> _later = new List<KeyValuePair<string, string>>();
        readonly List<KeyValuePair<string, string>> _have = new List<KeyValuePair<string, string>>();

        /// <summary>Pictures that are not painted yet. They come in one a frame.</summary>
        readonly List<KeyValuePair<VisualElement, string>> _blank =
            new List<KeyValuePair<VisualElement, string>>();

        string _stamp;
        int _shown = -1;

        protected abstract string Headline { get; }
        protected abstract int At { get; set; }
        protected abstract void Shut();
        protected abstract string Notice();

        /// <summary>The pages, in the order they stand on the left.</summary>
        protected abstract void Pages();

        /// <summary>A short word for the state of the workshop. Changes, and the page is new.</summary>
        protected abstract string Stamp(CompanyState company);

        protected void Page(string title, string note, System.Action build) =>
            _tabs.Add(new Tab { Title = title, Note = note, Build = build });

        public override bool Away()
        {
            Shut();
            return true;
        }

        protected override VisualElement Raise()
        {
            _tabs.Clear();
            _rail.Clear();
            Pages();

            var veil = Bits.Box("veil");
            var page = Bits.Box("page");
            page.AddToClassList("shop");
            veil.Add(page);

            var top = Bits.Row("bar-top");
            top.Add(Bits.Head(Headline));
            top.Add(Bits.Grow());
            _money = Bits.Head();
            _money.AddToClassList("t--accent");
            top.Add(_money);
            page.Add(top);

            var body = Bits.Box("shop__body");
            page.Add(body);

            var rail = Bits.Box("shop__rail");
            body.Add(rail);

            for (int i = 0; i < _tabs.Count; i++)
            {
                int which = i;
                var knob = Bits.Knob(_tabs[i].Title, () => At = which);
                knob.AddToClassList("tab");
                rail.Add(knob);
                _rail.Add(knob);
            }

            var side = Bits.Box("shop__side");
            body.Add(side);

            _title = Bits.Head();
            side.Add(_title);
            _about = Bits.Dim();
            _about.style.marginBottom = 8f;
            side.Add(_about);

            _scroll = new ScrollView(ScrollViewMode.Vertical);
            _scroll.style.flexGrow = 1f;
            _scroll.style.flexShrink = 1f;
            _list = _scroll.contentContainer;
            side.Add(_scroll);

            var bottom = Bits.Row("bar-bottom");
            _note = Bits.Text("", "t--accent");
            bottom.Add(_note);
            bottom.Add(Bits.Grow());
            bottom.Add(Bits.Knob(Lang.T("ui.close"), Shut));
            page.Add(bottom);

            return veil;
        }

        protected override void Opened() => _stamp = null;

        protected override void Paint()
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Company == null) return;

            var company = runtime.Company;
            Bits.Say(_money, company.Wallet.Balance.ToString());

            int at = Mathf.Clamp(At, 0, _tabs.Count - 1);
            string stamp = at + ":" + Stamp(company);

            if (stamp != _stamp)
            {
                _stamp = stamp;
                Fill(at);
            }

            long purse = company.Wallet.Balance.Cents;
            for (int i = 0; i < _knobs.Count; i++) Bits.Able(_knobs[i], purse >= _prices[i]);

            Hang();

            string line = Notice();
            bool said = !string.IsNullOrEmpty(line);
            Bits.Only(_note, said);
            if (said) Bits.Say(_note, line);
        }

        void Fill(int at)
        {
            _knobs.Clear();
            _prices.Clear();
            _blank.Clear();
            _offers.Clear();
            _later.Clear();
            _have.Clear();
            _list.Clear();

            for (int i = 0; i < _rail.Count; i++) _rail[i].EnableInClassList("tab--lit", i == at);

            Bits.Say(_title, _tabs[at].Title);
            Bits.Say(_about, _tabs[at].Note);

            _tabs[at].Build();
            Flush();

            if (_shown != at) _scroll.scrollOffset = Vector2.zero;
            _shown = at;
        }

        /// <summary>Cheapest first, because that is the order things are bought in.</summary>
        void Flush()
        {
            if (_offers.Count > 0)
            {
                _offers.Sort((a, b) => a.Cents.CompareTo(b.Cents));

                var cards = Bits.Box("cards");
                foreach (var offer in _offers) cards.Add(Card(offer));
                _list.Add(cards);
            }
            else if (_list.childCount == 0)
            {
                _list.Add(Bits.Dim(Lang.T(_later.Count > 0 ? "shop.notyet" : "shop.nothing")));
            }

            Short(Lang.T("shop.later"), _later, "t--dim", true);
            Short(Lang.T("shop.have"), _have, "t--good", false);

            _offers.Clear();
            _later.Clear();
            _have.Clear();
        }

        /// <summary>Two columns of short lines: a name, and one word about it.</summary>
        void Short(string title, List<KeyValuePair<string, string>> lines, string style, bool off)
        {
            if (lines.Count == 0) return;

            Group(title);

            var cards = Bits.Box("cards");
            foreach (var line in lines)
            {
                var row = Bits.Row("line");
                row.AddToClassList("short");

                var name = Bits.Text(line.Key);
                name.style.flexGrow = 1f;
                name.style.flexShrink = 1f;
                if (off) name.AddToClassList("t--dim");
                row.Add(name);

                var why = Bits.Text(line.Value, style);
                why.AddToClassList("small");
                why.AddToClassList("t--right");
                row.Add(why);

                cards.Add(row);
            }
            _list.Add(cards);
        }

        VisualElement Card(Offer offer)
        {
            var card = Bits.Box("offer");

            var picture = Bits.Box("offer__picture");
            card.Add(picture);
            if (offer.Picture != null)
                _blank.Add(new KeyValuePair<VisualElement, string>(picture, offer.Picture));

            var words = Bits.Box("offer__words");
            card.Add(words);

            var head = Bits.Row();
            var name = Bits.Text(offer.Name, "offer__name");
            head.Add(name);

            if (!string.IsNullOrEmpty(offer.State))
            {
                var state = Bits.Text(offer.State, "t--good");
                state.AddToClassList("small");
                state.style.flexShrink = 0f;
                head.Add(state);
            }
            words.Add(head);

            if (!string.IsNullOrEmpty(offer.Says))
            {
                var says = Bits.Dim(offer.Says);
                says.AddToClassList("small");
                words.Add(says);
            }

            words.Add(Bits.Grow());

            var foot = Bits.Row();
            foot.style.marginTop = 4f;
            words.Add(foot);

            if (!offer.From.IsEmpty && !offer.To.IsEmpty)
            {
                foot.Add(Small(offer.From));
                foot.Add(new Arrow());
                foot.Add(Small(offer.To));
            }

            var facts = Bits.Dim(offer.Facts ?? "");
            facts.AddToClassList("small");
            facts.style.flexGrow = 1f;
            facts.style.flexShrink = 1f;
            facts.style.marginLeft = offer.From.IsEmpty ? 0f : 8f;
            foot.Add(facts);

            if (offer.Otherwise != null)
            {
                var other = Bits.Knob(offer.Other, offer.Otherwise, "knob--quiet");
                other.style.marginRight = 8f;
                foot.Add(other);
            }

            if (offer.Buy != null)
            {
                bool hire = offer.Cents <= 0;
                var knob = Bits.Knob(hire ? offer.Other : new Money(offer.Cents).ToString(), offer.Buy,
                                     "knob--strong");
                knob.style.flexShrink = 0f;
                foot.Add(knob);
                _knobs.Add(knob);
                _prices.Add(offer.Cents);
            }

            return card;
        }

        static VisualElement Small(ItemKey key)
        {
            var runtime = GameRuntime.Instance;
            var icon = new Icon();
            icon.style.width = 26f;
            icon.style.height = 26f;
            icon.style.flexShrink = 0f;
            icon.Show(key, runtime != null ? runtime.Content : null);
            return icon;
        }

        /// <summary>Hangs up the pictures that are ready, one new one a frame.</summary>
        void Hang()
        {
            for (int i = _blank.Count - 1; i >= 0; i--)
            {
                var picture = Portraits.Of(_blank[i].Value);
                if (picture == null) continue;

                _blank[i].Key.style.backgroundImage = Background.FromRenderTexture(picture);
                _blank.RemoveAt(i);
            }
        }

        protected void Sell(Offer offer) => _offers.Add(offer);
        protected void Later(string name, string why) => _later.Add(new KeyValuePair<string, string>(name, why));
        protected void Have(string name, string where) => _have.Add(new KeyValuePair<string, string>(name, where));

        /// <summary>
        /// A heading inside a page. What was offered up to here is laid out first, so two
        /// headings keep their own cards.
        /// </summary>
        protected void Group(string title)
        {
            var group = Bits.Text(title, "group");
            _list.Add(group);
        }

        /// <summary>Lays out what was offered so far, for a page with more than one part.</summary>
        protected void Part(string title)
        {
            if (_offers.Count > 0 || _later.Count > 0 || _have.Count > 0) Flush();
            Group(title);
        }

        /// <summary>One line of its own, with a button on the right.</summary>
        protected void Line(string name, string note, string knob, System.Action hit)
        {
            var row = Bits.Row("line");

            var words = Bits.Box();
            words.style.flexGrow = 1f;
            words.style.flexShrink = 1f;
            words.Add(Bits.Text(name));
            if (!string.IsNullOrEmpty(note))
            {
                var dim = Bits.Dim(note);
                dim.AddToClassList("small");
                words.Add(dim);
            }
            row.Add(words);

            if (hit != null) row.Add(Bits.Knob(knob, hit, "knob--quiet"));
            _list.Add(row);
        }

        protected void Remark(string line) => _list.Add(Bits.Dim(line));

        protected static string Standing(int many) =>
            many <= 0 ? null
            : many == 1 ? Lang.T("shop.standing.one")
            : Lang.T("shop.standing.many", many);
    }

    /// <summary>A small triangle between what goes in and what comes out.</summary>
    public sealed class Arrow : VisualElement
    {
        public Arrow()
        {
            pickingMode = PickingMode.Ignore;
            style.width = 16f;
            style.height = 12f;
            style.flexShrink = 0f;
            generateVisualContent += Paint;
        }

        void Paint(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            var box = contentRect;

            painter.fillColor = new Color(0.95f, 0.93f, 0.89f, 0.5f);
            painter.BeginPath();
            painter.MoveTo(new Vector2(box.xMin + 5f, box.yMin + 1f));
            painter.LineTo(new Vector2(box.xMax - 4f, box.center.y));
            painter.LineTo(new Vector2(box.xMin + 5f, box.yMax - 1f));
            painter.ClosePath();
            painter.Fill();
        }
    }
}
