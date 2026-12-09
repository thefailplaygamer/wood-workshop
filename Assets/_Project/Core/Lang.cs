using System;
using System.Collections.Generic;

namespace WoodWorkshop.Core
{
    /// <summary>
    /// Every word the player reads. English is the ground truth and the fallback, other
    /// languages are tables on top of it. A missing key shows the English text, and a key that
    /// exists nowhere shows itself, which makes the gap visible instead of empty.
    ///
    /// Lives in the core without Unity, so a test can check the tables without starting the
    /// game.
    /// </summary>
    public static class Lang
    {
        /// <summary>The language the texts are written in. Never missing, never translated.</summary>
        public const string Base = "en";

        static readonly Dictionary<string, string> Ground = new Dictionary<string, string>();
        static readonly Dictionary<string, string> Chosen = new Dictionary<string, string>();

        /// <summary>Which language is on. Short code, as in the file name.</summary>
        public static string Current { get; private set; } = Base;


        /// <summary>
        /// Lays down the English table. Everything else falls back to this, so it is loaded
        /// once and never dropped.
        /// </summary>
        public static void Lay(Dictionary<string, string> words)
        {
            Ground.Clear();
            if (words == null) return;

            foreach (var pair in words) Ground[pair.Key] = pair.Value;
        }

        /// <summary>Switches to a table. An empty one means English.</summary>
        public static void Use(string code, Dictionary<string, string> words)
        {
            Chosen.Clear();

            if (words != null)
                foreach (var pair in words) Chosen[pair.Key] = pair.Value;

            Current = string.IsNullOrEmpty(code) ? Base : code;
        }

        /// <summary>How many words are known, English and the chosen language.</summary>
        public static int Count => Ground.Count;

        public static IEnumerable<string> Keys => Ground.Keys;

        public static bool Knows(string key) =>
            !string.IsNullOrEmpty(key) && (Chosen.ContainsKey(key) || Ground.ContainsKey(key));

        /// <summary>
        /// The word behind a key. Chosen language first, English second, the key itself last,
        /// because a label reading "hud.money" is a bug you can see.
        /// </summary>
        public static string T(string key)
        {
            if (string.IsNullOrEmpty(key)) return "";

            string word;
            if (Chosen.TryGetValue(key, out word) && !string.IsNullOrEmpty(word)) return word;
            if (Ground.TryGetValue(key, out word) && !string.IsNullOrEmpty(word)) return word;

            return key;
        }

        /// <summary>
        /// The same with holes in it, filled in order: "{0} needs wood". Keeping the holes
        /// numbered lets a translation move them around.
        /// </summary>
        public static string T(string key, params object[] parts)
        {
            string word = T(key);
            if (parts == null || parts.Length == 0) return word;

            try
            {
                return string.Format(word, parts);
            }
            catch (FormatException)
            {
                // A broken table must not take the game down.
                return word;
            }
        }

        /// <summary>
        /// A name out of the content data. The JSON carries the English name, the tables carry
        /// the rest, and a wood nobody translated keeps the name from the file.
        /// </summary>
        public static string Of(string key, string written)
        {
            if (string.IsNullOrEmpty(key)) return written ?? "";

            string word;
            if (Chosen.TryGetValue(key, out word) && !string.IsNullOrEmpty(word)) return word;
            if (!string.IsNullOrEmpty(written)) return written;
            if (Ground.TryGetValue(key, out word) && !string.IsNullOrEmpty(word)) return word;

            return key;
        }

        /// <summary>Forgets everything. For tests, which must not inherit a table.</summary>
        public static void Clear()
        {
            Ground.Clear();
            Chosen.Clear();
            Current = Base;
        }
    }
}
