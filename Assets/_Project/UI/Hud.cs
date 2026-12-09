using UnityEngine;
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
            go.AddComponent<CratePanel>();
            go.AddComponent<StandPanel>();
            go.AddComponent<Hotbar>();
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
                Draw.Shadowed(new Rect(16f, 12f, 420f, 24f), runtime.Company.Wallet.Balance.ToString(), _line);
                Draw.Shadowed(new Rect(16f, 34f, 420f, 24f),
                    "Lager: " + GameText.Pieces(runtime.Company.Store.TotalItems), _line);
            }

            if (Lathe.Active == null && Shop.Open == null && Crate.Open == null && SalesStand.Open == null)
            {
                Prompt(w, h);
                ChopRhythm(w, h);
                StationRhythm(w, h);
                HoldBar(w, h);
            }

            Verdict(w, h);

            Draw.Shadowed(new Rect(16f, h - 30f, 760f, 24f),
                "[E] benutzen   [Maus] im Takt arbeiten   [1-9] Fach wählen   [G] ablegen   [F3] Konsole",
                _line);
        }

        void Prompt(float w, float h)
        {
            string prompt = Interactor.Prompt;
            if (string.IsNullOrEmpty(prompt)) return;

            GUI.color = Interactor.Ready ? Color.white : new Color(0.75f, 0.75f, 0.75f);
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
            if (tree == null) return;

            var bar = new Rect(w / 2f - 160f, h / 2f + 78f, 320f, 16f);
            Rhythm(bar, tree.Bar, tree.Stuck);

            var health = new Rect(bar.x, bar.y + 22f, bar.width, 8f);
            Draw.Bar(health, tree.Remaining, new Color(0.8f, 0.55f, 0.3f));

            if (Time.time - FellableTree.LastHitTime < 0.3f)
                Draw.Shadowed(new Rect(w / 2f - 150f, bar.y - 30f, 300f, 24f),
                              FellableTree.LastHitWasSweet ? "Voll getroffen" : "Daneben, Axt klemmt",
                              _center);
        }

        /// <summary>The same bar at the bench and the sawhorse, one click per stroke.</summary>
        void StationRhythm(float w, float h)
        {
            var station = Interactor.Target as HandStation;
            if (station == null || !station.Working) return;

            Rhythm(new Rect(w / 2f - 160f, h / 2f + 78f, 320f, 16f), station.Bar, station.Stuck);
        }

        void Rhythm(Rect bar, Core.Minigames.RhythmBar rhythm, bool stuck)
        {
            Draw.Fill(bar, new Color(0f, 0f, 0f, 0.5f));

            var sweet = new Rect(bar.x + bar.width * (0.5f - rhythm.Half), bar.y,
                                 bar.width * rhythm.Half * 2f, bar.height);
            Draw.Fill(sweet, stuck
                ? new Color(0.8f, 0.4f, 0.25f, 0.8f)
                : new Color(0.35f, 0.75f, 0.35f, 0.8f));

            var marker = new Rect(bar.x + bar.width * rhythm.Phase - 2f, bar.y - 3f, 4f, bar.height + 6f);
            Draw.Fill(marker, Color.white);
            Draw.Frame(bar, new Color(1f, 1f, 1f, 0.35f));

            if (rhythm.Level > 0)
                Draw.Shadowed(new Rect(bar.xMax + 10f, bar.y - 3f, 120f, 22f),
                              "Takt " + rhythm.Level, _line);
        }

        void HoldBar(float w, float h)
        {
            if (Interactor.HoldProgress <= 0f) return;
            Draw.Bar(new Rect(w / 2f - 110f, h / 2f + 104f, 220f, 12f),
                     Interactor.HoldProgress, new Color(0.85f, 0.7f, 0.35f));
        }

        void Verdict(float w, float h)
        {
            if (Lathe.Verdict == null || Time.time - Lathe.VerdictTime > 3f) return;
            Draw.Shadowed(new Rect(w / 2f - 300f, h * 0.62f, 600f, 26f), Lathe.Verdict, _center);
        }
    }
}
