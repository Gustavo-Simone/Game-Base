using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SettingsSystem
{
    /// <summary>
    /// Reusable, decoupled UI controller for game Settings menus (Audio, Graphics, Display,
    /// VSync, FPS Cap, Reset to Defaults) with controller/keyboard focus and optional localization hook.
    /// </summary>
    public class SettingsMenuUI : MonoBehaviour
    {
        [Header("Audio Controls")]
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Text masterValueText;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Text musicValueText;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Text sfxValueText;

        [Header("Graphics & Performance")]
        [SerializeField] private Dropdown graphicsDropdown;
        [SerializeField] private Dropdown fpsDropdown;
        [SerializeField] private Toggle vsyncToggle;

        [Header("Display Controls")]
        [SerializeField] private Toggle fullscreenToggle;
        [SerializeField] private Dropdown resolutionDropdown;
        [SerializeField] private Vector2Int[] availableResolutions =
        {
            new Vector2Int(1280, 720),
            new Vector2Int(1920, 1080),
            new Vector2Int(2560, 1440),
            new Vector2Int(3840, 2160)
        };

        [Header("Action Buttons & Telemetry")]
        [SerializeField] private Button resetButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private Text telemetryText;

        [Header("Events")]
        public UnityEvent OnClosed;

        /// <summary>
        /// Optional external localization callback: (key, fallback) => localizedString.
        /// Plug in your LocalizationManager without creating a hard package dependency.
        /// </summary>
        public static Func<string, string, string> LocalizationResolver;

        private static readonly int[] FpsOptions = { 30, 60, 120, -1 };
        private bool isUpdatingUI;

        public Dropdown GraphicsDropdown => graphicsDropdown;
        public Dropdown ResolutionDropdown => resolutionDropdown;

        public void WireReferences(
            Slider masterSl, Text masterTxt,
            Slider musicSl, Text musicTxt,
            Slider sfxSl, Text sfxTxt,
            Dropdown gfxDrop, Dropdown fpsDrop, Toggle vsyncTog,
            Toggle fullTog, Dropdown resDrop,
            Button resetBtn, Button closeBtn, Text telemetryTxt)
        {
            masterSlider = masterSl;
            masterValueText = masterTxt;
            musicSlider = musicSl;
            musicValueText = musicTxt;
            sfxSlider = sfxSl;
            sfxValueText = sfxTxt;
            graphicsDropdown = gfxDrop;
            fpsDropdown = fpsDrop;
            vsyncToggle = vsyncTog;
            fullscreenToggle = fullTog;
            resolutionDropdown = resDrop;
            resetButton = resetBtn;
            closeButton = closeBtn;
            telemetryText = telemetryTxt;
        }

        private void Awake()
        {
            if (masterSlider != null) masterSlider.onValueChanged.AddListener(OnMasterSliderChanged);
            if (musicSlider != null) musicSlider.onValueChanged.AddListener(OnMusicSliderChanged);
            if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(OnSFXSliderChanged);
            if (graphicsDropdown != null) graphicsDropdown.onValueChanged.AddListener(OnGraphicsDropdownChanged);
            if (fpsDropdown != null) fpsDropdown.onValueChanged.AddListener(OnFpsDropdownChanged);
            if (vsyncToggle != null) vsyncToggle.onValueChanged.AddListener(OnVSyncToggleChanged);
            if (fullscreenToggle != null) fullscreenToggle.onValueChanged.AddListener(OnFullscreenToggleChanged);
            if (resolutionDropdown != null) resolutionDropdown.onValueChanged.AddListener(OnResolutionDropdownChanged);
            if (resetButton != null) resetButton.onClick.AddListener(OnResetClicked);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
        }

        private void OnEnable()
        {
            RefreshUI();
            if (masterSlider != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(masterSlider.gameObject);
            }
        }

        public void RefreshUI()
        {
            isUpdatingUI = true;

            float master = SettingsManager.MasterVolume;
            if (masterSlider != null) masterSlider.SetValueWithoutNotify(master);
            UpdateVolumeLabel(masterValueText, master);

            float music = SettingsManager.MusicVolume;
            if (musicSlider != null) musicSlider.SetValueWithoutNotify(music);
            UpdateVolumeLabel(musicValueText, music);

            float sfx = SettingsManager.SFXVolume;
            if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(sfx);
            UpdateVolumeLabel(sfxValueText, sfx);

            RefreshGraphicsOptions();
            RefreshFpsOptions();

            if (vsyncToggle != null) vsyncToggle.SetIsOnWithoutNotify(SettingsManager.VSync);
            if (fullscreenToggle != null) fullscreenToggle.SetIsOnWithoutNotify(SettingsManager.Fullscreen);

            RefreshResolutionOptions();
            UpdateTelemetry();

            isUpdatingUI = false;
        }

        public void Open()
        {
            gameObject.SetActive(true);
            RefreshUI();
        }

        public void Close()
        {
            gameObject.SetActive(false);
            OnClosed?.Invoke();
        }

        private void RefreshGraphicsOptions()
        {
            if (graphicsDropdown == null) return;
            string low = ResolveText("settings.quality_low", "LOW");
            string med = ResolveText("settings.quality_medium", "MEDIUM");
            string high = ResolveText("settings.quality_high", "HIGH");

            graphicsDropdown.ClearOptions();
            graphicsDropdown.AddOptions(new List<string> { low, med, high });
            graphicsDropdown.SetValueWithoutNotify(SettingsManager.GraphicQuality);
        }

        private void RefreshFpsOptions()
        {
            if (fpsDropdown == null) return;
            fpsDropdown.ClearOptions();
            fpsDropdown.AddOptions(new List<string> { "30 FPS", "60 FPS", "120 FPS", "Uncapped" });

            int target = SettingsManager.TargetFrameRate;
            int idx = 1;
            for (int i = 0; i < FpsOptions.Length; i++)
            {
                if (FpsOptions[i] == target) { idx = i; break; }
            }
            fpsDropdown.SetValueWithoutNotify(idx);
        }

        private void RefreshResolutionOptions()
        {
            if (resolutionDropdown == null) return;
            resolutionDropdown.ClearOptions();

            var options = new List<string>();
            int selected = 0;
            int curW = SettingsManager.ResolutionWidth;
            int curH = SettingsManager.ResolutionHeight;

            for (int i = 0; i < availableResolutions.Length; i++)
            {
                Vector2Int r = availableResolutions[i];
                options.Add(FormatResolution(r.x, r.y));
                if (r.x == curW && r.y == curH) selected = i;
            }

            resolutionDropdown.AddOptions(options);
            resolutionDropdown.SetValueWithoutNotify(selected);
        }

        private static string FormatResolution(int w, int h)
        {
            if (w == 1280 && h == 720) return "1280 x 720 (HD)";
            if (w == 1920 && h == 1080) return "1920 x 1080 (Full HD)";
            if (w == 2560 && h == 1440) return "2560 x 1440 (2K QHD)";
            if (w == 3840 && h == 2160) return "3840 x 2160 (4K UHD)";
            return $"{w} x {h}";
        }

        private static string ResolveText(string key, string fallback)
        {
            if (LocalizationResolver != null)
            {
                string localized = LocalizationResolver(key, fallback);
                if (!string.IsNullOrEmpty(localized)) return localized;
            }
            return fallback;
        }

        private void OnMasterSliderChanged(float v)
        {
            if (isUpdatingUI) return;
            SettingsManager.SetMasterVolume(v);
            UpdateVolumeLabel(masterValueText, v);
            UpdateTelemetry();
        }

        private void OnMusicSliderChanged(float v)
        {
            if (isUpdatingUI) return;
            SettingsManager.SetMusicVolume(v);
            UpdateVolumeLabel(musicValueText, v);
            UpdateTelemetry();
        }

        private void OnSFXSliderChanged(float v)
        {
            if (isUpdatingUI) return;
            SettingsManager.SetSFXVolume(v);
            UpdateVolumeLabel(sfxValueText, v);
            UpdateTelemetry();
        }

        private void OnGraphicsDropdownChanged(int idx)
        {
            if (isUpdatingUI) return;
            SettingsManager.SetGraphicQuality(idx);
            UpdateTelemetry();
        }

        private void OnFpsDropdownChanged(int idx)
        {
            if (isUpdatingUI || idx < 0 || idx >= FpsOptions.Length) return;
            SettingsManager.SetTargetFrameRate(FpsOptions[idx]);
            UpdateTelemetry();
        }

        private void OnVSyncToggleChanged(bool on)
        {
            if (isUpdatingUI) return;
            SettingsManager.SetVSync(on);
            UpdateTelemetry();
        }

        private void OnFullscreenToggleChanged(bool on)
        {
            if (isUpdatingUI) return;
            SettingsManager.SetFullscreen(on);
            UpdateTelemetry();
        }

        private void OnResolutionDropdownChanged(int idx)
        {
            if (isUpdatingUI || idx < 0 || idx >= availableResolutions.Length) return;
            Vector2Int r = availableResolutions[idx];
            SettingsManager.SetResolution(r.x, r.y, idx);
            UpdateTelemetry();
        }

        private void OnResetClicked()
        {
            SettingsManager.ResetToDefaults();
            RefreshUI();
        }

        private static void UpdateVolumeLabel(Text label, float value)
        {
            if (label == null) return;
            float db = SettingsManager.LinearToDecibels(value);
            label.text = $"{Mathf.RoundToInt(value * 100f)}%  ({db:0.0} dB)";
        }

        private void UpdateTelemetry()
        {
            if (telemetryText == null) return;
            string[] tiers = { "LOW", "MEDIUM", "HIGH" };
            string tier = tiers[Mathf.Clamp(SettingsManager.GraphicQuality, 0, 2)];
            string mode = SettingsManager.Fullscreen ? "Fullscreen" : "Windowed";
            string vsync = SettingsManager.VSync ? "ON" : "OFF";
            string fps = SettingsManager.TargetFrameRate < 0 ? "Uncapped" : $"{SettingsManager.TargetFrameRate} FPS";
            telemetryText.text =
                $"Saved State  |  Quality: {tier}  •  Display: {SettingsManager.ResolutionWidth}x{SettingsManager.ResolutionHeight} ({mode})  •  VSync: {vsync}  •  Cap: {fps}";
        }
    }
}
