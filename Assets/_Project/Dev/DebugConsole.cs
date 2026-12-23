using System;
using System.Collections.Generic;
using UnityEngine;
using WoodWorkshop.Game;

namespace WoodWorkshop.Dev
{
    public sealed class ConsoleCommand
    {
        public string Name;
        public string Usage;
        public string Help;
        public Action<string[], DebugConsole> Run;
    }

    public static class CommandRegistry
    {
        static readonly Dictionary<string, ConsoleCommand> All = new Dictionary<string, ConsoleCommand>();

        public static IEnumerable<ConsoleCommand> Commands => All.Values;

        public static void Add(string name, string usage, string help, Action<string[], DebugConsole> run)
        {
            All[name] = new ConsoleCommand { Name = name, Usage = usage, Help = help, Run = run };
        }

        public static bool TryGet(string name, out ConsoleCommand command) => All.TryGetValue(name, out command);

        public static bool IsEmpty => All.Count == 0;
    }

    /// <summary>
    /// The console. Without it an incremental game cannot be tested, because nobody plays forty
    /// hours to check one number. Kept quiet rather than switched off: F3 and nothing else
    /// opens it, and a save that was helped along is marked for good.
    /// </summary>
    public sealed class DebugConsole : MonoBehaviour
    {
        public static DebugConsole Instance { get; private set; }

        /// <summary>
        /// Rides along in every build, the finished game included. It has no key in the
        /// options and no line in the interface, so nobody finds it by accident, and whoever
        /// knows about F3 is testing something.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var go = new GameObject("DebugKonsole");
            go.AddComponent<DebugConsole>();
            DontDestroyOnLoad(go);
        }

        readonly List<string> _lines = new List<string>();
        readonly List<string> _history = new List<string>();
        string _input = string.Empty;
        bool _open;
        bool _focusWanted;
        int _historyAt = -1;
        Vector2 _scroll;
        GUIStyle _mono;

        void Awake()
        {
            Instance = this;
            if (CommandRegistry.IsEmpty) DebugCommands.RegisterAll();
            Print("Konsole offen. help zeigt alle Befehle.");
        }

        void Update()
        {
            // What a guest types here would change only what the guest sees, until the next
            // picture from the host. So it stays shut in somebody else's workshop.
            if (Input.GetKeyDown(KeyCode.F3) && (_open || !NetGame.IsGuest)) Toggle();
        }

        InputGate.State _modeBefore = InputGate.State.Play;

        void Toggle()
        {
            _open = !_open;
            if (_open)
            {
                _modeBefore = InputGate.Mode;
                InputGate.Mode = InputGate.State.Menu;
            }
            else
            {
                InputGate.Mode = _modeBefore;
                _input = string.Empty;
            }
            _focusWanted = _open;
        }

        /// <summary>Told about every answer, for a run that nobody watches.</summary>
        public static Action<string> Said;

        public void Print(string line)
        {
            if (Said != null) Said(line);
            foreach (var part in line.Split('\n')) _lines.Add(part);
            while (_lines.Count > 400) _lines.RemoveAt(0);
            _scroll.y = float.MaxValue;
        }

        void OnGUI()
        {
            if (!_open) return;

            if (_mono == null)
                _mono = new GUIStyle(GUI.skin.label) { fontSize = 14, richText = false, wordWrap = true };

            float w = Screen.width;
            float h = Mathf.Min(380f, Screen.height * 0.55f);
            var area = new Rect(0f, 0f, w, h);

            GUI.color = new Color(0f, 0f, 0f, 0.86f);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUILayout.BeginArea(new Rect(10f, 6f, w - 20f, h - 12f));
            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.Height(h - 50f));
            for (int i = 0; i < _lines.Count; i++) GUILayout.Label(_lines[i], _mono);
            GUILayout.EndScrollView();

            HandleKeys();

            GUILayout.BeginHorizontal();
            GUILayout.Label(">", _mono, GUILayout.Width(12f));
            GUI.SetNextControlName("eingabe");
            _input = GUILayout.TextField(_input ?? string.Empty);
            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            if (_focusWanted)
            {
                GUI.FocusControl("eingabe");
                _focusWanted = false;
            }
        }

        void HandleKeys()
        {
            var e = Event.current;
            if (e.type != EventType.KeyDown) return;

            switch (e.keyCode)
            {
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    Submit();
                    e.Use();
                    break;
                case KeyCode.Escape:
                    Toggle();
                    e.Use();
                    break;
                case KeyCode.UpArrow:
                    StepHistory(1);
                    e.Use();
                    break;
                case KeyCode.DownArrow:
                    StepHistory(-1);
                    e.Use();
                    break;
            }
        }

        void StepHistory(int direction)
        {
            if (_history.Count == 0) return;
            _historyAt = Mathf.Clamp(_historyAt + direction, -1, _history.Count - 1);
            _input = _historyAt < 0 ? string.Empty : _history[_history.Count - 1 - _historyAt];
            _focusWanted = true;
        }

        void Submit()
        {
            string line = (_input ?? string.Empty).Trim();
            _input = string.Empty;
            _historyAt = -1;
            _focusWanted = true;
            if (line.Length == 0) return;

            _history.Add(line);
            Print("> " + line);
            Execute(line);
        }

        public void Execute(string line)
        {
            var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return;

            ConsoleCommand command;
            if (!CommandRegistry.TryGet(parts[0].ToLowerInvariant(), out command))
            {
                Print("Unbekannt: " + parts[0]);
                return;
            }

            var args = new string[parts.Length - 1];
            Array.Copy(parts, 1, args, 0, args.Length);

            try
            {
                command.Run(args, this);
            }
            catch (Exception ex)
            {
                Print("Fehler: " + ex.Message);
            }
        }

        public void Clear() => _lines.Clear();
    }
}
