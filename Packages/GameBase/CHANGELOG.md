# Changelog

## 1.0.0 - 2026-12-21
- Unified **Settings**, **Pause**, and **TimeScale** core systems from *Jetlancer Survival* into a standalone Unity 6 UPM package (`com.gustavosimone.gamebase`).
- **Settings**: `SettingsManager` (`BeforeSceneLoad` boot, Audio/Graphics/Display/VSync/FPS/Reset, reactive C# events), `ISettingsStorage` abstraction, and `SettingsMenuUI` with optional localization resolver hook.
- **Pause**: Reference-counted multi-source `PauseSystem` (`RequestPause(source, bool)` + manual Pause/Settings navigation + pre-pause `Time.timeScale` caching/restoration).
- **TimeScale**: `TimeManager` (`fixedDeltaTime` physics sync + `AnimationCurve` Bullet-Time & Hit-Stop events that cleanly wait across pauses), `GameTimeTracker`, and `TimeEventTrigger`.
- Added 15 deterministic self-checks (`GameBaseSelfChecks`) and a playable 3D kinetic demo scene (`GameBaseDemo.unity`).
