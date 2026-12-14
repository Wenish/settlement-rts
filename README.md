# Settlement RTS

Settlement RTS is a 3D economy-driven RTS prototype built with Godot 4.8 and C#.

## Requirements

- Godot 4.8 `.NET/Mono` stable
- .NET SDK 10.0.400
- Windows x86_64, macOS arm64/x86_64, or Linux x86_64

The repository pins the SDK in `global.json` and the Godot SDK package in `client/SettlementRTS.Client.csproj`.

## Open and Run

1. Open the repository root in Godot 4.8 .NET.
2. Build the C# solution.
3. Press Play. The main scene starts the playable Quick Play simulation.

Run the engine locally from this repository:

```bash
tools/godot/Godot_mono.app/Contents/MacOS/Godot --path . --editor
```

## Tests

```bash
dotnet test SettlementRTS.slnx --nologo
dotnet build client/SettlementRTS.Client.csproj --nologo
```

## Export

Use the predefined Windows, macOS, and Linux presets in `export_presets.cfg`.

```bash
tools/godot/Godot_mono.app/Contents/MacOS/Godot --headless --export-release "Windows Desktop" build/SettlementRTS.exe
tools/godot/Godot_mono.app/Contents/MacOS/Godot --headless --export-release "macOS" build/SettlementRTS.zip
tools/godot/Godot_mono.app/Contents/MacOS/Godot --headless --export-release "Linux/X11" build/SettlementRTS.x86_64
```

Native export templates must be installed for the matching editor platform and architecture.
