using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// Placeholder heads up display. Drawn with IMGUI because that needs no asset and gets out of
    /// the way again. The real interface arrives with the machines in M3.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var go = new GameObject("HUD");
            go.AddComponent<Hud>();
            go.AddComponent<LathePanel>();
            go.AddComponent<ShopPanel>();
            go.AddComponent<BuildPanel>();
            go.AddComponent<CratePanel>();
            go.AddComponent<MachinePanel>();
            go.AddComponent<StandPanel>();
            go.AddComponent<OrderPanel>();
            go.AddComponent<RampPanel>();
            go.AddComponent<Hotbar>();
            go.AddComponent<MainMenu>();
            Object.DontDestroyOnLoad(go);
        }

        GUIStyle _line;
        GUIStyle _center;

        void Styles()
        {
            if (_line != null) return;

            _line = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                normal = { textColor = Color.white }
            };
            _center = new GUIStyle(_line) { alignment = TextAnchor.MiddleCenter, fontSize = 18 };
        }

        void OnGUI()
        {
            // Nothing of the game behind the title screen.
            if (MainMenu.AtTitle) return;

            Styles();

            var runtime = GameRuntime.Instance;
            float w = Screen.width;
            float h = Screen.height;

            if (Lathe.Active == null)
            {
                var dot = new Rect(w / 2f - 2f, h / 2f - 2f, 4f, 4f);
                Draw.Fill(dot, new Color(1f, 1f, 1f, 0.75f));
            }

            if (runtime != null && runtime.Company != null)
            {
                // One purse for the whole workshop, and the line says so, because in a crew of
                // ten the first question is whose money that is.
                Draw.Shadowed(new Rect(16f, 12f, 420f, 24f),
                    Lang.T("hud.money", runtime.Company.Wallet.Balance), _line);
                Draw.Shadowed(new Rect(16f, 34f, 420f, 24f),
                    Lang.T("hud.store", GameText.Pieces(runtime.Company.Store.TotalItems)), _line);
                Lobby(runtime, w);
            }

            if (Lathe.Active == null && Shop.Open == null && Crate.Open == null && SalesStand.Open == null)
            {
                Prompt(w, h);
                ChopRhythm(w, h);
                StationRhythm(w, h);
                HoldBar(w, h);
            }

            Verdict(w, h);
            Guide(runtime, w, h);

            Draw.Shadowed(new Rect(16f, h - 30f, 760f, 24f),
                Lang.T("hud.keys"),
                _line);
        }

        /// <summary>
        /// Who else is in the workshop, top right. Nothing at all when playing alone, because
        /// an empty crew list is noise.
        /// </summary>
        void Lobby(GameRuntime runtime, float w)
        {
            if (!NetGame.Online) return;

            var crew = runtime.Company.Crew;
            string head = NetGame.IsHost ? Lang.T("hud.host") : Lang.T("hud.guest");
            Draw.Shadowed(new Rect(w - 316f, 12f, 300f, 22f),
                          Lang.T("hud.crew", head, crew.Online), _line);

            float y = 34f;
            var members = crew.Members;
            for (int i = 0; i < members.Count; i++)
            {
                if (!members[i].Here) continue;

                bool me = ReferenceEquals(members[i], crew.Me);
                GUI.color = me ? new Color(1f, 0.92f, 0.6f) : new Color(0.85f, 0.85f, 0.85f);
                Draw.Shadowed(new Rect(w - 316f, y, 300f, 20f), members[i].Name, _line);
                GUI.color = Color.white;
                y += 19f;
            }
        }

        /// <summary>
        /// What there is to do next, top left under the money, with a row of dots for how far
        /// along it is. One line, no window, and a way out that stays out.
        /// </summary>
        void Guide(GameRuntime runtime, float w, float h)
        {
            if (runtime == null || runtime.Company == null) return;

            var guide = runtime.Company.Guide;
            string key = guide.Line;
            if (key == null) return;

            // Out of the way of anything that has the mouse: a hint is not worth covering a
            // panel for.
            if (Shop.Open != null || Crate.Open != null || SalesStand.Open != null) return;

            var box = new Rect(16f, 72f, 430f, 58f);
            Draw.Fill(box, new Color(0.08f, 0.07f, 0.05f, 0.76f));
            Draw.Fill(new Rect(box.x, box.y, 3f, box.height), new Color(0.85f, 0.62f, 0.25f));

            GUI.color = new Color(1f, 0.93f, 0.74f);
            Draw.Shadowed(new Rect(box.x + 12f, box.y + 6f, box.width - 70f, 22f), Lang.T(key), _line);
            GUI.color = Color.white;

            // The dots, one per step, filled up to where we are.
            for (int i = 0; i < Core.FirstDay.Steps; i++)
            {
                var dot = new Rect(box.x + 12f + i * 12f, box.y + 36f, 7f, 7f);
                Draw.Fill(dot, i < guide.Reached ? new Color(0.85f, 0.62f, 0.25f)
                                                 : new Color(1f, 1f, 1f, 0.22f));
            }

            var away = new Rect(box.x + box.width - 54f, box.y + 8f, 44f, 22f);
            if (GUI.Button(away, Lang.T("first.off"), _line)) guide.Skip();
        }

        void Prompt(float w, float h)
        {
            // A refusal goes over everything else. It is the answer to something the player
            // just tried, and it is gone again in two seconds.
            string said = Remark.Saying;

            string prompt = said
                            ?? (BeltRun.Busy ? BeltRun.Hint
                            : Machines.Hauling ? Machines.Hint
                            : Belts.Hauling ? Belts.Hint
                            : Belts.Saying ?? Interactor.Prompt);
            if (string.IsNullOrEmpty(prompt)) return;

            GUI.color = said != null ? new Color(0.95f, 0.72f, 0.38f)
                        : Machines.Hauling || Belts.Hauling || Interactor.Ready
                        ? Color.white : new Color(0.75f, 0.75f, 0.75f);
            Draw.Shadowed(new Rect(w / 2f - 300f, h / 2f + 40f, 600f, 26f), prompt, _center);
            GUI.color = Color.white;
        }

        /// <summary>
        /// The marker that runs back and forth while a tree is in view. A swing in the green
        /// bites twice as deep and narrows the green, a swing beside it leaves the axe stuck.
        /// </summary>
        void ChopRhythm(float w, float h)
        {
            var tree = Interactor.Target as FellableTree;
            if (tree == null || !tree.Started) return;

            var bar = new Rect(w / 2f - 160f, h / 2f + 78f, 320f, 16f);
            Rhythm(bar, tree.Bar, tree.Stuck);

            var health = new Rect(bar.x, bar.y + 22f, bar.width, 8f);
            Draw.Bar(health, tree.Remaining, new Color(0.8f, 0.55f, 0.3f));

            if (Time.time - FellableTree.LastHitTime < 0.3f)
                Draw.Shadowed(new Rect(w / 2f - 150f, bar.y - 30f, 300f, 24f),
                              FellableTree.LastHitWasSweet ? Lang.T("hud.axe.sweet") : Lang.T("hud.axe.miss"),
                              _center);
        }

        /// <summary>Every station asks for something else, so every station shows something else.</summary>
        void StationRhythm(float w, float h)
        {
            var station = Interactor.Target as HandStation;
            if (station == null || !station.Working) return;

            var bar = new Rect(w / 2f - 160f, h / 2f + 78f, 320f, 16f);

            if (station.Move == HandStation.Motion.Beat)
            {
                Rhythm(bar, station.Bar, station.Stuck);
                return;
            }

            Saw(bar, station);
        }

        /// <summary>
        /// The two handed saw. Which side comes next, and how well the last stroke sat, which
        /// is all the player can act on.
        /// </summary>
        void Saw(Rect bar, HandStation station)
        {
            bool pull = station.NextSide < 0;
            Draw.Fill(bar, new Color(0f, 0f, 0f, 0.5f));

            var half = new Rect(bar.x, bar.y, bar.width / 2f, bar.height);
            var other = new Rect(bar.center.x, bar.y, bar.width / 2f, bar.height);
            Draw.Fill(pull ? half : other, station.Stuck
                ? new Color(0.8f, 0.4f, 0.25f, 0.85f)
                : new Color(0.35f, 0.75f, 0.35f, 0.85f));
            Draw.Frame(bar, new Color(1f, 1f, 1f, 0.35f));

            Draw.Shadowed(new Rect(bar.x, bar.y - 2f, bar.width / 2f, 20f), Lang.T("hud.saw.pull"), _line);
            Draw.Shadowed(new Rect(bar.center.x, bar.y - 2f, bar.width / 2f, 20f), Lang.T("hud.saw.push"), _line);
            Draw.Shadowed(new Rect(bar.x, bar.yMax + 4f, bar.width, 22f),
                          station.Stuck ? Lang.T("hud.saw.stuck") : (pull
                              ? Lang.T("hud.mouse.left")
                              : Lang.T("hud.mouse.right")), _center);

            Draw.Bar(new Rect(bar.x, bar.yMax + 28f, bar.width, 6f), station.LastStroke,
                     new Color(0.8f, 0.7f, 0.35f));
        }

        void Rhythm(Rect bar, Core.Minigames.RhythmBar rhythm, bool stuck)
        {
            Draw.Fill(bar, new Color(0f, 0f, 0f, 0.5f));

            var sweet = new Rect(bar.x + bar.width * (rhythm.Centre - rhythm.Half), bar.y,
                                 bar.width * rhythm.Half * 2f, bar.height);
            Draw.Fill(sweet, stuck
                ? new Color(0.8f, 0.4f, 0.25f, 0.8f)
                : new Color(0.35f, 0.75f, 0.35f, 0.8f));

            var marker = new Rect(bar.x + bar.width * rhythm.Phase - 2f, bar.y - 3f, 4f, bar.height + 6f);
            Draw.Fill(marker, Color.white);
            Draw.Frame(bar, new Color(1f, 1f, 1f, 0.35f));

            if (rhythm.Level > 0)
                Draw.Shadowed(new Rect(bar.xMax + 10f, bar.y - 3f, 120f, 22f),
                              Lang.T("hud.rhythm", rhythm.Level), _line);
        }

        /// <summary>
        /// Below everything a station draws, because this bar sat on top of the line that says
        /// which mouse button comes next.
        /// </summary>
        void HoldBar(float w, float h)
        {
            if (Interactor.HoldProgress <= 0f) return;
            Draw.Bar(new Rect(w / 2f - 110f, h / 2f + 144f, 220f, 12f),
                     Interactor.HoldProgress, new Color(0.85f, 0.7f, 0.35f));
        }

        void Verdict(float w, float h)
        {
            if (Lathe.Verdict == null || Time.time - Lathe.VerdictTime > 3f) return;
            Draw.Shadowed(new Rect(w / 2f - 300f, h * 0.62f, 600f, 26f), Lathe.Verdict, _center);
        }
    }
}
