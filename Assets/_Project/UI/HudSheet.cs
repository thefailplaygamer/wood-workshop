using UnityEngine;
using UnityEngine.UIElements;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// What stands in the picture all the time: money, what the workshop finishes in an hour,
    /// how much of that runs without you, and the goal of the act. Everything else only shows
    /// up while it is being worked on.
    /// </summary>
    public sealed class HudSheet : Sheet
    {
        public override bool Quietly => true;

        protected override bool Wanted => !MenuSheet.Blocking;

        VisualElement _dot;
        Label _blunt;
        Label _money, _rate, _alone, _act, _goal, _keys, _prompt, _verdict;
        Meter _actBar;

        /// <summary>Up to ten play together, so ten names fit.</summary>
        const int Seats = 10;

        VisualElement _crew;
        Label _crewHead;
        readonly Label[] _crewNames = new Label[Seats];

        VisualElement _guide;
        Label _guideLine;
        readonly VisualElement[] _guideDots = new VisualElement[FirstDay.Steps];

        Track _rhythm;
        Saw _saw;
        Meter _health, _hold;
        Label _axe;

        /// <summary>How often the act and its goals are looked up, in seconds.</summary>
        const float Slowly = 0.25f;
        float _looked;
        ActDef _now;

        protected override VisualElement Raise()
        {
            var sheet = Bits.Box("sheet--quiet");

            _dot = new VisualElement();
            _dot.style.position = Position.Absolute;
            _dot.style.left = Length.Percent(50f);
            _dot.style.top = Length.Percent(50f);
            _dot.style.marginLeft = -2f;
            _dot.style.marginTop = -2f;
            _dot.style.width = 4f;
            _dot.style.height = 4f;
            _dot.style.backgroundColor = new Color(1f, 1f, 1f, 0.75f);
            sheet.Add(_dot);

            var left = Bits.Box("hud-left");
            left.Add(Dash());
            left.Add(Guide());
            left.Add(Won());
            sheet.Add(left);
            sheet.Add(Crewed());
            sheet.Add(Middle());

            _verdict = Bits.Shout();
            _verdict.style.position = Position.Absolute;
            _verdict.style.left = 0f;
            _verdict.style.right = 0f;
            _verdict.style.top = Length.Percent(62f);
            sheet.Add(_verdict);

            _keys = Bits.Dim(Lang.T("hud.keys"));
            _keys.AddToClassList("shadow");
            _keys.style.position = Position.Absolute;
            _keys.style.left = 16f;
            _keys.style.bottom = 12f;
            sheet.Add(_keys);

            _blunt = Bits.Text("", "t--accent");
            _blunt.AddToClassList("shadow");
            _blunt.style.position = Position.Absolute;
            _blunt.style.left = 16f;
            _blunt.style.bottom = 40f;
            sheet.Add(_blunt);

            return sheet;
        }

        /// <summary>The plate top left. Four lines, and the fourth one says what for.</summary>
        VisualElement Dash()
        {
            var dash = Bits.Box("dash");

            _money = Bits.Number();
            dash.Add(Pair(_money, Lang.T("hud.till")));

            _rate = Bits.Number();
            dash.Add(Pair(_rate, Lang.T("hud.rate.unit")));

            _alone = Bits.Number();
            dash.Add(Pair(_alone, Lang.T("hud.alone.unit")));

            _act = Bits.Text("", "t--accent");
            _act.style.marginTop = 8f;
            dash.Add(_act);

            _actBar = new Meter("bar--thin");
            _actBar.Root.style.width = 220f;
            _actBar.Root.style.marginTop = 4f;
            dash.Add(_actBar.Root);

            _goal = Bits.Dim();
            _goal.style.marginTop = 4f;
            _goal.style.maxWidth = 260f;
            dash.Add(_goal);

            return dash;
        }

        static VisualElement Pair(Label number, string unit)
        {
            var row = Bits.Box("dash__pair");
            row.Add(number);

            var tail = Bits.Text(unit);
            tail.AddToClassList("dash__unit");
            row.Add(tail);

            return row;
        }

        VisualElement _award;
        Label _awardName, _awardNote;
        string _awardShown;
        float _awardAt;

        /// <summary>How long one award stands in the picture, in seconds.</summary>
        const float AwardHolds = 5f;

        /// <summary>
        /// What the workshop just managed. One at a time and only for a moment: an award is
        /// news and not a thing to read later, the book has them all.
        /// </summary>
        VisualElement Won()
        {
            _award = Bits.Box("dash");
            _award.Add(Bits.Dim(Lang.T("hud.award")));

            _awardName = Bits.Text("", "t--accent");
            _awardName.style.maxWidth = 300f;
            _award.Add(_awardName);

            _awardNote = Bits.Dim();
            _awardNote.style.maxWidth = 300f;
            _award.Add(_awardNote);

            return _award;
        }

        void Winning(CompanyState company)
        {
            var runtime = GameRuntime.Instance;
            bool over = _awardShown == null || Time.time - _awardAt >= AwardHolds;

            if (company != null && over)
            {
                string next = company.Awards.Take();
                var def = next != null && runtime != null && runtime.Content != null
                          ? runtime.Content.Award(next) : null;

                if (def != null)
                {
                    _awardShown = def.Id;
                    _awardAt = Time.time;

                    Bits.Say(_awardName, def.Display);
                    Bits.Say(_awardNote, def.Says);

                    var ear = Bootstrap.Player;
                    Sounds.Play(Sounds.Tap, ear != null ? ear.transform.position : Vector3.zero,
                                0.7f, 1.4f);
                }
            }

            Bits.Only(_award, _awardShown != null && Time.time - _awardAt < AwardHolds);
        }

        /// <summary>The first day, one line at a time, with a dot per step.</summary>
        VisualElement Guide()
        {
            _guide = Bits.Box("dash");

            // Nothing to click on it: the mouse is busy looking around. The switch that puts it
            // away stands in the settings.
            _guideLine = Bits.Text("", "t--accent");
            _guideLine.style.maxWidth = 300f;
            _guide.Add(_guideLine);

            var dots = Bits.Row();
            dots.style.marginTop = 8f;
            for (int i = 0; i < _guideDots.Length; i++)
            {
                var dot = new VisualElement();
                dot.style.width = 7f;
                dot.style.height = 7f;
                dot.style.marginRight = 5f;
                dot.style.backgroundColor = new Color(1f, 1f, 1f, 0.22f);
                _guideDots[i] = dot;
                dots.Add(dot);
            }
            _guide.Add(dots);

            return _guide;
        }

        /// <summary>Who else is in the workshop. Nothing at all when playing alone.</summary>
        VisualElement Crewed()
        {
            _crew = Bits.Box();
            _crew.style.position = Position.Absolute;
            _crew.style.right = 16f;
            _crew.style.top = 12f;
            _crew.style.alignItems = Align.FlexEnd;

            _crewHead = Bits.Text("", "t--right");
            _crewHead.AddToClassList("shadow");
            _crew.Add(_crewHead);

            for (int i = 0; i < _crewNames.Length; i++)
            {
                _crewNames[i] = Bits.Dim();
                _crewNames[i].AddToClassList("t--right");
                _crewNames[i].AddToClassList("shadow");
                _crew.Add(_crewNames[i]);
            }

            return _crew;
        }

        /// <summary>Everything that belongs to the work in front of you, under the crosshair.</summary>
        VisualElement Middle()
        {
            var middle = Bits.Box();
            middle.style.position = Position.Absolute;
            middle.style.left = 0f;
            middle.style.right = 0f;
            middle.style.top = Length.Percent(50f);
            middle.style.alignItems = Align.Center;

            _prompt = Bits.Shout();
            _prompt.style.marginTop = 40f;
            middle.Add(_prompt);

            _axe = Bits.Shout();
            _axe.style.marginTop = 8f;
            middle.Add(_axe);

            _rhythm = new Track();
            _rhythm.Root.style.marginTop = 8f;
            middle.Add(_rhythm.Root);

            _health = new Meter("bar--thin");
            _health.Root.style.width = 320f;
            _health.Root.style.marginTop = 6f;
            middle.Add(_health.Root);

            _saw = new Saw();
            _saw.Root.style.marginTop = 8f;
            middle.Add(_saw.Root);

            _hold = new Meter();
            _hold.Root.style.width = 220f;
            _hold.Root.style.marginTop = 16f;
            middle.Add(_hold.Root);

            return middle;
        }

        protected override void Paint()
        {
            var runtime = GameRuntime.Instance;
            var company = runtime != null ? runtime.Company : null;

            Bits.Only(_dot, Lathe.Active == null);

            Bits.Say(_keys, Lang.T("hud.keys"));

            Numbers(runtime, company);
            Blunt(runtime, company);
            Crewed(company);
            Guided(company);
            Winning(company);

            bool free = Lathe.Active == null && Shop.Open == null && Crate.Open == null
                        && SalesStand.Open == null;

            Prompt(free);
            Rhythm(free);
            Hold(free);
            Verdict();
        }

        void Numbers(GameRuntime runtime, CompanyState company)
        {
            if (company == null)
            {
                Bits.Only(_money.parent, false);
                return;
            }

            Bits.Only(_money.parent, true);
            Bits.Say(_money, company.Wallet.Balance.ToString());

            double seconds = company.Clock.Seconds;
            Bits.Say(_rate, Mathf.RoundToInt(company.Output.PerHour(seconds)).ToString());
            Bits.Say(_alone, company.Output.Any(seconds)
                ? Mathf.RoundToInt(company.Output.Alone(seconds) * 100f) + " %"
                : "-");

            if (Time.unscaledTime - _looked > Slowly || _now == null)
            {
                _looked = Time.unscaledTime;
                _now = Acts.Current(runtime.Content, company);
            }

            if (_now == null)
            {
                Bits.Only(_act, false);
                Bits.Only(_actBar.Root, false);
                Bits.Only(_goal, false);
                return;
            }

            Bits.Only(_act, true);
            Bits.Only(_actBar.Root, true);
            Bits.Only(_goal, true);

            var goals = Acts.Of(_now, runtime.Content, company);
            int done = 0;
            string next = null;

            for (int i = 0; i < goals.Count; i++)
            {
                if (goals[i].Done) { done++; continue; }
                if (next == null) next = Line(goals[i]);
            }

            Bits.Say(_act, Lang.T("hud.act", _now.Display, done, goals.Count));
            _actBar.Set(Acts.Part(_now, runtime.Content, company));
            Bits.Say(_goal, next ?? Lang.T("hud.act.done"));
        }

        /// <summary>
        /// The tool in your hand, once it is worn enough to be felt. Said in time, because a
        /// blunt axe only looks like a hard tree.
        /// </summary>
        void Blunt(GameRuntime runtime, CompanyState company)
        {
            var key = company != null && company.Pack != null ? company.Pack.SelectedKey : ItemKey.None;
            var def = !key.IsEmpty ? runtime.Content.Item(key.ItemId) : null;
            float edge = def != null && def.ToolValue > 1f ? company.Edge(def.Id) : 1f;

            bool shown = edge < 0.35f;
            Bits.Only(_blunt, shown);
            if (shown) Bits.Say(_blunt, Lang.T("hud.blunt", def.Display, Mathf.RoundToInt(edge * 100f)));
        }

        /// <summary>One goal as a line: what it is, and how far along if counting helps.</summary>
        static string Line(GoalState goal)
        {
            if (goal.Need <= 1) return goal.Def.Display;
            return Lang.T("hud.goal", goal.Def.Display, goal.Have, goal.Need);
        }

        void Crewed(CompanyState company)
        {
            if (company == null || !NetGame.Online)
            {
                Bits.Only(_crew, false);
                return;
            }

            Bits.Only(_crew, true);

            var crew = company.Crew;
            string head = NetGame.IsHost ? Lang.T("hud.host") : Lang.T("hud.guest");
            Bits.Say(_crewHead, Lang.T("hud.crew", head, crew.Online));

            var members = crew.Members;
            int at = 0;

            for (int i = 0; i < members.Count && at < _crewNames.Length; i++)
            {
                if (!members[i].Here) continue;

                var label = _crewNames[at++];
                Bits.Only(label, true);
                Bits.Say(label, members[i].Name);
                label.EnableInClassList("t--accent", ReferenceEquals(members[i], crew.Me));
            }

            for (; at < _crewNames.Length; at++) Bits.Only(_crewNames[at], false);
        }

        void Guided(CompanyState company)
        {
            if (company == null)
            {
                Bits.Only(_guide, false);
                return;
            }

            var guide = company.Guide;
            string key = guide.Line;

            bool shown = key != null && Shop.Open == null && Crate.Open == null
                         && SalesStand.Open == null && Lathe.Active == null;

            Bits.Only(_guide, shown);
            if (!shown) return;

            Bits.Say(_guideLine, Lang.T(key));

            for (int i = 0; i < _guideDots.Length; i++)
                _guideDots[i].style.backgroundColor = i < guide.Reached
                    ? new Color(0.86f, 0.52f, 0.14f)
                    : new Color(1f, 1f, 1f, 0.22f);
        }

        void Prompt(bool free)
        {
            string said = Remark.Saying;

            string text = free
                ? said
                  ?? (BeltRun.Busy ? BeltRun.Hint
                  : Machines.Hauling ? Machines.Hint
                  : Belts.Hauling ? Belts.Hint
                  : Belts.Saying ?? Interactor.Prompt)
                : null;

            bool shown = !string.IsNullOrEmpty(text);
            Bits.Only(_prompt, shown);
            if (!shown) return;

            Bits.Say(_prompt, text);

            _prompt.EnableInClassList("t--accent", said != null);
            _prompt.EnableInClassList("t--dim", said == null && !Machines.Hauling
                                                && !Belts.Hauling && !Interactor.Ready);
        }

        /// <summary>Whatever the thing in front of you asks for: a beat, two saw ends, nothing.</summary>
        void Rhythm(bool free)
        {
            var tree = free ? Interactor.Target as FellableTree : null;
            var station = free ? Interactor.Target as HandStation : null;

            if (tree != null && tree.Started)
            {
                Bits.Only(_rhythm.Root, true);
                Bits.Only(_health.Root, true);
                Bits.Only(_saw.Root, false);

                _rhythm.Set(tree.Bar, tree.Stuck);
                _health.Set(tree.Remaining);

                bool fresh = Time.time - FellableTree.LastHitTime < 0.3f;
                Bits.Only(_axe, fresh);
                if (fresh)
                    Bits.Say(_axe, FellableTree.LastHitWasSweet
                        ? Lang.T("hud.axe.sweet")
                        : Lang.T("hud.axe.miss"));

                return;
            }

            Bits.Only(_axe, false);
            Bits.Only(_health.Root, false);

            if (station == null || !station.Working)
            {
                Bits.Only(_rhythm.Root, false);
                Bits.Only(_saw.Root, false);
                return;
            }

            if (station.Move == HandStation.Motion.Beat)
            {
                Bits.Only(_rhythm.Root, true);
                Bits.Only(_saw.Root, false);
                _rhythm.Set(station.Bar, station.Stuck);
                return;
            }

            Bits.Only(_rhythm.Root, false);
            Bits.Only(_saw.Root, true);
            _saw.Set(station);
        }

        void Hold(bool free)
        {
            bool shown = free && Interactor.HoldProgress > 0f;
            Bits.Only(_hold.Root, shown);
            if (shown) _hold.Set(Interactor.HoldProgress);
        }

        void Verdict()
        {
            bool shown = Lathe.Verdict != null && Time.time - Lathe.VerdictTime <= 3f;
            Bits.Only(_verdict, shown);
            if (shown) Bits.Say(_verdict, Lathe.Verdict);
        }
    }
}
