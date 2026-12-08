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

            // Crosshair
            var dot = new Rect(w / 2f - 2f, h / 2f - 2f, 4f, 4f);
            GUI.color = new Color(1f, 1f, 1f, 0.75f);
            GUI.DrawTexture(dot, Texture2D.whiteTexture);
            GUI.color = Color.white;

            if (runtime != null && runtime.Company != null)
            {
                Shadowed(new Rect(16f, 12f, 420f, 24f), runtime.Company.Wallet.Balance.ToString(), _line);
                Shadowed(new Rect(16f, 34f, 420f, 24f), "Lager: " + GameText.Pieces(runtime.Company.Store.TotalItems), _line);
            }

            string prompt = Interactor.Prompt;
            if (!string.IsNullOrEmpty(prompt))
            {
                GUI.color = Interactor.Ready ? Color.white : new Color(0.75f, 0.75f, 0.75f);
                Shadowed(new Rect(w / 2f - 300f, h / 2f + 40f, 600f, 26f), prompt, _center);
                GUI.color = Color.white;
            }

            var carry = Bootstrap.Player != null ? Bootstrap.Player.Carry : null;
            if (carry != null && carry.IsCarrying)
                Shadowed(new Rect(16f, h - 54f, 500f, 24f), "Traegt: " + carry.Held.DisplayName + "   [G] ablegen", _line);

            Shadowed(new Rect(16f, h - 30f, 500f, 24f), "[E] benutzen   [Shift] rennen   [F3] Konsole", _line);
        }

        static void Shadowed(Rect rect, string text, GUIStyle style)
        {
            var shadow = new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height);
            var keep = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f * keep.a);
            GUI.Label(shadow, text, style);
            GUI.color = keep;
            GUI.Label(rect, text, style);
        }
    }
}
