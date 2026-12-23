using System.Collections.Generic;
using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// Every key the game listens to, and what it is set to. Movement reads keys directly
    /// instead of the old Horizontal and Vertical axes, because those also listen to joystick
    /// sticks and any attached device resting off centre makes the player walk by itself.
    ///
    /// What is bound to what belongs to this computer, like the volume, so it lives in the
    /// player preferences and never in the save.
    /// </summary>
    public static class Keys
    {
        /// <summary>One thing the player can do, and the key it is on.</summary>
        public sealed class Bind
        {
            public string Id;
            public KeyCode Key;
            public KeyCode Standard;

            /// <summary>The line in the options, out of the language table.</summary>
            public string Display => Core.Lang.T("keys." + Id);
        }

        static readonly List<Bind> All = new List<Bind>();

        static Bind Add(string id, KeyCode standard)
        {
            var bind = new Bind { Id = id, Key = standard, Standard = standard };
            All.Add(bind);
            return bind;
        }

        // The order here is the order in the options.
        static readonly Bind _forward = Add("forward", KeyCode.W);
        static readonly Bind _back = Add("back", KeyCode.S);
        static readonly Bind _left = Add("left", KeyCode.A);
        static readonly Bind _right = Add("right", KeyCode.D);
        static readonly Bind _jump = Add("jump", KeyCode.Space);
        static readonly Bind _run = Add("run", KeyCode.LeftShift);
        static readonly Bind _use = Add("use", KeyCode.E);
        static readonly Bind _haul = Add("haul", KeyCode.F);
        static readonly Bind _turn = Add("turn", KeyCode.R);
        static readonly Bind _cancel = Add("cancel", KeyCode.Q);
        static readonly Bind _let = Add("let", KeyCode.G);
        static readonly Bind _build = Add("build", KeyCode.B);
        static readonly Bind _wrench = Add("wrench", KeyCode.V);
        static readonly Bind _mark = Add("mark", KeyCode.M);
        static readonly Bind _board = Add("board", KeyCode.Tab);

        public static IReadOnlyList<Bind> Bindings => All;

        /// <summary>Use whatever is in reach.</summary>
        public static KeyCode Use => _use.Key;
        /// <summary>Take a machine into your hands and put it down again.</summary>
        public static KeyCode Haul => _haul.Key;
        /// <summary>A quarter turn, for whatever is in your hands.</summary>
        public static KeyCode Turn => _turn.Key;
        /// <summary>Never mind, put it back.</summary>
        public static KeyCode Cancel => _cancel.Key;
        /// <summary>Drop what you carry on the floor.</summary>
        public static KeyCode Let => _let.Key;
        /// <summary>Up and over.</summary>
        public static KeyCode Jump => _jump.Key;
        /// <summary>Faster, for as long as it is held.</summary>
        public static KeyCode Run => _run.Key;
        /// <summary>Opens what the workshop can build.</summary>
        public static KeyCode Build => _build.Key;
        /// <summary>Turns a conveyor's end around: pulling out, or putting in.</summary>
        public static KeyCode Wrench => _wrench.Key;
        /// <summary>Opens the board: the act, what it takes, and the whole ladder.</summary>
        public static KeyCode Board => _board.Key;
        public static KeyCode Mark => _mark.Key;

        public static float Sideways => Axis(_left.Key, KeyCode.LeftArrow, _right.Key, KeyCode.RightArrow);
        public static float Forward => Axis(_back.Key, KeyCode.DownArrow, _forward.Key, KeyCode.UpArrow);

        static float Axis(KeyCode negative, KeyCode negativeAlt, KeyCode positive, KeyCode positiveAlt)
        {
            float value = 0f;
            if (Input.GetKey(negative) || Input.GetKey(negativeAlt)) value -= 1f;
            if (Input.GetKey(positive) || Input.GetKey(positiveAlt)) value += 1f;
            return value;
        }

        /// <summary>
        /// Puts a key on an action. The same key twice would leave one of the two unreachable,
        /// so whoever had it before gives it up and is left unbound until somebody sets it.
        /// </summary>
        public static void Set(string id, KeyCode key)
        {
            Bind wanted = null;

            for (int i = 0; i < All.Count; i++)
            {
                if (All[i].Id == id) wanted = All[i];
                else if (All[i].Key == key) All[i].Key = KeyCode.None;
            }

            if (wanted == null) return;

            wanted.Key = key;
            Save();
        }

        /// <summary>Back to what the game shipped with.</summary>
        public static void Reset()
        {
            for (int i = 0; i < All.Count; i++) All[i].Key = All[i].Standard;
            Save();
        }

        /// <summary>The key in words, for a line in the options.</summary>
        public static string Name(KeyCode key)
        {
            if (key == KeyCode.None) return Core.Lang.T("keys.none");

            switch (key)
            {
                case KeyCode.Space: return Core.Lang.T("keys.space");
                case KeyCode.LeftShift: return Core.Lang.T("keys.shift");
                case KeyCode.RightShift: return Core.Lang.T("keys.shift");
                case KeyCode.LeftControl: return Core.Lang.T("keys.ctrl");
                case KeyCode.LeftAlt: return Core.Lang.T("keys.alt");
                case KeyCode.Tab: return Core.Lang.T("keys.tab");
                default: return key.ToString();
            }
        }

        static readonly string[] Marks = { "[E]", "[F]", "[R]", "[Q]", "[G]", "[B]", "[V]", "[M]" };
        static readonly Bind[] Meant = { _use, _haul, _turn, _cancel, _let, _build, _wrench, _mark };

        /// <summary>
        /// The texts name the keys the game ships with. Whoever moved one gets to read the key
        /// they put it on, and the language tables never have to know about it.
        /// </summary>
        public static string Hint(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('[') < 0) return text;

            bool moved = false;
            for (int i = 0; i < Meant.Length; i++)
                if (Meant[i].Key != Meant[i].Standard) moved = true;

            if (!moved) return text;

            // Two passes, so a key that took another one's place is not swapped twice.
            for (int i = 0; i < Marks.Length; i++) text = text.Replace(Marks[i], "[\u0001" + (char)('a' + i) + "]");
            for (int i = 0; i < Marks.Length; i++)
                text = text.Replace("\u0001" + (char)('a' + i), Name(Meant[i].Key));

            return text;
        }

        /// <summary>A key nobody may bind, because the game needs it for something else.</summary>
        public static bool Forbidden(KeyCode key) =>
            key == KeyCode.Escape || key == KeyCode.Return || key == KeyCode.F1 ||
            key == KeyCode.F3 || key == KeyCode.BackQuote ||
            key == KeyCode.Mouse0 || key == KeyCode.Mouse1;

        const string Prefix = "ww_key_";

        public static void Load()
        {
            for (int i = 0; i < All.Count; i++)
            {
                int stored = PlayerPrefs.GetInt(Prefix + All[i].Id, (int)All[i].Standard);
                All[i].Key = (KeyCode)stored;
            }
        }

        public static void Save()
        {
            if (GameRuntime.UnderTest) return;

            for (int i = 0; i < All.Count; i++)
                PlayerPrefs.SetInt(Prefix + All[i].Id, (int)All[i].Key);

            PlayerPrefs.Save();
        }
    }
}
