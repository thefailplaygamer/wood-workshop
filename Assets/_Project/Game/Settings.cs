using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// What the person at this computer prefers: how loud, how fast the mouse, and under which
    /// name they turn up in somebody else's workshop. Belongs to the machine and not to the
    /// save, because the save belongs to the company and travels between players.
    /// </summary>
    public static class Settings
    {
        const string VolumeKey = "ww_volume";
        const string ToolsKey = "ww_tools";
        const string SignalsKey = "ww_signals";
        const string MouseKey = "ww_mouse";
        const string NameKey = "ww_name";
        const string CodeKey = "ww_code";
        const string SlotKey = "ww_slot";

        public static float Volume = 0.55f;
        public static float Tools = 1f;
        public static float Signals = 1f;
        public static float MouseSpeed = 2.4f;

        /// <summary>The name over your head in somebody else's workshop.</summary>
        public static string PlayerName = "Meister";

        /// <summary>The last code typed in, so nobody has to read it out twice.</summary>
        public static string LastCode = "";

        /// <summary>The save opened last, so the game comes back where it was left.</summary>
        public static string LastSlot = "";

        static bool _read;

        public static void Load()
        {
            if (_read) return;
            _read = true;

            Volume = PlayerPrefs.GetFloat(VolumeKey, Volume);
            Tools = PlayerPrefs.GetFloat(ToolsKey, Tools);
            Signals = PlayerPrefs.GetFloat(SignalsKey, Signals);
            MouseSpeed = PlayerPrefs.GetFloat(MouseKey, MouseSpeed);
            PlayerName = PlayerPrefs.GetString(NameKey, PlayerName);
            LastCode = PlayerPrefs.GetString(CodeKey, LastCode);
            LastSlot = PlayerPrefs.GetString(SlotKey, LastSlot);

            Apply();
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat(VolumeKey, Volume);
            PlayerPrefs.SetFloat(ToolsKey, Tools);
            PlayerPrefs.SetFloat(SignalsKey, Signals);
            PlayerPrefs.SetFloat(MouseKey, MouseSpeed);
            PlayerPrefs.SetString(NameKey, PlayerName ?? "Meister");
            PlayerPrefs.SetString(CodeKey, LastCode ?? "");
            PlayerPrefs.SetString(SlotKey, LastSlot ?? "");
            PlayerPrefs.Save();

            Apply();
        }

        /// <summary>Puts the numbers where they actually do something.</summary>
        public static void Apply()
        {
            Sounds.Volume = Mathf.Clamp01(Volume);
            Sounds.ToolVolume = Mathf.Clamp01(Tools);
            Sounds.SignalVolume = Mathf.Clamp01(Signals);

            var player = Bootstrap.Player;
            if (player != null && player.Controller != null)
                player.Controller.MouseSensitivity = Mathf.Clamp(MouseSpeed, 0.4f, 8f);
        }

        /// <summary>A name that is neither empty nor long enough to cover somebody's head.</summary>
        public static string CleanName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "Meister";

            string trimmed = name.Trim();
            if (trimmed.Length == 0) return "Meister";
            return trimmed.Length > 16 ? trimmed.Substring(0, 16) : trimmed;
        }
    }
}
