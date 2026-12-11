using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// One short line where the eyes already are. The game says no often enough, too heavy,
    /// not your wood, the frame takes only logs, and a line in the log on F11 is a line
    /// nobody reads. It stands under the cross hairs for a moment and then goes again.
    /// </summary>
    public static class Remark
    {
        static string _line;
        static float _at;

        /// <summary>How long a line stays up, in seconds.</summary>
        public const float Holds = 2.4f;

        /// <summary>Says it. The same line twice in a row only starts the clock over.</summary>
        public static void Say(string line)
        {
            if (string.IsNullOrEmpty(line)) return;

            _line = line;
            _at = Time.time;
        }

        /// <summary>What is standing there right now, or null.</summary>
        public static string Saying => _line != null && Time.time - _at < Holds ? _line : null;

        /// <summary>Takes it down at once, for a window that opens over it.</summary>
        public static void Clear()
        {
            _line = null;
            _at = 0f;
        }
    }
}
