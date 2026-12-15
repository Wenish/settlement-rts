# In-game HUD implementation

Status: blocked
Created: 2026-12-15 · Updated: 2026-12-15
Next step: Compare the implemented HUD with the Penpot boards once they are accessible, and address any differences.

## Goal

Implement the in-game Godot HUD according to DD-004, GDD §17.3 and the Penpot designs.

## Acceptance criteria

- [x] HUD presents live simulation data and the requested panels and available controls.
- [x] UI changes gameplay only by submitting simulation commands.
- [x] `dotnet test SettlementRTS.slnx`, client build and Godot headless launch pass.
- [ ] Compare visual design against Penpot boards H01–H17 and Design System.

## Constraints

- Follow DD-003 and DD-004; use Penpot boards H01–H17 and Design System.
- Preserve host-authoritative simulation and fixed-tick ownership.
- Do not overwrite unrelated working-tree changes.

## Context pointers

- `docs/DesignDecisions.md` – DD-003 and DD-004.
- `docs/GameDesignDocument.md` – §17.3.
- `client/scripts/Main.cs` – existing client.
- `.claude/handoffs/2026-12-15-ingame-hud-penpot.md:14` – visual constraints and board list.
- `.claude/handoffs/2026-12-15-pregame-gui-penpot.md:38` – design system summary.
- `client/scripts/Main.cs` – existing HUD, input, and live update integration.
- `src/SettlementRTS.Simulation/SimulationTypes.cs` – live state and entity kinds.

## Work packages

### WP-0 Map HUD designs and integration [x]
Agent: Explore
Files: read-only
Do: Identify the existing designs, data/command interfaces, and integration constraints.
Check: Report source pointers and any inaccessible design assets.
Result: H01–H17 and design-system board exports are not available locally and no Penpot integration is exposed in this session. The design handoffs, DD-003/004 and GDD provide the available guidance; do not claim pixel-accurate fidelity.

### WP-1 Implement HUD [x]
Depends on: WP-0
Agent: task-worker
Files: `client/scripts/Main.cs`, new client HUD scripts and directly required client font assets and license notices, plus this handoff.
Do: Implement the requested live HUD and command integration. Keep the world visible, include all nine DD-004 categories and Q W E R T Y U building hotkeys, live selection info/actions, live economy/military tabs, settlers panel, notifications and clickable minimap. Only expose available game functionality; label unsupported actions or data honestly. Avoid hotkey conflicts and gameplay mutations outside submitted commands. Use accessible design references; source Fraunces and Nunito with their license if feasible. Preserve existing client behavior, clean lifecycle state, and avoid per-frame expensive rebuilds.
Check: Client build and focused checks, including interaction/lifecycle issues where possible.
Result:
- Implemented live edge HUD, nine build categories, Q/W/E/R/T/Y/U placement keys, clickable minimap, selection details/actions, economy/military tabs, settlers and tick-based notices.
- All gameplay actions use existing simulation commands; unsupported chat, distribution, storage and abilities are identified as unavailable.
- Added Fraunces and Nunito font assets with SIL OFL notices; loaded from root-project `res://client/assets/fonts` paths.
- Follow-up: constrained the non-wrapping top bar and fixed-width buttons, sized edge panels for 1152×648 and 1280×720, used settlement-wide resource totals, blocked modal gameplay input, and retained full army counts.
- Restored the original dark `NewPanel` for legacy menus and overlays; parchment styling is limited to the HUD.
- Files: `client/scripts/Main.cs`, `client/assets/fonts/*`, this handoff.
- Verification: solution tests 48/48; client and root builds passed; Godot headless scene launch had no script/resource errors.
- Limitation: Penpot exports remain inaccessible; visual approximation follows written DD/GDD. Confirm revised panel geometry in interactive 1152×648 and 1280×720 matches during WP-2.

### WP-2 Verify and finish [~]
Depends on: WP-1
Agent: inline
Files: handoff and any required integration fixes.
Do: Run required tests, client build and headless launch; resolve failures and checkpoint.
Check: Required commands pass.
Result:
- Solution tests 48/48; client build and Godot editor build and headless launch passed.
- `tests/HudSmoke.gd` passed at 1152×648, 1280×720 and 1920×1080; it starts a match and checks layout, minimap, hotkeys, windows, modal input, placement cancellation and live match time.
- Fixed clipping of the seven-item build menu and restored the placement cancellation notice. Updated player controls documentation.
- Blocked: actual Penpot boards were unavailable, so design fidelity and in-game appearance need visual comparison.

## Decisions

- None.

## Open questions

- Penpot board details and shape assets are inaccessible in this session; compare against the implementation when access is available.
