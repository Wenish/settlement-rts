# Cute, readable 3D world

Status: done
Created: 2026-12-14 · Updated: 2026-12-14
Next step: None.

## Goal

Replace the prototype world's visuals with a cohesive, cute low-poly 3D style while making gameplay elements immediately readable.

## Acceptance criteria

- [x] Buildings, units, trees, stones, and terrain have a cohesive, clean, cute low-poly appearance.
- [x] Territory boundary posts are visible and ownership and other gameplay information remain readable.
- [x] Record the user's visual direction in the design documentation.
- [x] Verify tests, client build and Godot headless build; inspect the running scene visually if possible.

## Constraints

- Presentation-only changes must not modify authoritative simulation state or gameplay rules.
- Preserve existing input, feedback, and information conveyed by the visuals.
- Keep rendering scalable and use existing project patterns.

## Context pointers

- `client/scripts/Main.cs` – prototype client and world rendering.
- `docs/DesignDecisions.md` and GDD §16 – visual direction.
- GDD §7.4 – territory visualization.

## Work packages

### WP-1 Visual direction [x]
Agent: inline
Files: `docs/DesignDecisions.md`, relevant GDD or detail specification.
Do: Record the user-approved cute low-poly visual direction and readability requirement.
Check: Documentation consistency.
Result:
- Recorded DD-002 in `docs/DesignDecisions.md` and GDD §7.4 and §16.1.

### WP-2 World visuals [x]
Agent: task-worker
Files: client rendering files as discovered by worker.
Do: Implement the user's visual overhaul across terrain, environment, buildings, units and territory boundaries without changing gameplay. Preserve readability and existing interactions.
Check: Client build and relevant visual checks.
Result:
- Added non-overlapping terrain accents, HQ-centered initial camera framing, and ground beyond map edges.
- Added map-edge territory posts and dual-color pennants on shared borders; expanded silhouettes for buildings and combat units.
- Files: `client/scripts/Main.cs`.
- Client build: passed (0 warnings/errors); Godot headless launch: passed.
- Interactive rendered screenshot unavailable; simulation/gameplay unchanged.

### WP-3 Integration and verification [x]
Agent: inline
Files: handoff and any integration fixes.
Do: Inspect the result, run required verification, check visually if feasible, and record outstanding limitations.
Check: Full verify workflow and visual inspection where available.
Result:
- Fixed camera edge scrolling when the mouse is outside the viewport; improved initial zoom and map-edge contrast.
- Solution tests: 48 passed. Client build and Godot headless editor build passed.
- Inspected a rendered Quick Play capture: starting headquarters, units and territory posts are visible.
- Construction placement and contested borders were not interactively exercised.

## Decisions

- 2026-12-14: The 3D prototype should be cute, clean, low-poly and immediately readable, including visible territory boundary posts.

## Open questions

- None.
