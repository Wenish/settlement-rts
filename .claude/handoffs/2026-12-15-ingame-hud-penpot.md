# In-game HUD in Penpot

Status: done
Created: 2026-12-15 · Updated: 2026-12-15
Next step: Done in Penpot. Follow-up task: implement the HUD in the Godot client per DD-004.

## Goal

Design the complete in-game GUI in Penpot (file `settlement-rts`): easy to use, covers everything
a modern RTS player expects, consistent with the pre-game screens (DD-003).

## Acceptance criteria

- [x] Page `In-Game HUD` with 1920×1080 boards covering: default HUD, build menu + placement preview, production building selected, construction site selected, army selected, single unit selected, economy window, military overview, pause menu, match results
- [x] Covers GDD §17.3–17.7 items (minimap, build menu, building/unit info, selection, resources, population, production, notifications, military, match info, tooltips, missing goods/tools, control groups, pings)
- [x] Resource/building/unit icon set drawn as shapes (no emoji, no unicode symbols)
- [x] All boards exported and visually checked

## Constraints

- DD-003 + memory `ui-design-no-ai-look`: handmade feel, no AI patterns, no AI characters, minimal text, Fraunces titles, Nunito UI.
- HUD must not cover too much of the world: compact bars at screen edges, panels only on selection.
- GDD §17.3–17.8 (lines 1763–1858), resources §5.2, buildings §6.3, units §8.2, commands §9.4, behaviour §9.8, abilities §10.3, results §11.7.
- Penpot only, no repo code.

## Context pointers

- `docs/GameDesignDocument.md:1763-1858` – HUD, economy UI, building/unit info, QoL, accessibility
- `.claude/handoffs/2026-12-15-pregame-gui-penpot.md` – design system and helper notes

## Work packages

All inline (Penpot MCP session is bound to the main thread).

### WP-1 Base: world mock, icons, HUD pieces [x]
Result: Boards "Icon Set" (44 shape icons) and "World Mock" above/at origin of page In-Game HUD.

### WP-2 Default HUD + build menu/placement [x]
Result:

### WP-3 Building + construction site panels [x]
Result:

### WP-4 Army + single unit panels [x]
Result:

### WP-5 Economy window [x]
Result: H01 Default HUD, H02 Build Placement, H03 Building Selected, H04 Construction Site, H05 Army Selected, H06 Unit Selected, H07–H12 Economy tabs (Goods, Chains, Distribution, Tools, Workers, Storage). All exported and checked.

### WP-6 Military overview, pause menu, match results [x]
Result: H13 Military, H14 Pause Menu, H15 Team Chat (with map ping), H16 Match Results. All exported and checked.

## Decisions

- 2026-12-15: User delegated all open UI decisions to Claude ("what is most fun and makes players want another round"). Recorded as DD-004 (HUD layout, build categories, Fraunces final), DD-005 (five priest prayers), DD-006 (Play quick start, Play Again, awards, one-click fixes).
- 2026-12-15: H17 Build Menu Categories shows all nine categories with buildings, costs and hotkeys; exported and checked.
- 2026-12-15: Penpot updated: H06 shows the five prayers, H16 has Play Again, awards and personal-best stars, font options board removed.

## Open questions

- Godot client (`client/scripts/Main.cs`) does not follow DD-004 yet; implementing the HUD is a separate task.

- Exact ability list (GDD §10.3 open): mock uses placeholder priest abilities.
