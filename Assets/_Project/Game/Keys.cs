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
