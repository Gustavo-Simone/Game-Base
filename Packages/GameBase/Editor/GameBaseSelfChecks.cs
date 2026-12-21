using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace GameBase.Editor
{
    /// <summary>
    /// Deterministic self-checks verifying all three Game-Base pillars:
    /// SettingsManager & ISettingsStorage, TimeManager, and multi-source PauseSystem.
    /// </summary>
    public static class GameBaseSelfChecks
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

        [MenuItem("Tools/Game Base/Run Self Checks")]
        public static string Run()
        {
            ISettingsStorage originalStorage = SettingsManager.Storage;
            float originalTimeScale = Time.timeScale;
            float originalFixedDelta = Time.fixedDeltaTime;
            var mem = new MemoryStorage();
            SettingsManager.Storage = mem;
            int passed = 0;

            GameObject tempHost = null;
            try
            {
                // --- SETTINGS CHECKS ---
                SettingsManager.SetMasterVolume(1.5f);
                Require(Mathf.Approximately(SettingsManager.MasterVolume, 1f), "MasterVolume clamps > 1");
                passed++;

                SettingsManager.SetMusicVolume(-0.4f);
                Require(Mathf.Approximately(SettingsManager.MusicVolume, 0f), "MusicVolume clamps < 0");
                passed++;

                float receivedSfx = -1f;
                Action<float> sfxHandler = v => receivedSfx = v;
                SettingsManager.OnSFXVolumeChanged += sfxHandler;
                SettingsManager.SetSFXVolume(0.65f);
                SettingsManager.OnSFXVolumeChanged -= sfxHandler;
                Require(Mathf.Approximately(receivedSfx, 0.65f), "OnSFXVolumeChanged fires");
                passed++;

                SettingsManager.SetGraphicQuality(99);
                Require(SettingsManager.GraphicQuality == 2, "GraphicQuality clamps to [0..2]");
                passed++;

                SettingsManager.SetResolution(2560, 1440, 2);
                SettingsManager.SetFullscreen(false);
                Require(SettingsManager.ResolutionWidth == 2560 && !SettingsManager.Fullscreen, "Display settings persist");
                passed++;

                SettingsManager.SetVSync(false);
                SettingsManager.SetTargetFrameRate(120);
                Require(!SettingsManager.VSync && SettingsManager.TargetFrameRate == 120, "VSync & FPS persist");
                passed++;

                Require(Mathf.Approximately(SettingsManager.LinearToDecibels(1f), 0f)
                        && Mathf.Approximately(SettingsManager.LinearToDecibels(0f), -80f)
                        && Mathf.Abs(SettingsManager.LinearToDecibels(0.5f) - (-6.0206f)) < 0.01f, "LinearToDecibels accuracy");
                passed++;

                bool resetFired = false;
                Action resetHandler = () => resetFired = true;
                SettingsManager.OnSettingsReset += resetHandler;
                SettingsManager.ResetToDefaults();
                SettingsManager.OnSettingsReset -= resetHandler;
                Require(resetFired && mem.SaveCalls > 0, "ResetToDefaults restores and saves");
                passed++;

                // --- TIME MANAGER CHECKS ---
                tempHost = new GameObject("__GameBaseSelfCheckHost");
                TimeManager tm = tempHost.AddComponent<TimeManager>();
                tm.Initialize();
                PauseSystem ps = tempHost.AddComponent<PauseSystem>();

                bool stoppedFired = false, resumedFired = false;
                tm.OnTimeStopped += () => stoppedFired = true;
                tm.OnTimeResumed += () => resumedFired = true;

                tm.SetTimeScale(0.25f);
                Require(Mathf.Abs(Time.timeScale - 0.25f) < 0.001f && Mathf.Abs(Time.fixedDeltaTime - 0.005f) < 0.001f,
                    $"SetTimeScale syncs Time.timeScale ({Time.timeScale}) and fixedDeltaTime ({Time.fixedDeltaTime})");
                passed++;

                tm.SetTimeScale(0f);
                Require(tm.IsTimeStopped && stoppedFired, "SetTimeScale(0) fires OnTimeStopped");
                passed++;

                tm.ResetTimeScale();
                Require(!tm.IsTimeStopped && resumedFired && Mathf.Approximately(Time.timeScale, 1f),
                    "ResetTimeScale restores 1.0x and fires OnTimeResumed");
                passed++;

                // --- PAUSE SYSTEM MULTI-SOURCE STACK CHECKS ---
                tm.SetTimeScale(0.5f); // Simulate pausing mid-slow-motion
                object modalA = new object();
                object modalB = new object();

                ps.RequestPause(modalA, true);
                Require(ps.IsPaused && Mathf.Approximately(Time.timeScale, 0f) && ps.ActivePauseLockCount == 1,
                    "RequestPause(modalA) pauses game");
                passed++;

                ps.RequestPause(modalB, true);
                ps.RequestPause(modalA, false);
                Require(ps.IsPaused && ps.ActivePauseLockCount == 1,
                    "Releasing modalA keeps game paused while modalB lock is active");
                passed++;

                ps.RequestPause(modalB, false);
                Require(!ps.IsPaused && Mathf.Approximately(Time.timeScale, 0.5f),
                    "Releasing final pause lock restores pre-pause TimeScale (0.5x)");
                passed++;

                ps.SetPaused(true);
                Require(ps.IsPaused && ps.IsManuallyPaused, "Manual pause sets IsPaused");
                ps.ClearAllPauseLocks();
                Require(!ps.IsPaused, "ClearAllPauseLocks unpauses cleanly");
                passed++;

                string msg = $"PASS: {passed} Game-Base self-checks succeeded (Settings, TimeManager, PauseSystem).";
                Debug.Log($"[GameBaseSelfChecks] {msg}");
                return msg;
            }
            finally
            {
                if (tempHost != null) UnityEngine.Object.DestroyImmediate(tempHost);
                SettingsManager.Storage = originalStorage;
                Time.timeScale = originalTimeScale;
                Time.fixedDeltaTime = originalFixedDelta;
            }
        }

        private static void Require(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException("GameBaseSelfChecks FAILED: " + label);
        }
    }
}
