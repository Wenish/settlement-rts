# Getting Started

## Quick Play

Use Godot 4.8 .NET (Mono), .NET SDK 10.0.400, and open the repository root containing
`project.godot`. Wait for the solution build, then press **F5** to run the project (main
scene `client/scenes/Main.tscn`) or **F6** to run that scene. **Play** starts a
64×64, seed 12345 human-versus-Medium-AI match.

**Singleplayer** offers 64×64 or 96×96, an integer seed, player-versus-Medium-AI,
local human-versus-human, or AI-versus-AI. These options create offline local simulations;
the menu's network and Steam entries only show integration status.

Controls: left click selects; drag selects a group; Shift+click adds selection; right click
issues movement or attacks; Shift+right-click (or the **Attack-move** action) arms
attack-move; **S** stops units; arrow keys move the camera; mouse wheel zooms;
middle-drag pans. WASD also moves the camera with no selection and the build menu closed.
With no selection and the build menu open, **Q W E R T Y U I O** choose a category
and **A S D F G H J** choose a building. **1–9** select control groups and **Ctrl+1–9**
assign them. **F1/F2** open Economy/Military. **Esc** closes a window, cancels placement,
or pauses.

From a terminal, run from the repository root:

```bash
dotnet test SettlementRTS.slnx --nologo
dotnet build SettlementRTS.slnx --nologo
dotnet build client/SettlementRTS.Client.csproj --nologo
tools/godot/Godot_mono.app/Contents/MacOS/Godot --headless --editor --path . --build-solutions --quit
tools/godot/Godot_mono.app/Contents/MacOS/Godot --headless --path . --quit-after 2
tools/godot/Godot_mono.app/Contents/MacOS/Godot --headless --path . --script res://tests/HudSmoke.gd
```

The bundled executable path above is for macOS. On Windows/Linux use the corresponding
Godot 4.8 .NET editor executable with the same `--headless` arguments.

## Testing Scenarios

- **Offline skirmish:** Quick Play starts human-vs-Medium-AI; setup can start local human-vs-human
  or AI-vs-AI. These are local simulation modes, not networked play.
- **Economy, construction, combat, and AI scenarios:** run `dotnet test
  SettlementRTS.slnx --nologo`. The xUnit suite covers deterministic maps, economy/transport,
  construction, recruitment/combat, AI/match lifecycle, and protocol cases; it is not an
  in-client scenario selector.
- **Local multiplayer:** protocol/session integration is exercised by automated in-process
  host/remote tests; it does not expose a playable multiplayer UI.
- **Direct development transport:** `TcpMatchListener` and `TcpMatchTransport` support
  bounded, version-checked framed TCP messages. There is no UI-to-session game connection.
- **Steam:** App ID 480 is only the default metadata value in the lobby boundary. No native
  Steam SDK/backend, Steam lobby UI, authenticated identity adapter, or playable Steam
  multiplayer exists. No credentials or Steam client are needed for offline skirmish.
