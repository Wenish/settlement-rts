---
name: godot-client
description: Work on the Godot 4 C# presentation layer in client/, such as scenes, camera, selection, HUD, input, unit/building visuals, animation, interpolation, command feedback markers, and debug overlays. Use when the task touches client/scenes, client/scripts, assets, or anything the player sees or clicks.
---

# Godot client workflow

## Rules

- The client **never changes game state**. Input becomes an `IGameCommand` and is submitted to the
  simulation or transport. Visuals read snapshots or the sim state.
- Show local feedback right away (move marker, selection ring, sound) within one frame.
  Don't wait for the command to be confirmed (GDD §9.12, §19.9). Keep "feedback shown" and
  "command executed" separate.
- Rendering and camera run per frame (`_Process`), the sim at 20 Hz. Interpolate positions
  between snapshots. Never tie camera or input to the tick (§15.3).
- Animation follows sim state, never the other way round (§9.7). No gameplay timing in AnimationPlayer.
- Scale: plan for thousands of units (§19.11). Prefer MultiMeshInstance3D or pooled nodes
  over one full scene tree per unit. Don't give every entity its own `_Process`.

## Where things are

- Main scene: `client/scenes/Main.tscn`, logic: `client/scripts/Main.cs`.
- Run `grep -n "func\|void \|class " client/scripts/*.cs` to find entry points before reading.

## Editing scenes

- Prefer building nodes in C# or small `.tscn` files. When editing `.tscn` text, keep the
  `[ext_resource]` ids and `uid://` values consistent. Never invent `uid://` strings. Let Godot
  create them on the headless build.
- New C# scripts get a `.uid` sidecar from Godot. Don't write it by hand.

## Verify

```bash
dotnet build client/SettlementRTS.Client.csproj --nologo -v q -clp:ErrorsOnly 2>&1 | tail -20
tools/godot/Godot_mono.app/Contents/MacOS/Godot --headless --build-solutions --quit 2>&1 | grep -iE "error|warn" | head -20
```

Visual behaviour can't be checked headless. List what the user should look at in-game
(the steps to see the change) in the final report.
