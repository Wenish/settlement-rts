# Platform Support

## Verification Matrix

| Target | Build | Native Runtime | Offline Gameplay | Steam Multiplayer |
|---|---|---|---|---|
| Windows x86_64 | Not tested | Not tested | Not tested | Not implemented / not tested |
| macOS arm64 | Passed, .NET client build | Passed, Godot headless build and project launch | Quick Play available; not tested interactively | Not implemented / not tested |
| macOS x86_64 | Not tested | Not tested | Not tested | Not tested |
| Linux x86_64 | Not tested | Not tested | Not tested | Not tested |

Direct TCP framing and lobby-boundary behavior are covered only by local automated tests; this is
not a cross-platform network runtime result. Steam multiplayer requires a native backend and is
not implemented or tested on any target. Export warnings about missing preset option sections
remain in `export_presets.cfg`. The renderer is Godot compatibility renderer. Native
runtime verification means launching the standalone build, not only creating an export preset.
