# UI screen documentation in the repo

Status: done
Created: 2026-12-15 · Updated: 2026-12-15
Next step: None. Keep docs/design/ui in sync when Penpot screens change.

## Goal

Document every designed screen in the repo (images + written spec) so other sessions and agents
can implement the UI without access to Penpot.

## Acceptance criteria

- [x] PNG of every board in `docs/design/ui/screens/` (design system, icon set, 12 pre-game, 17 in-game)
- [x] `docs/design/UserInterface.md`: index, design tokens (colours, fonts, sizes), components, layout rules, DD references
- [x] `docs/design/ui/PreGameScreens.md` and `docs/design/ui/InGameHud.md`: per screen purpose, elements, states, hotkeys, image link
- [x] GDD §24 links the UI docs

## Constraints

- Written for agents/devs implementing in Godot; English like other technical docs? GDD and DD are German; UI copy stays English.
- DD-003..DD-006. No AI-looking characters in UI copy examples.

## Work packages

### WP-1 Export PNGs [x]
Agent: general-purpose (has Penpot MCP); keeps images out of the main context.
Result: 31 PNGs (max side 1600 px, 7.2 MB) in docs/design/ui/screens/.

### WP-2 Write docs [x]
Agent: inline
Result: docs/design/UserInterface.md, docs/design/ui/PreGameScreens.md, docs/design/ui/InGameHud.md; GDD §24 links them.

## Decisions

- 2026-12-15: Hotkey conflicts found while documenting; resolved as DD-007 (1-9 control groups, Q-O categories, A-J buildings, F1/F2 windows, Alt+click ping). Penpot keycaps updated.

## Open questions
