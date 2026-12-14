# Complete Initial Vertical Slice

Status: done
Created: 2026-12-14 · Updated: 2026-12-14
Next step: Complete; awaiting orchestrator commit.

## Goal

Implement the complete initial playable vertical slice described in the attached initial-project prompt, not merely a new feature or planning document. Preserve the existing pure C# simulation/client separation and do not implement out-of-scope long-term systems.

## Acceptance criteria

- [ ] Quick Play launches a complete playable 3D skirmish.
- [ ] Main menu, match configuration, HUD, minimap, pause/result flows, and testing scenarios are available.
- [ ] RTS selection and military commands work with 20 Hz authoritative simulation state.
- [ ] Construction, population/workforce, carriers, resources, production chains, territory, recruitment, combat, victory, and medium AI are functional.
- [ ] Host-authoritative local multiplayer and a versioned snapshot protocol are implemented.
- [ ] Steam integration boundary and lobby/protocol implementation are present or explicitly blocked by credentials/native dependencies.
- [ ] Automated tests cover the required simulation and protocol flows.
- [ ] Solution, client, and Godot headless builds pass.
- [ ] Windows, macOS, and Linux CI/export configuration exists with honest verification matrices.
- [ ] Unused scaffold folders and `.gitkeep` files are removed.
- [ ] Every finished package is committed and pushed to the current branch.

## Constraints

- Pure simulation must not reference Godot.
- Fixed tick rate is 20 Hz.
- All gameplay mutations go through `IGameCommand` and `GameSimulation`.
- Player identity is host/session-derived in multiplayer.
- Seeded RNG, explicit protocol encoding, and platform-independent paths.
- Cross-platform desktop targets are Windows x86_64, macOS arm64/x86_64, Linux x86_64.
- No save/load, campaigns, complete weapon chains, extra factions, or other explicitly out-of-scope systems.

## Context pointers

- `docs/GameDesignDocument.md` – authoritative long-term design; read only relevant section headings/ranges.
- `src/SettlementRTS.Simulation/GameSimulation.cs` – authoritative fixed-tick state and current systems.
- `src/SettlementRTS.Simulation/Commands.cs` – command API.
- `src/SettlementRTS.Simulation/NetworkProtocol.cs` – versioned snapshot encoding.
- `client/scripts/Main.cs` – presentation-only placeholder client.
- `tests/SettlementRTS.Tests/SimulationTests.cs` – existing test baseline.
- `Pasted text #1.txt` – complete initial implementation prompt, attached read-only.

## Work packages

### WP-0 Repository and requirements inventory [x]
Agent: Explore
Files: repository tree, GDD headings, existing implementation and project files
Do: Map existing implementation gaps against the 38-section initial prompt; identify exact files and verification commands.
Check: Inventory in Result plus no full GDD read.
Result:
### WP-0 Result
- Implementation currently covers entities, fixed tick, basic commands, resources, one production recipe, combat, transport shell, protocol snapshots, and a prototype 3D scene.
- Missing: complete population/workforce model, team model, all building/unit definitions, reservation-safe logistics, grid A*, AI economy loop, match configuration/UI, Steam/lobby/direct transport, test scenarios, and platform exports/runtime verification.
- Blockers: no existing active handoff; attached prompt snapshot is outside repository; use prompt requirements already preserved in this handoff.
- Next: implement the simulation model and command validation as WP-1.

### WP-1 Complete simulation data model and command validation [x]
Depends on: WP-0
Agent: task-worker
Files: `src/SettlementRTS.Simulation/**`, `tests/SettlementRTS.Tests/**`
Do: Complete stable entity definitions, player/team model, workforce/population, resources, construction, building recipes, territory, combat, victory, and invalid-command validation.
Check: focused xUnit tests and `dotnet test SettlementRTS.slnx --nologo`
Result:
- Added data-driven definitions for documented buildings, recipes, and units; added professions, team membership, population counts, and player inventories.
- Added validated commands for construction, workforce, production settings, recruitment, and unit orders; invalid selections/commands are rejected before mutation.
- Files: `src/SettlementRTS.Simulation/{BuildingDefinitions,UnitDefinitions,SimulationTypes,Commands,GameSimulation}.cs`; `tests/SettlementRTS.Tests/SimulationTests.cs`.
- Verification: `dotnet test SettlementRTS.slnx --nologo -v q` — passed, 22 tests.
- Leftovers: later WPs own full economy/logistics lifecycle, navigation, AI, and protocol extensions.

### WP-2 Logistics, production, and construction lifecycle [x]
Depends on: WP-1
Agent: task-worker
Files: `src/SettlementRTS.Simulation/**`, `tests/SettlementRTS.Tests/**`
Do: Implement reservation-safe transport jobs, physical inventories, production recipes, assigned workers, carrier lifecycle, construction material delivery, and building completion.
Check: economic chain integration test plus transport/conservation tests.
Result:
- Added command-driven transport jobs with outgoing/incoming reservations, carrier assignment, safe endpoint reassignment, cancellation, and cargo recovery.
- Construction now reserves and delivers materials, reports missing goods, requires an assigned builder, and completes as the exact requested building kind.
- Production consumes data-driven recipe inputs atomically; worker assignments and population accounting remain simulation-controlled.
- Added transport conservation/invalidation, wood/stone/sawmill chain, construction delivery/completion, and missing-material tests.
- Files: `src/SettlementRTS.Simulation/{Commands,GameSimulation,SimulationTypes,TransportJob}.cs`; `tests/SettlementRTS.Tests/SimulationTests.cs`.
- Verification: `dotnet test SettlementRTS.slnx --nologo -v q` — passed, 26 tests.
- Leftovers: WP-1 `UnitDefinitions.cs` remains untracked; untouched by WP-2.

### WP-3 Navigation and military systems [x]
Depends on: WP-1
Agent: task-worker
Files: `src/SettlementRTS.Simulation/**`, `tests/SettlementRTS.Tests/**`
Do: Implement grid navigation A*, movement scheduling, collision avoidance, swordsman/archer recruitment and combat timing.
Check: movement, narrow-passage, combat, death, and cooldown tests.
Result:
- Added deterministic grid A*, smoothed paths, reachable-cell queries, dynamic obstacle invalidation, and an eight-request-per-tick path budget.
- Added local unit collision avoidance, swordsman/archer recruitment placement, attack-move target acquisition, cooldowns, unit death cleanup, and definition-based building health/damage.
- Movement, attack, and stop orders now replace conflicting states; attack target selection is stable and explicit attacks remain targeted.
- Tests cover unreachable/happy paths, obstacle changes, narrow passage, shared-destination collision, path budget, recruitment, cooldown/death, building damage, and attack interruptions.
- Files: `src/SettlementRTS.Simulation/{GameSimulation,GridNavigation,SimulationTypes}.cs`; `tests/SettlementRTS.Tests/SimulationTests.cs`.
- Verification: `dotnet test SettlementRTS.slnx --nologo` — passed, 34 tests.
- Leftovers: none for WP-3.

### WP-4 Medium AI and match lifecycle [x]
Depends on: WP-2, WP-3
Agent: task-worker
Files: `src/SettlementRTS.Simulation/**`, `tests/SettlementRTS.Tests/**`
Do: Implement complete Medium AI economy/military decisions and human/AI match initialization, defeat, winner, and restart flows.
Check: match-to-victory test and AI loop test.
Result:
- Added command-driven Medium AI economy, workforce, production/logistics, expansion, defense, recruitment, and coordinated attacks.
- Added seeded human-v-human, human-v-AI, and AI-v-AI match setup, starting assets, restart, team victory/defeat, immutable result records, and replay-from-configuration.
- Added AI-loop, team victory, match-to-victory, initialization, restart, and replay tests.
- Files: `src/SettlementRTS.Simulation/{GameSimulation,MatchFactory,MediumAi,SimulationTypes}.cs`; `tests/SettlementRTS.Tests/SimulationTests.cs`.
- Verification: `DOTNET_CLI_UI_LANGUAGE=en dotnet test SettlementRTS.slnx --nologo -v q` — passed, 35 tests.
- Leftovers: no WP-4 blockers; result replay reconstructs the seeded match setup (not a command-history playback).

### WP-5 Protocol and local multiplayer [x]
Depends on: WP-1
Agent: task-worker
Files: `src/SettlementRTS.Simulation/**`, `tests/SettlementRTS.Tests/**`
Do: Extend explicit protocol and snapshot support, command replication, host authorization, invalid/outdated message handling, disconnect handling, and in-process host/remote tests.
Check: protocol compatibility and local transport integration tests.
Result:
- Bumped explicit little-endian snapshot/command framing to protocol v2; added bounded decoding, validation, truncation/trailing-data rejection, and a stable compatibility fixture.
- Added round-trip coverage for every `IGameCommand`, complete snapshot fields, malformed packets, host authorization, stale messages, and disconnects.
- Added host/remote sessions over in-process transport; host-assigned player identity gates command submission.
- Files: `src/SettlementRTS.Simulation/{NetworkProtocol,LocalTransport,LocalMultiplayerSession}.cs`; `tests/SettlementRTS.Tests/ProtocolTests.cs`.
- Verification: `DOTNET_CLI_UI_LANGUAGE=en dotnet test SettlementRTS.slnx --nologo -v q` — passed, 42 tests.
- Leftovers: transport remains in-process only; no external network transport is included in WP-5.

### WP-6 Godot main menu and skirmish UI [x]
Depends on: WP-4, WP-5
Agent: task-worker
Files: `client/**`, `project.godot`, `SettlementRTS.csproj`
Do: Add main menu, Quick Play, match configuration, RTS HUD, selection panel, construction menu, minimap, pause/results, settings, and testing scenario launchers. Direct-connect controls may be presentation-only until WP-8 provides the transport.
Check: Godot headless launch/build and scene references.
Result:
- Added in-client main menu, Quick Play, skirmish options, settings, and explicit unavailable direct/Steam controls.
- Added command-submitting skirmish HUD: resources/match info, construction placement, selection/actions, military orders, pause/results, and clickable minimap.
- Files: `client/scripts/Main.cs`; existing `client/scenes/Main.tscn` remains the menu-entry controller scene.
- Verification: client build succeeded; 42 solution tests passed; headless Godot editor build and menu launch succeeded without script/scene errors.
- Leftovers: Godot editor reports missing export preset option sections from existing `export_presets.cfg`; export setup belongs to WP-9.

### WP-7 3D map, camera, and presentation synchronization [x]
Depends on: WP-3, WP-4
Agent: task-worker
Files: `client/**`, `src/SettlementRTS.Simulation/**`
Do: Add reproducible test map, orthographic camera controls, entity visuals, selection/commands, health bars, markers, territory visualization, minimap, and debug overlay.
Check: headless scene launch and C# client build.
Result:
- Added seed-reproducible obstacle terrain with a narrow central pass, open starts, and the existing trees, stone deposits, and two-player setup; added a regression test for reachability and deterministic layout.
- Improved 3D grass/obstacle/entity presentation, selection rings/box, health bars, carrier cargo, territory-colored minimap, and immediate movement/attack markers.
- Added bounded WASD/arrows/edge/middle-drag/wheel/minimap/focus camera controls, right-click commands, keyboard military orders, and fixed-tick visual interpolation.
- Files: `client/scripts/Main.cs`, `src/SettlementRTS.Simulation/GameSimulation.cs`, `tests/SettlementRTS.Tests/SimulationTests.cs`.
- Verification: 43 solution tests passed; client build passed; Godot headless build and scene launch passed.
- Leftovers: Godot reports pre-existing missing export-preset option sections; remote snapshots are not yet delivered to this client.

### WP-8 Steam and direct transport integration boundaries [x]
Agent: task-worker
Files: `src/SettlementRTS.Simulation/**`, `client/**`, docs
Do: Implement available direct/Steam integration boundaries with offline fallback, lobby metadata, App ID 480, protocol version filtering, and honest verification status.
Check: build/test; Steam functionality marked not tested where credentials/native dependencies are unavailable.
Result:
- Added length/version-bounded TCP transport/listener and loopback tests for framed delivery, protocol rejection, and disconnect.
- Added isolated Steam lobby contracts for discovery/create/join/leave/ready/start/friend invitations/invite acceptance; metadata filters App ID (default 480), protocol, and capacity; offline backend requires no Steam SDK.
- Updated client network status, Networking/Getting Started/Platform docs and verification matrix; native Steam multiplayer remains unimplemented/unverified.
- Files: `src/SettlementRTS.Simulation/TcpMatchTransport.cs`, `src/SettlementRTS.Platform.Steam/**`, client project/status, networking docs, transport/lobby tests.
- Verification: 48 solution tests passed; client build and Godot headless build/launch passed. Godot reports existing missing export-preset option sections.
- Blockers/leftovers: native Steam SDK adapter and client-to-network-session UI wiring are not implemented; direct TCP is a transport boundary, not playable multiplayer.
- Next step: WP-9 documentation cleanup, platform/export verification, and release checks.

### WP-9 Documentation, cleanup, verification, and release checks [x]
Depends on: all implementation WPs
Agent: task-worker
Files: README, CLAUDE, docs, CI, export presets, unused scaffold files
Do: Remove unused `.gitkeep`/empty directories, add exact platform/scenario instructions, update verification matrices, run verify, export checks, and commit/push each completed package.
Check: verify green; git status clean after logical package commits.
Result:
- Updated README, GettingStarted, PlatformSupport, Networking, Architecture, and CLAUDE with launch, controls, scenarios, build commands, Steam limits, and an honest platform matrix.
- Fixed all three export-preset option sections; Godot headless editor/build reports no preset-key errors.
- Removed 11 unused `.gitkeep` files and the now-empty scaffold directories.
- CI now runs tests plus solution/client builds on Windows, macOS, and Linux; Godot headless build/launch is configured on Ubuntu.
- Verification: 48/48 tests pass; solution and client builds pass with zero warnings; Godot 4.8 Mono headless build and two-frame launch pass; `git diff --check` passes.
- Left unverified: native standalone exports/runtimes and Steam multiplayer; CI jobs are configured but have not run here. No commit/push by this worker; orchestrator commits after verification.

## Decisions

- 2026-12-14: Host-authoritative fixed-tick architecture remains the provisional synchronization model.
- 2026-12-14: Godot remains presentation-only; no gameplay mutation in visual nodes.
- 2026-12-14: No Steam-specific dependency is added unless native/managed compatibility is established locally.

## Open questions

- None required to begin implementation. Steam credentials/App ID 480 or project-specific App ID determine real Steam verification.
