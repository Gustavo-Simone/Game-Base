using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SettingsSystem.Editor
{
    /// <summary>
    /// Deterministic self-checks verifying storage abstraction, clamping, events,
    /// logarithmic dB math, and reset-to-defaults without polluting real PlayerPrefs.
    /// </summary>
    public static class SettingsSelfChecks
    {
        private sealed class MemoryStorage : ISettingsStorage
        {
            private readonly Dictionary<string, float> floats = new Dictionary<string, float>();
            private readonly Dictionary<string, int> ints = new Dictionary<string, int>();
            public int SaveCalls { get; private set; }

            public float GetFloat(string key, float defaultValue) => floats.TryGetValue(key, out float v) ? v : defaultValue;
            public void SetFloat(string key, float value) => floats[key] = value;
            public int GetInt(string key, int defaultValue) => ints.TryGetValue(key, out int v) ? v : defaultValue;
            public void SetInt(string key, int value) => ints[key] = value;
            public void DeleteKey(string key) { floats.Remove(key); ints.Remove(key); }
            public void Save() => SaveCalls++;
        }

        [MenuItem("Tools/Settings System/Run Self Checks")]
        public static string Run()
        {
            ISettingsStorage original = SettingsManager.Storage;
            var mem = new MemoryStorage();
            SettingsManager.Storage = mem;
            int passed = 0;

            try
            {
                // 1. Defaults & clamping
                SettingsManager.SetMasterVolume(1.5f);
                Require(Mathf.Approximately(SettingsManager.MasterVolume, 1f), "MasterVolume clamps > 1");
                passed++;

                SettingsManager.SetMusicVolume(-0.4f);
                Require(Mathf.Approximately(SettingsManager.MusicVolume, 0f), "MusicVolume clamps < 0");
                passed++;

                // 2. Event firing
                float receivedSfx = -1f;
                Action<float> sfxHandler = v => receivedSfx = v;
                SettingsManager.OnSFXVolumeChanged += sfxHandler;
                SettingsManager.SetSFXVolume(0.65f);
                SettingsManager.OnSFXVolumeChanged -= sfxHandler;
                Require(Mathf.Approximately(receivedSfx, 0.65f), "OnSFXVolumeChanged fires with clamped value");
                passed++;

                // 3. Quality clamping & event
                int receivedQ = -1;
                Action<int> qHandler = q => receivedQ = q;
                SettingsManager.OnGraphicQualityChanged += qHandler;
                SettingsManager.SetGraphicQuality(99);
                SettingsManager.OnGraphicQualityChanged -= qHandler;
                Require(SettingsManager.GraphicQuality == 2 && receivedQ == 2, "GraphicQuality clamps to [0..2]");
                passed++;

                // 4. Resolution & fullscreen
                int resW = 0, resH = 0;
                Action<int, int> resHandler = (w, h) => { resW = w; resH = h; };
                SettingsManager.OnResolutionChanged += resHandler;
                SettingsManager.SetResolution(2560, 1440, 2);
                SettingsManager.OnResolutionChanged -= resHandler;
                Require(resW == 2560 && resH == 1440 && SettingsManager.ResolutionIndex == 2, "Resolution persists width/height/index");
                passed++;

                SettingsManager.SetFullscreen(false);
                Require(!SettingsManager.Fullscreen, "Fullscreen persists false");
                passed++;

                // 5. VSync & FPS cap
                SettingsManager.SetVSync(false);
                SettingsManager.SetTargetFrameRate(120);
                Require(!SettingsManager.VSync && SettingsManager.TargetFrameRate == 120, "VSync & TargetFrameRate persist");
                passed++;

                // 6. Logarithmic dB conversion
                Require(Mathf.Approximately(SettingsManager.LinearToDecibels(1f), 0f), "1.0 linear == 0 dB");
                Require(Mathf.Approximately(SettingsManager.LinearToDecibels(0f), -80f), "0.0 linear == -80 dB");
                Require(Mathf.Abs(SettingsManager.LinearToDecibels(0.5f) - (-6.0206f)) < 0.01f, "0.5 linear ~= -6.02 dB");
                passed++;

                // 7. ResetToDefaults
                bool resetFired = false;
                Action resetHandler = () => resetFired = true;
                SettingsManager.OnSettingsReset += resetHandler;
                SettingsManager.ResetToDefaults();
                SettingsManager.OnSettingsReset -= resetHandler;
                Require(resetFired
                        && Mathf.Approximately(SettingsManager.MusicVolume, SettingsManager.DEFAULT_MUSIC_VOLUME)
                        && SettingsManager.GraphicQuality == SettingsManager.DEFAULT_GRAPHIC_QUALITY
                        && SettingsManager.Fullscreen == SettingsManager.DEFAULT_FULLSCREEN
                        && SettingsManager.ResolutionWidth == SettingsManager.DEFAULT_RES_WIDTH,
                    "ResetToDefaults restores defaults and fires OnSettingsReset");
                passed++;

                // 8. Storage Save calls
                Require(mem.SaveCalls > 0, "Storage.Save called on writes");
                passed++;

                string msg = $"PASS: {passed} Settings System self-checks succeeded.";
                Debug.Log($"[SettingsSelfChecks] {msg}");
                return msg;
            }
            finally
            {
                SettingsManager.Storage = original;
            }
        }

        private static void Require(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException("SettingsSelfChecks FAILED: " + label);
        }
    }
}
