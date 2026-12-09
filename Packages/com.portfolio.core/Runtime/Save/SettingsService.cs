using System;
using UnityEngine;

namespace Portfolio.Core.Save
{
    [Serializable]
    public class GameSettingsData
    {
        public float masterVolume = 0.85f;
        public float musicVolume = 0.70f;
        public float sfxVolume = 0.90f;

        public bool fullscreen = true;
        public int resolutionWidth = 1920;
        public int resolutionHeight = 1080;
        public bool vsync = true;

        public float screenShake = 1.0f;
        public bool assistTrajectory = false;
        public bool assistSlowSpeed = false;
        public bool assistExtraShell = false;

        public string inputRebindsJson = string.Empty;
    }

    public interface ISettingsService
    {
        GameSettingsData Current { get; }
        event Action Changed;
        void ApplyAndSave();
        void ResetToDefaults();
    }

    /// <summary>Manages user settings, applies display/audio immediately, and persists on every change.</summary>
    public class SettingsService : ISettingsService
    {
        private const string SettingsKey = "kickback_settings";
        private readonly ISaveService _save;

        public GameSettingsData Current { get; private set; }
        public event Action Changed;

        public SettingsService(ISaveService saveService)
        {
            _save = saveService;
            Current = _save.Load<GameSettingsData>(SettingsKey);
            ApplyDisplaySettings();
        }

        public void ApplyAndSave()
        {
            Current.masterVolume = Mathf.Clamp01(Current.masterVolume);
            Current.musicVolume = Mathf.Clamp01(Current.musicVolume);
            Current.sfxVolume = Mathf.Clamp01(Current.sfxVolume);
            Current.screenShake = Mathf.Clamp01(Current.screenShake);

            ApplyDisplaySettings();
            _save.Save(SettingsKey, Current);
            Changed?.Invoke();
        }

        public void ResetToDefaults()
        {
            Current = new GameSettingsData();
            ApplyAndSave();
        }

        private void ApplyDisplaySettings()
        {
#if !UNITY_EDITOR && !UNITY_WEBGL
            if (Current.resolutionWidth >= 640 && Current.resolutionHeight >= 360)
            {
                Screen.SetResolution(Current.resolutionWidth, Current.resolutionHeight, Current.fullscreen);
            }
#else
            Screen.fullScreen = Current.fullscreen;
#endif
            QualitySettings.vSyncCount = Current.vsync ? 1 : 0;
        }
    }
}
