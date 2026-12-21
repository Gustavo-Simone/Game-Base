# Changelog

## 1.0.0 - 2026-12-21
- Extracted and decoupled from *Jetlancer Survival* into a standalone Unity Package Manager (UPM) module (`com.gustavosimone.settingssystem`).
- Added `ISettingsStorage` strategy interface with default `PlayerPrefsSettingsStorage` and in-memory test double support.
- Added `SettingsManager` with `BeforeSceneLoad` auto-apply, Master/Music/SFX volume, Graphic Quality presets, Fullscreen/Windowed mode, Resolution selection, VSync, Target Frame Rate, Reset-to-Defaults, and reactive C# events.
- Added `SettingsMenuUI` with zero-boilerplate Inspector wiring, gamepad/keyboard focus, optional localization resolver hook, and interactive demo scene.
- Added deterministic `SettingsSelfChecks` validation suite.
