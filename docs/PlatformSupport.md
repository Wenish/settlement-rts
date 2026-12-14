# Platform Support

## Supported targets and commands

The project targets Windows x86_64, macOS arm64/x86_64, and Linux x86_64. Build from the
repository root with .NET SDK 10.0.400:

```bash
dotnet test SettlementRTS.slnx --nologo
dotnet build SettlementRTS.slnx --nologo
dotnet build client/SettlementRTS.Client.csproj --nologo
```

With Godot 4.8 .NET/Mono installed, use its platform-native executable to run
`--headless --editor --path . --build-solutions --quit` and
`--headless --path . --quit-after 2`. The latter launches the configured main scene for
two frames. Native release exports require matching Godot export templates; the presets
are named `Windows Desktop`, `macOS`, and `Linux/X11`.

## Verification Matrix

| Target | .NET tests/build in CI | Godot headless build/launch | Native standalone runtime | Steam multiplayer |
|---|---|---|---|---|
| Windows x86_64 | Configured in CI; result per workflow run | Not configured in CI | Not tested | Not implemented |
| macOS arm64 | Configured in CI; result per workflow run | Not configured in CI | Not tested interactively | Not implemented |
| macOS x86_64 | Configured in CI; result per workflow run | Not configured in CI | Not tested | Not implemented |
| Linux x86_64 | Configured in CI; result per workflow run | Configured on Ubuntu CI | Not tested | Not implemented |

Local verification on the development machine: macOS arm64, Godot 4.8 Mono headless editor
build and project launch are the available checks; the app has not been interactively tested.
CI coverage is configuration, not a claim that every target has already passed. Direct TCP
and lobby-boundary behavior have automated local tests only. There is no native Steam
multiplayer implementation or verification. Native runtime means launching an exported
standalone build, not just running the editor or creating a preset.
