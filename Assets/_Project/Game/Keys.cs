using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// Movement reads keys directly instead of the old Horizontal and Vertical axes. Those axes
    /// also listen to joystick sticks, and any attached HID device that rests off centre makes
    /// the player walk by itself. Gamepad support comes with the Input System in M7.
    /// </summary>
    public static class Keys
    {
        /// <summary>Use whatever is in reach.</summary>
        public const KeyCode Use = KeyCode.E;
        /// <summary>Take a machine into your hands and put it down again.</summary>
        public const KeyCode Haul = KeyCode.F;
        /// <summary>A quarter turn, for whatever is in your hands.</summary>
        public const KeyCode Turn = KeyCode.R;
        /// <summary>Never mind, put it back.</summary>
        public const KeyCode Cancel = KeyCode.Q;
        /// <summary>Drop what you carry on the floor.</summary>
        public const KeyCode Let = KeyCode.G;
        /// <summary>A step higher, for a belt section in your hands.</summary>
        public const KeyCode Up = KeyCode.T;
        /// <summary>A step lower.</summary>
        public const KeyCode Down = KeyCode.Z;

        public static float Sideways => Axis(KeyCode.A, KeyCode.LeftArrow, KeyCode.D, KeyCode.RightArrow);
        public static float Forward => Axis(KeyCode.S, KeyCode.DownArrow, KeyCode.W, KeyCode.UpArrow);

        static float Axis(KeyCode negative, KeyCode negativeAlt, KeyCode positive, KeyCode positiveAlt)
        {
            float value = 0f;
            if (Input.GetKey(negative) || Input.GetKey(negativeAlt)) value -= 1f;
            if (Input.GetKey(positive) || Input.GetKey(positiveAlt)) value += 1f;
            return value;
        }
    }
}
