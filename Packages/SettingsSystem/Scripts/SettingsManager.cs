using System;
using UnityEngine;

namespace SettingsSystem
{
    /// <summary>
    /// Centralized, decoupled game settings service handling Audio, Graphics Quality,
    /// Display Mode, Resolution, VSync, and Target Frame Rate with automatic startup
    /// application, pluggable persistence (ISettingsStorage), and reactive C# events.
    /// </summary>
    public static class SettingsManager
    {
        public const string PREFS_MASTER_VOLUME = "Settings_MasterVolume";
        public const string PREFS_MUSIC_VOLUME = "MusicVolume";
        public const string PREFS_SFX_VOLUME = "SFXVolume";
        public const string PREFS_GRAPHIC_QUALITY = "GraphicQuality";
        public const string PREFS_FULLSCREEN = "Fullscreen";
        public const string PREFS_RES_WIDTH = "ResolutionWidth";
        public const string PREFS_RES_HEIGHT = "ResolutionHeight";
        public const string PREFS_RESOLUTION_INDEX = "ResolutionIndex";
        public const string PREFS_VSYNC = "Settings_VSync";
        public const string PREFS_TARGET_FPS = "Settings_TargetFPS";

        public const float DEFAULT_MASTER_VOLUME = 1f;
        public const float DEFAULT_MUSIC_VOLUME = 0.85f;
        public const float DEFAULT_SFX_VOLUME = 0.90f;
        public const int DEFAULT_GRAPHIC_QUALITY = 1; // Medium
        public const bool DEFAULT_FULLSCREEN = true;
        public const int DEFAULT_RES_WIDTH = 1920;
        public const int DEFAULT_RES_HEIGHT = 1080;
        public const bool DEFAULT_VSYNC = true;
        public const int DEFAULT_TARGET_FPS = 60;

        private static ISettingsStorage storage = new PlayerPrefsSettingsStorage();

        /// <summary>
        /// Swap persistence backend (e.g., JSON file, Steam Cloud, or in-memory mock for unit tests).
        /// </summary>
        public static ISettingsStorage Storage
        {
            get => storage;
            set => storage = value ?? new PlayerPrefsSettingsStorage();
        }

        public static event Action<float> OnMasterVolumeChanged;
        public static event Action<float> OnMusicVolumeChanged;
        public static event Action<float> OnSFXVolumeChanged;
        public static event Action<int> OnGraphicQualityChanged;
        public static event Action<bool> OnFullscreenChanged;
        public static event Action<int, int> OnResolutionChanged;
        public static event Action<bool> OnVSyncChanged;
        public static event Action<int> OnTargetFrameRateChanged;
        public static event Action OnSettingsReset;

        public static float MasterVolume
        {
            get => Mathf.Clamp01(storage.GetFloat(PREFS_MASTER_VOLUME, DEFAULT_MASTER_VOLUME));
            set => SetMasterVolume(value);
        }

        public static float MusicVolume
        {
            get => Mathf.Clamp01(storage.GetFloat(PREFS_MUSIC_VOLUME, DEFAULT_MUSIC_VOLUME));
            set => SetMusicVolume(value);
        }

        public static float SFXVolume
        {
            get => Mathf.Clamp01(storage.GetFloat(PREFS_SFX_VOLUME, DEFAULT_SFX_VOLUME));
            set => SetSFXVolume(value);
        }

        public static int GraphicQuality
        {
            get => Mathf.Clamp(storage.GetInt(PREFS_GRAPHIC_QUALITY, DEFAULT_GRAPHIC_QUALITY), 0, 2);
            set => SetGraphicQuality(value);
        }

        public static bool Fullscreen
        {
            get => storage.GetInt(PREFS_FULLSCREEN, DEFAULT_FULLSCREEN ? 1 : 0) == 1;
            set => SetFullscreen(value);
        }

        public static int ResolutionWidth => Mathf.Max(640, storage.GetInt(PREFS_RES_WIDTH, DEFAULT_RES_WIDTH));
        public static int ResolutionHeight => Mathf.Max(360, storage.GetInt(PREFS_RES_HEIGHT, DEFAULT_RES_HEIGHT));
        public static int ResolutionIndex => Mathf.Max(0, storage.GetInt(PREFS_RESOLUTION_INDEX, 0));

        public static bool VSync
        {
            get => storage.GetInt(PREFS_VSYNC, DEFAULT_VSYNC ? 1 : 0) == 1;
            set => SetVSync(value);
        }

        public static int TargetFrameRate
        {
            get => storage.GetInt(PREFS_TARGET_FPS, DEFAULT_TARGET_FPS);
            set => SetTargetFrameRate(value);
        }

        /// <summary>
        /// Converts a linear 0..1 slider value into logarithmic decibels (-80 dB to 0 dB) for Unity AudioMixers.
        /// </summary>
        public static float LinearToDecibels(float linear)
        {
            return linear > 0.0001f ? Mathf.Log10(Mathf.Clamp01(linear)) * 20f : -80f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void InitializeSettings()
        {
            ApplyGraphicQuality(GraphicQuality);
            ApplyVSync(VSync);
            ApplyTargetFrameRate(TargetFrameRate);
            AudioListener.volume = MasterVolume;

            if (!Application.isBatchMode)
            {
                ApplyResolution(ResolutionWidth, ResolutionHeight, Fullscreen);
            }
        }

        public static void SetMasterVolume(float volume)
        {
            volume = Mathf.Clamp01(volume);
            storage.SetFloat(PREFS_MASTER_VOLUME, volume);
            storage.Save();

            AudioListener.volume = volume;
            OnMasterVolumeChanged?.Invoke(volume);
        }

        public static void SetMusicVolume(float volume)
        {
            volume = Mathf.Clamp01(volume);
            storage.SetFloat(PREFS_MUSIC_VOLUME, volume);
            storage.Save();

            OnMusicVolumeChanged?.Invoke(volume);
        }

        public static void SetSFXVolume(float volume)
        {
            volume = Mathf.Clamp01(volume);
            storage.SetFloat(PREFS_SFX_VOLUME, volume);
            storage.Save();

            OnSFXVolumeChanged?.Invoke(volume);
        }

        public static void SetGraphicQuality(int level)
        {
            level = Mathf.Clamp(level, 0, 2);
            storage.SetInt(PREFS_GRAPHIC_QUALITY, level);
            storage.Save();

            ApplyGraphicQuality(level);
            OnGraphicQualityChanged?.Invoke(level);
        }

        public static void SetFullscreen(bool isFullscreen)
        {
            storage.SetInt(PREFS_FULLSCREEN, isFullscreen ? 1 : 0);
            storage.Save();

            if (!Application.isBatchMode)
            {
                ApplyResolution(ResolutionWidth, ResolutionHeight, isFullscreen);
            }
            OnFullscreenChanged?.Invoke(isFullscreen);
        }

        public static void SetResolution(int width, int height, int index = -1)
        {
            if (width <= 0 || height <= 0) return;

            storage.SetInt(PREFS_RES_WIDTH, width);
            storage.SetInt(PREFS_RES_HEIGHT, height);
            if (index >= 0)
            {
                storage.SetInt(PREFS_RESOLUTION_INDEX, index);
            }
            storage.Save();

            if (!Application.isBatchMode)
            {
                ApplyResolution(width, height, Fullscreen);
            }
            OnResolutionChanged?.Invoke(width, height);
        }

        public static void SetVSync(bool enabled)
        {
            storage.SetInt(PREFS_VSYNC, enabled ? 1 : 0);
            storage.Save();

            ApplyVSync(enabled);
            OnVSyncChanged?.Invoke(enabled);
        }

        public static void SetTargetFrameRate(int fps)
        {
            if (fps != -1 && fps < 30) fps = 30;
            storage.SetInt(PREFS_TARGET_FPS, fps);
            storage.Save();

            ApplyTargetFrameRate(fps);
            OnTargetFrameRateChanged?.Invoke(fps);
        }

        /// <summary>
        /// Resets every setting back to factory defaults and notifies all listeners.
        /// </summary>
        public static void ResetToDefaults()
        {
            SetMasterVolume(DEFAULT_MASTER_VOLUME);
            SetMusicVolume(DEFAULT_MUSIC_VOLUME);
            SetSFXVolume(DEFAULT_SFX_VOLUME);
            SetGraphicQuality(DEFAULT_GRAPHIC_QUALITY);
            SetVSync(DEFAULT_VSYNC);
            SetTargetFrameRate(DEFAULT_TARGET_FPS);
            SetFullscreen(DEFAULT_FULLSCREEN);
            SetResolution(DEFAULT_RES_WIDTH, DEFAULT_RES_HEIGHT, 1);
            OnSettingsReset?.Invoke();
        }

        public static void ApplyResolution(int width, int height, bool isFullscreen)
        {
            if (width <= 0 || height <= 0) return;
            FullScreenMode mode = isFullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            Screen.SetResolution(width, height, mode);
        }

        private static void ApplyGraphicQuality(int level)
        {
            int maxQuality = QualitySettings.names.Length - 1;
            if (maxQuality >= 0)
            {
                int unityLevel = Mathf.Clamp(level, 0, maxQuality);
                QualitySettings.SetQualityLevel(unityLevel, true);
            }

            switch (level)
            {
                case 0: // Low
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
                    break;
                case 1: // Medium
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
                    break;
                case 2: // High
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                    break;
            }
        }

        private static void ApplyVSync(bool enabled)
        {
            QualitySettings.vSyncCount = enabled ? 1 : 0;
        }

        private static void ApplyTargetFrameRate(int fps)
        {
            Application.targetFrameRate = fps;
        }
    }
}
