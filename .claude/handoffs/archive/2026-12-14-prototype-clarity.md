# Prototype Visual Clarity and Building

Status: done
Created: 2026-12-14 · Updated: 2026-12-14
Next step: User can review the new placement and construction feedback in-game.

## Goal

Make the prototype easier to read during playtesting and ensure the player can place buildings while testing. The exact visual treatment and the reason building currently fails are not yet known.

## Acceptance criteria

- [ ] Important prototype elements and current interaction state are visually distinguishable.
- [ ] The player can enter building mode, see whether a placement is valid, and place a building during testing.
- [ ] Relevant tests and the client build pass.

## Constraints

- Keep gameplay state changes in the authoritative simulation; the client only submits commands.
- Keep rendering independent from the 20 Hz simulation.
- Avoid changing unrelated prototype behavior.

## Context pointers

- `client/scenes/Main.tscn` and `client/scripts/Main.cs` – main scene and presentation/input entry points.
- `src/SettlementRTS.Simulation` – authoritative building rules and command handling, if the issue is simulation-side.
- `tests/SettlementRTS.Tests` – existing simulation and client-facing behavior coverage.

## Work packages

### WP-1 Trace visuals and building flow [x]
Agent: inline
Files: client presentation/building input, related simulation command flow
Do: Identify the rendering and building interaction path, reproduce or localize why building is unavailable, and propose the smallest coherent improvement without assuming a visual style.
Check: Inspect existing tests and identify the focused validation needed.
Result: Main.cs renders every building as the same fixed-size box and has no placement preview. Construction sites are selectable but excluded from the HUD's workforce assignment actions, so the player cannot assign the Builder profession required to finish them. `SetWorkforceAssignmentCommand` already supports assigning a free settler to a construction site.

### WP-2 Improve clarity and restore building test flow [x]
Depends on: WP-1
Agent: inline
Files: `client/scripts/Main.cs`, `docs/DesignDecisions.md`, `docs/GameDesignDocument.md`
Do: Add distinct footprint-aware building visuals, a valid/invalid placement preview, and construction-site worker assignment/status in the HUD. Record the user's direction to improve prototype readability in the design docs.
Check: Client build and focused simulation tests.
Result: Added footprint-sized buildings with category roof colors, a green/red placement preview snapped to tiles, and construction-site builder assignment/status. Verification: 48 simulation tests passed; client build succeeded with 0 warnings/errors; Godot headless launch reported no errors. Visual appearance still needs in-game review.

## Decisions

## Open questions

- Is there a preferred visual style? If not, default to clearer shapes, colors, and interaction feedback that fit the existing prototype.
