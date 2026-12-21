# Unity Settings System

[![Unity 6](https://img.shields.io/badge/Unity-6000.6+-black.svg?style=flat&logo=unity)](https://unity.com/)
[![C#](https://img.shields.io/badge/C%23-SOLID_%26_UPM-blue.svg)](https://docs.microsoft.com/dotnet/csharp/)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

A **decoupled, production-tested Game Settings architecture** for Unity (extracted and generalized from *Jetlancer Survival*). Manages **Audio** (Master / Music / SFX with logarithmic dB conversion), **Graphics Quality**, **Display Mode**, **Resolution**, **VSync**, and **Target Frame Rate** with automatic `BeforeSceneLoad` initialization, pluggable storage (`ISettingsStorage`), reactive C# events, and a ready-to-play UI menu prefab.

<p align="center">
  <img src="Docs/Images/settings-demo.gif" alt="Interactive Unity Settings Menu demo" width="760">
  <br/><em>Play Mode demo: live audio dB scaling, quality presets, resolution switching, display toggles, and Reset to Defaults.</em>
</p>

| Settings Menu Panel | Resolution Selector Dropdown |
| :---: | :---: |
| ![Settings Menu](Docs/Images/settings-menu.png) | ![Resolution Dropdown](Docs/Images/settings-dropdown.png) |

---

## Key Features

- **Zero-Boilerplate Auto-Boot (`BeforeSceneLoad`)**: Automatically applies saved Quality Level, VSync, Target FPS, Master Volume, and Display Resolution before the first scene loads.
- **Pluggable Storage (`ISettingsStorage`)**: Ships with `PlayerPrefsSettingsStorage` by default; swap in JSON, Steam Cloud, or an in-memory mock for deterministic unit testing.
- **Reactive Event Bus**: Fires typed C# events (`OnMasterVolumeChanged`, `OnMusicVolumeChanged`, `OnSFXVolumeChanged`, `OnGraphicQualityChanged`, `OnFullscreenChanged`, `OnResolutionChanged`, `OnVSyncChanged`, `OnTargetFrameRateChanged`, `OnSettingsReset`) so audio, UI, and localization systems stay 100% decoupled.
- **Optional Localization Hook**: Plug in any localization system via `SettingsMenuUI.LocalizationResolver = (key, fallback) => ...` with zero hard package dependencies.
- **Built-In Self-Checks**: Run **Tools > Settings System > Run Self Checks** to verify clamping, storage persistence, dB math, events, and reset-to-defaults deterministically.

---

## Architecture Overview

```mermaid
flowchart TD
    UI[SettingsMenuUI<br/>Sliders, Dropdowns, Toggles] --> SM[SettingsManager<br/>Static Facade & BeforeSceneLoad Boot]
    SM --> ST[ISettingsStorage<br/>PlayerPrefs / JSON / Mock]
    SM --> ENG[Unity Engine APIs<br/>QualitySettings / Screen / AudioListener]
    SM -.->|OnMusicVolumeChanged / OnSFXVolumeChanged| AUD[AudioManager<br/>Sound-System Integration]
    LOC[LocalizationManager<br/>Optional LocalizationResolver] -.-> UI
```

---

## Quick Start & Integration

### 1. Run the Playable Demo
1. Open the project in **Unity 6** (`6000.6+`).
2. Open [`Assets/Scenes/SettingsDemo.unity`](Assets/Scenes/SettingsDemo.unity) (or rebuild anytime via **Tools > Settings System > Build Playable Demo Scene**).
3. Press **Play** to test every slider, dropdown, toggle, and **Reset to Defaults** live.

### 2. Connect to `Sound-System` and `Localization` (Zero Coupling)
```csharp
using SettingsSystem;

// Hook into Gustavo-Simone/Sound-System:
SettingsManager.OnMusicVolumeChanged += v => AudioManager.Instance?.SetMusicVolume(v);
SettingsManager.OnSFXVolumeChanged += v => AudioManager.Instance?.SetSFXVolume(v);

// Hook into Gustavo-Simone/Localization:
SettingsMenuUI.LocalizationResolver = (key, fallback) => Loc.T(key, fallback);
```

### 3. Install as a UPM Package
In Unity **Window > Package Manager > + > Add package from git URL...**:
```text
https://github.com/Gustavo-Simone/Settings-System.git?path=Packages/SettingsSystem
```

---

## Project Structure

```text
Packages/SettingsSystem/
├── package.json                           # UPM package manifest (com.gustavosimone.settingssystem)
├── CHANGELOG.md
├── Scripts/
│   ├── GustavoSimone.SettingsSystem.asmdef
│   ├── ISettingsStorage.cs                # Storage abstraction + PlayerPrefs implementation
│   ├── SettingsManager.cs                 # Core settings service, boot init & events
│   └── SettingsMenuUI.cs                  # Reusable UI controller with gamepad focus
└── Editor/
    ├── GustavoSimone.SettingsSystem.Editor.asmdef
    └── SettingsSelfChecks.cs              # 10 deterministic verification checks
Assets/
├── Editor/SettingsDemoBuilder.cs          # 1-click demo scene & prefab builder
├── Prefabs/UI/SettingsMenu.prefab         # Ready-to-use settings panel prefab
└── Scenes/SettingsDemo.unity              # Playable interactive demo scene
```

---

## License
Released under the [MIT License](LICENSE).
