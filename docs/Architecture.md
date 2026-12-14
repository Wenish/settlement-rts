# Architecture

The implementation separates an authoritative C# simulation from the Godot presentation layer.

## Projects

- `src/SettlementRTS.Simulation`: pure C# fixed-tick simulation, entities, commands, production, combat, navigation state, territory, snapshots, and local transport.
- `client`: 3D Godot scene, camera, visual synchronization, selection, and HUD.
- `tests/SettlementRTS.Tests`: automated simulation and protocol tests.

## Tick Order

1. Movement
2. Construction
3. Production
4. Combat
5. Transport
6. Victory evaluation

All gameplay mutations use `IGameCommand`. The UI may only translate player input into commands.

## Synchronization

The initial network model is host-authoritative. Hosts execute validated commands and broadcast compact full snapshots containing stable entity identifiers. Clients apply snapshots and interpolate visual movement.

## Build and run boundaries

`dotnet build SettlementRTS.slnx` builds the pure simulation, platform-boundary project,
client, and tests; `dotnet test SettlementRTS.slnx` runs the automated test suite.
Godot's `--headless --editor --path . --build-solutions --quit` builds the C# project
through the editor, and `--headless --path . --quit-after 2` smoke-launches the configured
scene. Neither command exports a standalone native game. Windows/macOS/Linux export
presets require matching Godot export templates. Steam contracts are isolated from the
simulation and remain offline abstractions until a native adapter is supplied.
