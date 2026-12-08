using System.Globalization;
using UnityEngine;
using WoodWorkshop.Game;

namespace WoodWorkshop.Dev
{
    /// <summary>Numbers that matter while testing. F11 switches it on.</summary>
    public sealed class DebugOverlay : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var go = new GameObject("DebugOverlay");
            go.AddComponent<DebugOverlay>();
            DontDestroyOnLoad(go);
#endif
        }

        bool _on;
        float _frameMs;
        GUIStyle _style;

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F11)) _on = !_on;
            _frameMs = Mathf.Lerp(_frameMs, Time.unscaledDeltaTime * 1000f, 0.1f);
        }

        void OnGUI()
        {
            if (!_on) return;

            if (_style == null)
                _style = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.UpperRight };

            var runtime = GameRuntime.Instance;
            var text = _frameMs.ToString("0.0", CultureInfo.InvariantCulture) + " ms, " +
                       (1000f / Mathf.Max(_frameMs, 0.01f)).ToString("0", CultureInfo.InvariantCulture) + " FPS";

            if (runtime != null && runtime.Company != null)
            {
                var c = runtime.Company;
                text += "\nTakt " + c.Clock.Tick +
                        "\nTempo x" + c.Clock.TimeScale.ToString("0.##", CultureInfo.InvariantCulture) +
                        "\nKonto " + c.Wallet.Balance +
                        "\nLager " + c.Store.TotalItems +
                        "\nInhalte " + runtime.Content.Count +
                        "\nHinweise " + runtime.LoadResult.Issues.Count;
            }

            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.Label(new Rect(Screen.width - 239f, 11f, 230f, 180f), text, _style);
            GUI.color = Color.white;
            GUI.Label(new Rect(Screen.width - 240f, 10f, 230f, 180f), text, _style);
        }
    }
}
