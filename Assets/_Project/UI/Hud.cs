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

            if (Lathe.Active == null && Shop.Open == null && Crate.Open == null)
            {
                Prompt(w, h);
                ChopRhythm(w, h);
                HoldBar(w, h);
            }

            Verdict(w, h);

            var carry = Bootstrap.Player != null ? Bootstrap.Player.Carry : null;
            if (carry != null && carry.IsCarrying)
                Draw.Shadowed(new Rect(16f, h - 54f, 500f, 24f),
                    "Trägt: " + carry.Held.DisplayName + "   [G] ablegen", _line);

            Draw.Shadowed(new Rect(16f, h - 30f, 620f, 24f),
                "[E] benutzen   [Shift] rennen   [F3] Konsole", _line);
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
        /// The marker that runs back and forth while a tree is in view. A swing in the middle
        /// bites twice as deep.
        /// </summary>
        void ChopRhythm(float w, float h)
        {
            var tree = Interactor.Target as FellableTree;
            if (tree == null) return;

            var bar = new Rect(w / 2f - 160f, h / 2f + 78f, 320f, 16f);
            Draw.Fill(bar, new Color(0f, 0f, 0f, 0.5f));

            var sweet = new Rect(bar.x + bar.width * (FellableTree.SweetCentre - FellableTree.SweetHalf), bar.y,
                                 bar.width * FellableTree.SweetHalf * 2f, bar.height);
            Draw.Fill(sweet, new Color(0.35f, 0.75f, 0.35f, 0.8f));

            var marker = new Rect(bar.x + bar.width * FellableTree.SweetPhase - 2f, bar.y - 3f, 4f, bar.height + 6f);
            Draw.Fill(marker, Color.white);
            Draw.Frame(bar, new Color(1f, 1f, 1f, 0.35f));

            var health = new Rect(bar.x, bar.y + 22f, bar.width, 8f);
            Draw.Bar(health, tree.Remaining, new Color(0.8f, 0.55f, 0.3f));

            if (Time.time - FellableTree.LastHitTime < 0.25f && FellableTree.LastHitWasSweet)
                Draw.Shadowed(new Rect(w / 2f - 100f, bar.y - 30f, 200f, 24f), "Voll getroffen", _center);
        }

        void HoldBar(float w, float h)
        {
            if (Interactor.HoldProgress <= 0f) return;
            Draw.Bar(new Rect(w / 2f - 110f, h / 2f + 76f, 220f, 12f),
                     Interactor.HoldProgress, new Color(0.85f, 0.7f, 0.35f));
        }

        void Verdict(float w, float h)
        {
            if (Lathe.Verdict == null || Time.time - Lathe.VerdictTime > 3f) return;
            Draw.Shadowed(new Rect(w / 2f - 300f, h * 0.62f, 600f, 26f), Lathe.Verdict, _center);
        }
    }
}
