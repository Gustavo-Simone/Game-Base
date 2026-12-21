# Unity Game Base (Settings, Pause & TimeScale)

[![Unity 6](https://img.shields.io/badge/Unity-6000.6+-black.svg?style=flat&logo=unity)](https://unity.com/)
[![C#](https://img.shields.io/badge/C%23-SOLID_%26_UPM-blue.svg)](https://docs.microsoft.com/dotnet/csharp/)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

A **drop-in Unity 6 foundation package** (extracted and generalized from *Jetlancer Survival*) uniting the three core infrastructure systems every game needs: **Game Settings** (Audio, Graphics, Display, Persistence), **Reference-Counted Multi-Source Pause**, and **Curve-Driven TimeScale / Bullet-Time**.

<p align="center">
  <img src="Docs/Images/gamebase-demo.gif" alt="Unity Game Base live 3D TimeScale, Pause, and Settings demo" width="760">
  <br/><em>Play Mode demo: 3D kinetic rig running at 1.00x -> Bullet-Time (0.25x) -> 2x Speed -> Pause Menu (0.00x) -> Settings Menu -> Resume.</em>
</p>

| Bullet-Time & TimeScale HUD | Pause Menu Overlay (`0.00x`) | Integrated Settings Menu |
| :---: | :---: | :---: |
| ![TimeScale HUD](Docs/Images/gameplay-timescale.png) | ![Pause Menu](Docs/Images/pause-menu.png) | ![Settings Menu](Docs/Images/settings-menu.png) |

---

## Core Modules

### 1. Settings System (`SettingsManager`, `ISettingsStorage`, `SettingsMenuUI`)
- **`BeforeSceneLoad` Auto-Boot**: Automatically applies saved Quality Level, VSync, Target FPS, Master Volume, and Display Resolution before the first scene loads.
- **Pluggable Storage (`ISettingsStorage`)**: Uses `PlayerPrefsSettingsStorage` by default; swap in JSON, Cloud Save, or an in-memory test double.
- **Decoupled Events & Localization Hook**: Exposes typed C# events (`OnMusicVolumeChanged`, `OnSFXVolumeChanged`, `OnGraphicQualityChanged`, etc.) and `SettingsMenuUI.LocalizationResolver` so it integrates cleanly with [`Sound-System`](https://github.com/Gustavo-Simone/Sound-System) and [`Localization`](https://github.com/Gustavo-Simone/Localization) with zero hard dependencies.

### 2. Multi-Source Pause System (`PauseSystem`)
- **Reference-Counted Pause Locks**: Independent systems (dialogues, cutscenes, upgrade drafts) call `PauseSystem.Instance.RequestPause(this, true/false)`. Closing one modal never prematurely unpauses another.
- **TimeScale Preservation**: Caches `Time.timeScale` on pause (even mid-slow-motion!) and restores it seamlessly on resume.
- **Menu Flow**: Handles `Esc` toggling and Pause Menu <-> Settings Menu navigation with gamepad/keyboard focus restoration.

### 3. TimeScale & Bullet-Time (`TimeManager`, `GameTimeTracker`, `TimeEventTrigger`)
- **Physics-Synced Scaling**: Automatically updates `Time.fixedDeltaTime = 0.02f * Time.timeScale` to keep physics smooth at any speed.
- **`AnimationCurve` Time Events**: Run dramatic **Bullet-Time** (`TriggerBulletTime`) or crisp **Impact Hit-Stop** (`TriggerHitStop`) curves on unscaled time that automatically suspend if the player pauses mid-effect.
- **Scaled Run Timer**: `GameTimeTracker` tracks formatted gameplay time (`MM:SS.t`), freezing on pause and slowing during bullet-time.

---

## Architecture Overview

```mermaid
flowchart TD
    subgraph UI Layer
        PM[Pause Overlay & Buttons]
        SMUI[SettingsMenuUI<br/>Audio / Graphics / Display]
    end

    subgraph Core Foundation
        PS[PauseSystem<br/>Manual Pause + Multi-Source Locks]
        TM[TimeManager<br/>TimeScale + FixedDelta Sync + Curves]
        GT[GameTimeTracker<br/>Scaled Clock]
        SM[SettingsManager<br/>BeforeSceneLoad + Events]
        ST[ISettingsStorage<br/>PlayerPrefs / JSON / Mock]
    end

    PM --> PS
    SMUI --> SM
    SMUI -.->|OnClosed| PS
    PS -->|Cache & Freeze / Restore| TM
    TM -.->|Time.deltaTime| GT
    SM --> ST
```

---

## Quick Start & Integration

### 1. Run the Playable Demo
1. Open the project in **Unity 6** (`6000.6+`).
2. Open [`Assets/Scenes/GameBaseDemo.unity`](Assets/Scenes/GameBaseDemo.unity) (or rebuild via **Tools > Game Base > Build Playable Demo Scene**).
3. Press **Play** to test **Bullet-Time (`0.25x`)**, **Hit-Stop**, **2x Speed**, **Modal Pause Locks**, **Pause Menu (`Esc`)**, and **Settings Menu**.
4. Run **Tools > Game Base > Run Self Checks** to execute all **15 deterministic verification checks**.

### 2. In Code
```csharp
using GameBase;

// Trigger curve-driven slow-motion or hit-stop:
TimeManager.Instance.TriggerBulletTime(duration: 1.5f, slowScale: 0.25f);
TimeManager.Instance.TriggerHitStop(duration: 0.15f, minScale: 0.05f);

// Stack an independent pause lock (e.g., while an upgrade modal is open):
PauseSystem.Instance.RequestPause(this, true);
PauseSystem.Instance.RequestPause(this, false);

// Hook Settings into Sound-System & Localization with zero tight coupling:
SettingsManager.OnMusicVolumeChanged += v => AudioManager.Instance?.SetMusicVolume(v);
SettingsManager.OnSFXVolumeChanged += v => AudioManager.Instance?.SetSFXVolume(v);
SettingsMenuUI.LocalizationResolver = (key, fallback) => Loc.T(key, fallback);
```

### 3. Install via Unity Package Manager
In Unity **Window > Package Manager > + > Add package from git URL...**:
```text
https://github.com/Gustavo-Simone/Game-Base.git?path=Packages/GameBase
```

---

## Project Structure

```text
Packages/GameBase/
├── package.json                           # UPM manifest (com.gustavosimone.gamebase)
├── CHANGELOG.md
├── Scripts/
│   ├── GustavoSimone.GameBase.asmdef
│   ├── ISettingsStorage.cs                # Persistence abstraction + PlayerPrefs impl
│   ├── SettingsManager.cs                 # Settings service, boot init & C# events
│   ├── SettingsMenuUI.cs                  # Reusable Settings menu controller
│   ├── PauseSystem.cs                     # Multi-source pause stack & menu navigation
│   ├── TimeManager.cs                     # Physics-synced TimeScale & AnimationCurve events
│   ├── GameTimeTracker.cs                 # Scaled gameplay timer
│   └── TimeEventTrigger.cs                # Designer UnityEvent time-curve trigger
└── Editor/
    ├── GustavoSimone.GameBase.Editor.asmdef
    └── GameBaseSelfChecks.cs              # 15 deterministic self-checks
Assets/
├── Editor/GameBaseDemoBuilder.cs          # 1-click demo scene & prefab builder
├── Prefabs/UI/
│   ├── PauseOverlay.prefab                # Reusable Pause + Settings overlay prefab
│   └── SettingsMenu.prefab                # Standalone Settings panel prefab
├── Scenes/GameBaseDemo.unity              # Playable 3D kinetic sandbox scene
└── Scripts/Demo/GameBaseDemoSceneController.cs
```

---

## License
Released under the [MIT License](LICENSE).
