# Changelog

## [1.0.0] - 2026-12-25

### Changed
- The editor menu moved from `Game Framework/…` to `Tools/Game Framework/…`.

### Removed
- `LogRedirection` (editor). It read a private field of Unity's Console window through reflection. `Log` and `DefaultLogHelper` are now marked with Unity's `[HideInCallstack]` instead, and the core's `GameFrameworkLog` hides its forwarding lines from the debug symbols (`#line hidden`), so a double-click on a log still opens the line that wrote it.

### Added
- `Editor`: custom inspectors for all framework components and the `Tools/Game Framework` menu, ported from Unity Game Framework `Scripts/Editor` (Inspector, Misc) and adapted to this edition.
  - Helper type dropdowns, procedure checkboxes and runtime state (entities, UI groups, object pools, reference pools, …) in the Inspector instead of raw serialized field names.
  - `Tools/Game Framework/Log Scripting Define Symbols`, `Open Folder`, `Scenes in Build Settings` menus. Scripting define symbols use the `NamedBuildTarget` API.
- `Editor/Addressables`: `Tools/Game Framework/Addressables` menu (open Groups window, switch Play Mode Script to *Use Asset Database*, build / clean content, validate addresses) and an Addressables-aware `ResourceComponent` inspector.
- `Tools/Game Framework/Download Core Source` menu: after a confirmation dialog, clones the Game Framework core repository into `External/GameFramework` next to `Assets`. Building that project copies `GameFramework.dll` to `Assets/Plugins`. Nothing is downloaded unless the menu is used.

### Not ported
- The original AssetBundle tools (Resource Editor, Resource Builder, Resource Analyzer, Resource Pack Builder, Resource Sync Tools) are intentionally left out. This edition loads assets through Addressables, so their output can not be read at runtime.

### Fixed
- `GameEntry` clears its component list when Play starts. With Domain Reload disabled, the second Play session used to fail because every component was rejected as "already exist".
- `SoundComponent` no longer calls `FindObjectsByType(FindObjectsSortMode)`, which Unity 6000.6 reports as deprecated.
- `ConfigManager.AddConfig(string, string)` and `DefaultSetting` now parse and format numbers with the invariant culture. Previously `0.5` could be read as `0` (or fail) on devices whose language uses a decimal comma.
- `DefaultSoundAgentHelper.Time` no longer assigns `AudioSource.time` when no clip is set. This removes the "Attempting to set `time` on an audio source..." warning that Unity 6 logged on every `PlaySound`.

## [0.1.0] - 2026-10-08

### Added
- Framework core as `Assets/Plugins/GameFramework.dll`, built from the separate Game Framework C# project.
- Unity Game Framework (components, helpers) in `Assets/Scripts`.
- Addressables-based `ResourceManager`.
