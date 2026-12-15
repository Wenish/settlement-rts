# Settlement RTS

Settlement RTS is a 3D economy-driven RTS prototype built with Godot 4.8 and C#.

## Requirements

- Godot 4.8 `.NET/Mono` stable
- .NET SDK 10.0.400
- Windows x86_64, macOS arm64/x86_64, or Linux x86_64

`global.json` pins the .NET SDK and `client/SettlementRTS.Client.csproj` pins
`Godot.NET.Sdk` 4.8.0. Use the Mono/.NET edition of Godot, not the standard build.

## Launch from the editor

1. Open the repository root (the folder containing `project.godot`) in Godot 4.8 .NET.
2. Allow the C# solution to build, then run the project with **F6** or **Run Project/F5**.
   The configured main scene is `client/scenes/Main.tscn`.
3. Select **Play** for the default 64×64, seed 12345 human-versus-Medium-AI
   skirmish, or **Singleplayer** to choose 64×64/96×96, seed, and player-vs-AI,
   local human-vs-human, or AI-vs-AI.

Controls: left click selects, drag selects a group, Shift adds to selection, right click
issues a move/attack command, Shift+right-click or **Attack-move** arms attack-move,
**S** stops selected units, arrow keys move the camera, wheel zooms, and middle mouse
drag pans. WASD also moves the camera when the build menu is closed and nothing is
selected. With the build menu open and nothing selected, **Q W E R T Y U I O** choose
a category and **A S D F G H J** choose a building. **1–9** select control groups;
**Ctrl+1–9** assign them. **F1/F2** open Economy/Military. **Esc** closes a window,
cancels placement, or opens pause.

The bundled macOS editor can be opened directly with:

```bash
tools/godot/Godot_mono.app/Contents/MacOS/Godot --path . --editor
```

For a direct command-line launch, build the root project first. Godot loads its
`SettlementRTS` assembly; building `client/SettlementRTS.Client.csproj` alone does
not update that assembly.

```bash
dotnet build SettlementRTS.csproj --nologo
tools/godot/Godot_mono.app/Contents/MacOS/Godot --path . --windowed
```

See [Getting Started](docs/GettingStarted.md) for scenario limits and CLI commands.

## Build and verify

```bash
dotnet test SettlementRTS.slnx --nologo
dotnet build SettlementRTS.slnx --nologo
dotnet build client/SettlementRTS.Client.csproj --nologo
tools/godot/Godot_mono.app/Contents/MacOS/Godot --headless --editor --path . --build-solutions --quit
tools/godot/Godot_mono.app/Contents/MacOS/Godot --headless --path . --quit-after 2
tools/godot/Godot_mono.app/Contents/MacOS/Godot --headless --path . --script res://tests/HudSmoke.gd
```

The launch command runs the configured scene headlessly for two frames; the smoke test
starts a match and checks the HUD. CI runs .NET
tests and builds on Windows, macOS, and Linux; the Godot headless build/launch runs on
Ubuntu. See the [verification matrix](docs/PlatformSupport.md) for what has actually
been run locally versus CI.

## Desktop export

Install the export templates matching the Godot 4.8 .NET editor, then run the relevant
release export from the repository root:

```bash
tools/godot/Godot_mono.app/Contents/MacOS/Godot --headless --export-release "Windows Desktop" build/SettlementRTS.exe
tools/godot/Godot_mono.app/Contents/MacOS/Godot --headless --export-release "macOS" build/SettlementRTS.zip
tools/godot/Godot_mono.app/Contents/MacOS/Godot --headless --export-release "Linux/X11" build/SettlementRTS.x86_64
```

Export availability and native standalone runtime status are separate; creating a preset
does not verify a native build or runtime. No native Windows or Linux runtime result is
claimed. Steam multiplayer is not implemented; see [Networking](docs/Networking.md).
