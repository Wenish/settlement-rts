# Pre-game GUI in Penpot

Status: active
Created: 2026-12-15 · Updated: 2026-12-15
Next step: Get user feedback on the screens and the title font (options board on page Design System); then remove unused font options. In-game HUD is a separate future task.

## Goal

Design the game's GUI in Penpot (file `settlement-rts`), starting with the main menu and every
screen a player sees before a match starts. In-game HUD comes later.

## Acceptance criteria

- [x] Penpot page `Design System`: colour palette, typographies, reusable components (buttons, panel, input, dropdown, toggle, tabs, player slot)
- [x] Penpot page `Pre-Game Screens` with 1920×1080 boards: Main Menu, Singleplayer Setup, Multiplayer Hub, Lobby Browser, Create Lobby, Lobby (host view), Settings, Credits, Loading Screen, Dialogs (exit confirm, connection error)
- [x] Each screen covers the GDD content listed below
- [x] Screens exported and visually checked

## Constraints

- Style: cute, readable, stylised Roman world (DD-002, GDD §16.1). Own assets only (§16.5).
- Main menu items: GDD §17.1 (Play, Singleplayer, Multiplayer, Settings, Credits, Exit) — lines 1736–1746
- Multiplayer menu: GDD §17.2 — lines 1747–1758; features §13.3, lifecycle §13.5 (lines 1420–1472)
- Match configuration: GDD §11.3–11.5 (map, player count, slots Open/Closed/Human/AI, colors, teams, start positions, AI difficulty, start resources, victory) — lines 1164–1210
- Connection errors to cover: §13.6 (lines 1473–1490), e.g. incompatible version, host disconnect
- Penpot work only; no repo code changes in this task.

## Context pointers

- `docs/GameDesignDocument.md:1141-1246` – game modes, match config
- `docs/GameDesignDocument.md:1396-1506` – Steam multiplayer
- `docs/GameDesignDocument.md:1734-1758` – UI menus

## Work packages

All packages run inline (Penpot MCP session is bound to the main thread).

### WP-1 Design system [x]
Agent: inline
Do: page `Design System`; library colours + typographies; components Button (primary/secondary/ghost), Panel, Text input, Dropdown, Toggle, Tab, Player slot row, Map card.
Check: export page board, visual check.
Result: Library: 25 colours, 8 typographies, components Button/*, Form/*, Tab/*, Status/*, Player Slot/*, Map Card/*. Board "Title Font Options" compares Fraunces, Alegreya, Vollkorn, Bitter.

### WP-2 Main menu + Singleplayer setup [x]
Depends on: WP-1
Result:

### WP-3 Multiplayer hub, lobby browser, create lobby, lobby [x]
Depends on: WP-1
Result:

### WP-4 Settings, credits, loading, dialogs [x]
Depends on: WP-1
Result: Page "Pre-Game Screens" has 12 boards (1920x1080): 01 Main Menu, 02 Singleplayer, 03 Multiplayer, 04 Lobby Browser, 05 Create Lobby, 06 Lobby, 07 Settings, 08 Credits, 09 Loading, 10 Exit Dialog, 11 Connection Error, 12 Version Mismatch. All exported and checked.

## Decisions

- 2026-12-15: No Cinzel; title font must feel grown-up but fit the game. Fraunces is the default, Nunito for UI text. (user)
- 2026-12-15: No AI-looking characters in copy, minimal text, no typical AI design patterns such as coloured card strips. Handmade game elements instead: ribbons, shields, framed parchment. Recorded as DD-003. (user)
- 2026-12-15: Penpot helpers were rebuilt per call in the MCP `storage`; a fresh session has to recreate them.

## Open questions

- Final game title / logo (placeholder "SETTLEMENT" for now).
- Should "Play" be a quick-start (vs AI with last settings) or a submenu? Current assumption: quick skirmish with last settings.
