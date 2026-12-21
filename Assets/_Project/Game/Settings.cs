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
        const string LanguageKey = "ww_language";
        const string FullKey = "ww_full";
        const string QualityKey = "ww_quality";
        const string ViewKey = "ww_view";
        const string LookKey = "ww_look";
        const string KeptKey = "ww_kept";

        public static float Volume = 0.55f;
        public static float Tools = 1f;
        public static float Signals = 1f;
        public static float MouseSpeed = 2.4f;

        /// <summary>The name over your head in somebody else's workshop.</summary>
        public static string PlayerName = "";

        /// <summary>The last code typed in, so nobody has to read it out twice.</summary>
        public static string LastCode = "";

        /// <summary>The save opened last, so the game comes back where it was left.</summary>
        public static string LastSlot = "";

        /// <summary>
        /// Which language the texts come in. English unless somebody says otherwise, because
        /// that is the one every key is written in.
        /// </summary>
        public static string Language = Core.Lang.Base;

        /// <summary>Over the whole screen, or in a window.</summary>
        public static bool Fullscreen = true;

        /// <summary>Nought is thin, one is the middle, two is everything on.</summary>
        public static int Quality = 1;

        /// <summary>How far the eye reaches, in metres. The wood is what costs here.</summary>
        public static float ViewDistance = 140f;

        /// <summary>
        /// What the person at this computer looks like. Kept here and not in the save, because
        /// they take their face along into somebody else's workshop.
        /// </summary>
        public static Core.Look Look = new Core.Look();

        /// <summary>How many looks can be kept aside.</summary>
        public const int Places = 3;

        /// <summary>
        /// Looks kept aside, as packed lines. They belong to the person and not to the save,
        /// the same as the look itself, so a figure built once turns up in every workshop.
        /// </summary>
        public static readonly string[] Kept = new string[Places];

        /// <summary>Puts what is worn right now into one of the places.</summary>
        public static void Store(int place)
        {
            if (place < 0 || place >= Places) return;

            Kept[place] = (Look ?? new Core.Look()).Pack();
            Save();
        }

        /// <summary>What is in one of the places, or nothing when it was never filled.</summary>
        public static Core.Look Stored(int place)
        {
            if (place < 0 || place >= Places) return null;
            return string.IsNullOrEmpty(Kept[place]) ? null : Core.Look.Unpack(Kept[place]);
        }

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
            Language = PlayerPrefs.GetString(LanguageKey, Language);
            Fullscreen = PlayerPrefs.GetInt(FullKey, Fullscreen ? 1 : 0) != 0;
            Quality = PlayerPrefs.GetInt(QualityKey, Quality);
            ViewDistance = PlayerPrefs.GetFloat(ViewKey, ViewDistance);
            Look = Core.Look.Unpack(PlayerPrefs.GetString(LookKey, ""));

            var kept = PlayerPrefs.GetString(KeptKey, "").Split(';');
            for (int i = 0; i < Places; i++) Kept[i] = i < kept.Length ? kept[i] : "";

            Apply();
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat(VolumeKey, Volume);
            PlayerPrefs.SetFloat(ToolsKey, Tools);
            PlayerPrefs.SetFloat(SignalsKey, Signals);
            PlayerPrefs.SetFloat(MouseKey, MouseSpeed);
            PlayerPrefs.SetString(NameKey, CleanName(PlayerName));
            PlayerPrefs.SetString(CodeKey, LastCode ?? "");
            PlayerPrefs.SetString(SlotKey, LastSlot ?? "");
            PlayerPrefs.SetString(LanguageKey, Language ?? Core.Lang.Base);
            PlayerPrefs.SetInt(FullKey, Fullscreen ? 1 : 0);
            PlayerPrefs.SetInt(QualityKey, Quality);
            PlayerPrefs.SetFloat(ViewKey, ViewDistance);
            PlayerPrefs.SetString(LookKey, (Look ?? new Core.Look()).Pack());

            for (int i = 0; i < Places; i++) if (Kept[i] == null) Kept[i] = "";
            PlayerPrefs.SetString(KeptKey, string.Join(";", Kept));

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

            Picture();
        }

        /// <summary>
        /// What the three steps of quality actually mean. Shadows and how far the eye reaches
        /// are what a weak machine chokes on, so those are what the steps change.
        /// </summary>
        public static void Picture()
        {
            int step = Mathf.Clamp(Quality, 0, 2);

            if (Screen.fullScreen != Fullscreen)
                Screen.fullScreenMode = Fullscreen ? FullScreenMode.FullScreenWindow
                                                   : FullScreenMode.Windowed;

            QualitySettings.shadowDistance = step == 0 ? 18f : step == 1 ? 40f : 75f;
            QualitySettings.shadows = step == 0 ? ShadowQuality.HardOnly : ShadowQuality.All;
            QualitySettings.shadowResolution = step == 2 ? ShadowResolution.High
                                                         : ShadowResolution.Medium;

            QualitySettings.vSyncCount = 1;

            var camera = Camera.main;
            if (camera != null) camera.farClipPlane = Mathf.Clamp(ViewDistance, 60f, 300f);

            // The wind is the one thing that costs with distance, so it follows the setting.
            if (Wind.Instance != null) Wind.Instance.Reach = step == 0 ? 18f : step == 1 ? 34f : 60f;

            RenderSettings.fog = step > 0;
        }

        /// <summary>A name that is neither empty nor long enough to cover somebody's head.</summary>
        public static string CleanName(string name)
        {
            if (string.IsNullOrEmpty(name)) return Core.Lang.T("settings.name.default");

            string trimmed = name.Trim();
            if (trimmed.Length == 0) return Core.Lang.T("settings.name.default");
            return trimmed.Length > 16 ? trimmed.Substring(0, 16) : trimmed;
        }
    }
}
