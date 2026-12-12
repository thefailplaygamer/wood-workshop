using UnityEngine;
using UnityEngine.UIElements;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// The notice on the wall. The act on the left with what it still takes, the whole ladder
    /// on the right, locked rungs included and with the reason beside them. Nothing is bought
    /// here: this is the answer to what am I working towards, and nothing else.
    /// </summary>
    public sealed class BoardSheet : Sheet
    {
        protected override bool Wanted => Board.Open;

        Label _money, _act, _after;
        Meter _part;
        VisualElement _goals, _ladder;

        protected override VisualElement Raise()
        {
            var veil = Bits.Box("veil");
            var page = Bits.Box("page");
            veil.Add(page);

            var top = Bits.Row("bar-top");
            top.Add(Bits.Head(Lang.T("board.title")));
            top.Add(Bits.Grow());
            _money = Bits.Text();
            top.Add(_money);
            page.Add(top);

            var body = Bits.Row();
            body.style.flexGrow = 1f;
            body.style.alignItems = Align.Stretch;

            var left = Bits.Box();
            left.style.width = 440f;
            left.style.marginRight = 24f;

            _act = Bits.Head();
            left.Add(_act);

            _part = new Meter();
            _part.Root.style.marginTop = 8f;
            _part.Root.style.marginBottom = 16f;
            left.Add(_part.Root);

            _goals = Bits.Box();
            left.Add(_goals);

            _after = Bits.Dim();
            _after.style.marginTop = 16f;
            left.Add(_after);

            body.Add(left);

            var right = new ScrollView(ScrollViewMode.Vertical);
            right.style.flexGrow = 1f;
            _ladder = right.contentContainer;
            body.Add(right);

            page.Add(body);

            var bottom = Bits.Row("bar-bottom");
            bottom.Add(Bits.Dim(Lang.T("board.hint")));
            bottom.Add(Bits.Grow());
            bottom.Add(Bits.Knob(Lang.T("ui.close"), Board.Close));
            page.Add(bottom);

            return veil;
        }

        public override bool Away()
        {
            Board.Close();
            return true;
        }

        protected override void Opened() => Ladder();

        protected override void Paint()
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Company == null) return;

            var company = runtime.Company;
            Bits.Say(_money, company.Wallet.Balance.ToString());

            var act = Acts.Current(runtime.Content, company);
            if (act == null) return;

            Bits.Say(_act, act.Display);
            _part.Set(Acts.Part(act, runtime.Content, company));

            var goals = Acts.Of(act, runtime.Content, company);

            // One row per goal, built the first time and only written to after that.
            while (_goals.childCount < goals.Count) _goals.Add(Goal());
            for (int i = _goals.childCount - 1; i >= goals.Count; i--) _goals.RemoveAt(i);

            for (int i = 0; i < goals.Count; i++) Fill(_goals[i], goals[i]);

            var next = After(runtime.Content, act);
            Bits.Only(_after, next != null);
            if (next != null) Bits.Say(_after, Lang.T("board.after", next.Display));
        }

        static ActDef After(ContentDatabase content, ActDef act)
        {
            bool found = false;
            foreach (var other in content.Acts)
            {
                if (found) return other;
                if (other == act) found = true;
            }

            return null;
        }

        static VisualElement Goal()
        {
            var row = Bits.Row("line");

            var mark = new VisualElement();
            mark.style.width = 10f;
            mark.style.height = 10f;
            mark.style.marginRight = 16f;
            mark.style.borderLeftWidth = 1f;
            mark.style.borderRightWidth = 1f;
            mark.style.borderTopWidth = 1f;
            mark.style.borderBottomWidth = 1f;
            row.Add(mark);

            var text = Bits.Text();
            text.style.flexGrow = 1f;
            row.Add(text);

            row.Add(Bits.Text("", "t--right"));
            return row;
        }

        static void Fill(VisualElement row, GoalState goal)
        {
            var mark = row[0];
            var text = (Label)row[1];
            var count = (Label)row[2];

            var accent = new Color(0.86f, 0.52f, 0.14f);
            var faint = new Color(1f, 1f, 1f, 0.3f);
            mark.style.backgroundColor = goal.Done ? accent : Color.clear;
            mark.style.borderLeftColor = goal.Done ? accent : faint;
            mark.style.borderRightColor = goal.Done ? accent : faint;
            mark.style.borderTopColor = goal.Done ? accent : faint;
            mark.style.borderBottomColor = goal.Done ? accent : faint;

            Bits.Say(text, goal.Def.Display);
            text.EnableInClassList("t--dim", goal.Done);

            Bits.Say(count, goal.Need > 1 ? goal.Have + " / " + goal.Need : "");
            row.EnableInClassList("line--lit", !goal.Done);
        }

        /// <summary>
        /// Everything there is to reach, in the order it is reached in. Built once per opening,
        /// because what is on it only changes when something was bought.
        /// </summary>
        void Ladder()
        {
            _ladder.Clear();

            var runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Company == null) return;

            var content = runtime.Content;
            var company = runtime.Company;

            Group(Lang.T("board.rooms"));
            foreach (var pair in content.Upgrades)
                if (pair.Value.Effect == "room") Rung(Upgrade(company, pair.Value));

            Group(Lang.T("board.machines"));
            foreach (var pair in content.Machines)
            {
                var def = pair.Value;
                if (def.PriceCents <= 0) continue;

                int standing = 0;
                foreach (var machine in company.Factory.All)
                    if (machine.KindId == def.Id) standing++;

                Rung(new Rang
                {
                    Name = def.Display,
                    Note = def.Says,
                    Price = new Money(def.PriceCents).ToString(),
                    State = standing > 0
                        ? (standing == 1 ? Lang.T("shop.standing.one") : Lang.T("shop.standing.many", standing))
                        : null,
                    Had = standing > 0
                });
            }

            Group(Lang.T("board.transport"));
            foreach (var pair in content.Belts)
            {
                var def = pair.Value;
                if (def.PriceCents <= 0) continue;

                int lying = 0;
                foreach (var belt in company.Conveyors.All)
                    if (belt.KindId == def.Id) lying++;

                Rung(new Rang
                {
                    Name = def.Display,
                    Note = def.Says,
                    Price = new Money(def.PriceCents).ToString(),
                    State = lying > 0
                        ? (lying == 1 ? Lang.T("shop.lying.one") : Lang.T("shop.lying.many", lying))
                        : null,
                    Had = lying > 0
                });
            }

            Group(Lang.T("board.tools"));
            foreach (var pair in content.Upgrades)
                if (pair.Value.Effect != "room" && !pair.Value.IsCrew && !pair.Value.IsPerk)
                    Rung(Upgrade(company, pair.Value));

            Group(Lang.T("board.crew"));
            foreach (var pair in content.Upgrades)
                if (pair.Value.IsCrew) Rung(Upgrade(company, pair.Value));

            Group(Lang.T("board.perks"));
            foreach (var pair in content.Upgrades)
                if (pair.Value.IsPerk) Rung(Upgrade(company, pair.Value));
        }

        /// <summary>One rung of the ladder, told in words rather than in fields.</summary>
        struct Rang
        {
            public string Name;
            public string Note;
            public string Price;
            public string State;
            public bool Had;
            public bool Shut;
        }

        static Rang Upgrade(CompanyState company, UpgradeDef def)
        {
            bool had = def.IsItem ? company.Owns(def.Item) : company.IsUnlocked(def.Id);
            string state = null;
            bool shut = false;

            if (had)
            {
                state = Lang.T("board.bought");
            }
            else if (def.MinReputation > company.Reputation)
            {
                state = Lang.T("shop.needs.name", def.MinReputation);
                shut = true;
            }
            else
            {
                foreach (var need in def.Requires)
                {
                    if (company.IsUnlocked(need)) continue;

                    var other = company.Content.Upgrade(need);
                    state = Lang.T("shop.needs", other != null ? other.Display : need);
                    shut = true;
                    break;
                }
            }

            return new Rang
            {
                Name = def.Display,
                Note = def.Says,
                Price = new Money(def.PriceCents).ToString(),
                State = state,
                Had = had,
                Shut = shut
            };
        }

        void Group(string title)
        {
            var group = Bits.Row("group");
            group.Add(Bits.Head(title));
            _ladder.Add(group);
        }

        void Rung(Rang rang)
        {
            var row = Bits.Row("line");
            if (rang.Shut) row.AddToClassList("line--off");

            var words = Bits.Box();
            words.style.flexGrow = 1f;
            words.Add(Bits.Text(rang.Name));
            if (!string.IsNullOrEmpty(rang.Note)) words.Add(Bits.Dim(rang.Note));
            row.Add(words);

            if (!string.IsNullOrEmpty(rang.State))
            {
                var state = Bits.Text(rang.State, rang.Had ? "t--good" : "t--dim");
                state.style.marginRight = 16f;
                row.Add(state);
            }

            var price = Bits.Text(rang.Price, "t--right");
            price.style.width = 120f;
            row.Add(price);

            _ladder.Add(row);
        }
    }
}
