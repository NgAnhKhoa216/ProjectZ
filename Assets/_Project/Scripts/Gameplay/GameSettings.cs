using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>What a player chooses for this computer. Kept between games, and never part of a saved game.</summary>
    public static class GameSettings
    {
        private const string MasterKey = "MasterVolume";
        private const string EffectsKey = "EffectsVolume";
        private const string MusicKey = "MusicVolume";
        private const string VSyncKey = "VSync";
        private const string ViewKey = "View";
        private const string FpsKey = "ShowFps";

        public static float Master { get; private set; } = 1f;

        /// <summary>Everything except music.</summary>
        public static float Effects { get; private set; } = 1f;

        public static float Music { get; private set; } = 1f;

        /// <summary>Whether pictures wait for the screen. Without it the game is not limited in frames.</summary>
        public static bool IsVSyncOn { get; private set; } = true;

        public const float MinView = 0.6f;
        public const float MaxView = 1.25f;

        /// <summary>How much of the town is seen, as a part of the normal view. Smaller is nearer.</summary>
        public static float View { get; private set; } = 1f;

        public static bool IsFpsShown { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Load()
        {
            Master = PlayerPrefs.GetFloat(MasterKey, 1f);
            Effects = PlayerPrefs.GetFloat(EffectsKey, 1f);
            Music = PlayerPrefs.GetFloat(MusicKey, 1f);
            IsVSyncOn = PlayerPrefs.GetInt(VSyncKey, 1) == 1;
            View = Mathf.Clamp(PlayerPrefs.GetFloat(ViewKey, 1f), MinView, MaxView);
            IsFpsShown = PlayerPrefs.GetInt(FpsKey, 0) == 1;
            Apply();
        }

        public static void SetView(float view) => PlayerPrefs.SetFloat(ViewKey, View = Mathf.Clamp(view, MinView, MaxView));

        public static void SetFpsShown(bool isShown) => PlayerPrefs.SetInt(FpsKey, (IsFpsShown = isShown) ? 1 : 0);

        public static void SetMaster(float volume) => PlayerPrefs.SetFloat(MasterKey, AudioListener.volume = Master = volume);

        public static void SetEffects(float volume) => PlayerPrefs.SetFloat(EffectsKey, Effects = volume);

        public static void SetMusic(float volume) => PlayerPrefs.SetFloat(MusicKey, Music = volume);

        public static void SetVSync(bool isOn)
        {
            IsVSyncOn = isOn;
            PlayerPrefs.SetInt(VSyncKey, isOn ? 1 : 0);
            Apply();
        }

        /// <summary>Unity itself remembers this one.</summary>
        public static void SetFullscreen(bool isOn)
        {
            Resolution screen = Screen.currentResolution;
            if (isOn) Screen.SetResolution(screen.width, screen.height, FullScreenMode.FullScreenWindow);
            // Small enough that the frame of the window fits as well.
            else Screen.SetResolution(screen.width * 3 / 4, screen.height * 3 / 4, FullScreenMode.Windowed);
        }

        private static void Apply()
        {
            AudioListener.volume = Master;
            QualitySettings.vSyncCount = IsVSyncOn ? 1 : 0;
        }
    }
}
