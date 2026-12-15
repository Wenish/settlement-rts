# In-game HUD implementation

Status: active
Created: 2026-12-15 · Updated: 2026-12-15
Next step: When work resumes, continue WP-8: compare rendered screens against the exports, starting with H03–H06, and address remaining visual differences. The current buildable checkpoint is intentionally paused at the user's request.

## Goal

Implement the Godot UI to match the exported designs in `docs/design/ui/screens` and `docs/design/UserInterface.md`, including the existing in-game HUD and applicable pre-game screens.

## Acceptance criteria

- [x] HUD presents live simulation data and the requested panels and available controls.
- [x] UI changes gameplay only by submitting simulation commands.
- [x] `dotnet test SettlementRTS.slnx`, client build and Godot headless launch pass.
- [ ] Implement the available screens to match the exported reference designs and their specification.
- [ ] Verify rendered UI against the reference screens and preserve working simulation interactions.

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
- `docs/design/UserInterface.md` and `docs/design/ui/screens/` – exported screen specifications and reference images.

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

### WP-3 Inspect exported designs [x]
Agent: Explore
Files: read-only design documentation and screen exports.
Do: Map all exported screens, design tokens, reusable artwork, and exact implementation scope.
Check: Concise screen inventory and implementation guidance.
Result: Reference sheets plus 12 pre-game and 17 in-game exports are available. See `docs/design/UserInterface.md`, `docs/design/ui/PreGameScreens.md`, and `docs/design/ui/InGameHud.md` for exact measurements, palette and DD-007 hotkeys. Some reference features lack simulation/network support and must not be presented as working.

### WP-4A Match the in-game reference UI [~]
Depends on: WP-3
Agent: task-worker
Files: `client/scripts/Main.cs`, any new `client/scripts/Hud*` files or HUD-specific assets, and this handoff. Do not edit pre-game files.
Do: Match H01–H17 and the design system using the actual exported images and `docs/design/ui/InGameHud.md`. Implement the live in-game HUD, selection, windows, pause and results as far as simulation supports, using shape-based icons and reference palette/components, not static screenshots. Apply DD-007 hotkeys (category Q–O, building A–J, F1/F2, etc.) and preserve simulation command-only mutations. Clearly disable unavailable features instead of inventing data or actions. Keep UI functional at multiple resolutions and avoid overlaps. Do not edit the pre-game partial script owned by WP-4B.
Check: Client and root builds; report exact unsupported states and hotkey changes. Do not change the existing smoke test; the orchestrator integrates and updates it.
Result:
- [~] Updated `Main.cs` HUD geometry toward H01/H03/H07/H13/H14, including responsive bottom panels and reference-sized desktop windows.
- Applied DD-007: Q-O categories, A-J buildings, 1-9 control groups, Ctrl+1-9 assignment, F1/F2, Enter, Esc, Alt-click ping, army M/A/S/H/P/F and P/Del building context.
- Added live control-group tabs, priest/army unavailable-action labels, parchment pause/result overlays, and visibly disabled surrender/lobby/chat/prayer/patrol/follow/demolish features.
- Replaced flat build text cards with illustrated building/product/cost cards, keycaps and parchment/gold category states; top goods now use drawn shapes and stacked notice cards.
- Added ribbon Economy/Military windows, terracotta/ parchment tabs, X close, two-column live Goods grid, Chains node cards and three-column military layout.
- Wired owned-building Demolish [Del] and construction-site Cancel [Del] to existing commands; P toggles owned building state. Unimplemented prayer, stance, patrol, follow and lobby actions remain visibly unavailable.
- All implemented gameplay mutations remain through `IGameCommand`; pings, preview rotation and visual notice state do not mutate simulation state.
- Fixed top-good/icon minimum sizes, compact economy X/ribbon, two-column Goods header/rows and nested parenting in AddTopGood/cost items.
- [!] blocked verification: `Main.MenuDesign.cs` (owned by WP-4B) currently fails client build with CS1503 at line 1027 and emits invalid-polygon stderr; rendered smoke cannot start.
- Solution tests pass 48/48. Existing HudSmoke also mismatches pre-game "Play" versus "Quick Play" and is unchanged per scope.

### WP-4B Match the pre-game reference UI [~]
Depends on: WP-3
Agent: task-worker
Files: new `client/scripts/Main.MenuDesign.cs`, pre-game-specific assets under `client/assets/menu/`, and this handoff. Do not edit `Main.cs`, HUD files or tests.
Do: Implement pre-game UI in a partial `Main` class using actual screen references 01–12 and `docs/design/ui/PreGameScreens.md`, preserving functional quick play, skirmish setup, fullscreen settings and navigation. Entry methods must be named `ShowDesignedMainMenu`, `ShowDesignedSkirmishSetup`, and `ShowDesignedSettings`, for orchestrator integration. Any network/lobby actions without a backend must be visibly disabled or explicitly unavailable, not fabricated. Use drawn shapes or own assets, not flattened static reference screenshots. Preserve Godot input and screen lifecycle conventions. Prefix new helper names to avoid collisions. Reference existing simulation and state fields as needed.
Check: Client and root builds. Report integration needs, limitations and entry method names.
Result:
- [~] Added `client/scripts/Main.MenuDesign.cs` with drawn, prefixed helpers and entry points `ShowDesignedMainMenu`, `ShowDesignedSkirmishSetup`, `ShowDesignedSettings`.
- Implemented reference-style landscape, main menu, skirmish setup, graphics settings, credits and exit dialog; Quick Play and skirmish start submit existing match factories.
- Main menu Multiplayer is visibly unavailable; lobby screens 03-06, loading 09 and connection/version dialogs 11-12 have no live backend UI and were not fabricated.
- Settings applies resolution/window/fullscreen and VSync; UI scale, Audio, Controls and Game remain unapplied, with unsupported tabs disabled.
- Integration: replace or delegate the existing `_Ready`/menu entry calls to the three new methods; the file leaves `Main.cs` untouched.
- Verification: 48/48 solution tests passed; client and solution builds passed; headless Godot editor and launch passed.
- Corrected skirmish mode visibility/selectability and seed control, labeled map size accurately, and removed the working Victory dropdown.
- Live settings now uses a closeable overlay; pregame settings retains navigation. Unsupported controls are disabled or labeled unavailable.
- Added a custom drawn landscape with curved layered hills, clouds, round trees, village houses and a Roman temple composition; enlarged menu button text and added a logo shadow.
- Verification: 48/48 solution tests pass. Client build is blocked only by an existing `Main.cs` method-group error at line 2485, outside WP-4B scope; headless launch previously passed.
- Skirmish map card now labels the match honestly as a generated map for two players, not "Seven Hills".
- Player slots now update from the selected match mode: Human vs AI, Human vs Human, or AI vs AI; slots 3-6 remain Closed/unavailable.
- Reworked menu panel assembly so a styled background PanelContainer sits behind, while ribbon and positioned content are direct sibling controls and cannot be overridden by PanelContainer layout.
- Verification update: client build passed, 48/48 solution tests passed, and Godot headless launch passed. The new menus are not integrated into `_Ready` and are therefore not exercised by the default launch; integration remains for WP-5/orchestrator.
- Added faithful multiplayer hub, lobby browser, create-lobby, and unavailable lobby shells. Navigation is limited to back/hub/browser/create; no lobby or friend data is fabricated and backend actions are disabled.
- Settings remains visibly nonfunctional for unavailable tabs and Quality/UI scale; resolution, window, fullscreen and VSync remain the only applied graphics controls.
- Added a headless-verified multiplayer hub, lobby browser, create-lobby modal, and unavailable lobby preview shell. Navigation connects the hub, browser, and create shells; backend operations remain disabled and no lobby/friend success state is fabricated.
- Replaced landscape hill polygons with curved ellipses and bottom fills to eliminate invalid-polygon rendering errors.

### WP-5 Visual and functional verification [~]
Depends on: WP-4A, WP-4B
Agent: inline
Files: handoff and any integration fixes.
Do: Compare actual rendered screens against the supplied exports and verify solution tests, client build and Godot headless launch.
Check: Required commands and visual checks pass.
Result:
- Integrated the pre-game and in-game implementations, fixed Godot runtime errors, imported the reference icon sheet as a HUD atlas, and corrected clipped counts, tab highlighting, compact construction cards, minimap sizing, camera/hotkey conflicts, and settings lifecycle.
- Added real mouse and DD-007 hotkey smoke checks at 1152×648, 1280×720 and 1920×1080; verified navigation, selection of build categories, modal isolation, tabs, placement cancellation, live match time and pause/settings/resume. Updated controls documentation.
- Solution tests: 48/48; client and root builds, Godot editor build and headless launch passed. Rendered menu, HUD and economy without logged Godot errors.
- Visual comparison remains incomplete: menu landscape and logo, the HUD's detailed composition and game artwork, several window contents, and other reference screens still differ. The screenshots are flattened references rather than reusable layered scene art. Do not claim exact visual fidelity or mark this handoff done.
- Unsupported multiplayer operations, chain filters, prayers and other commands remain disabled or explicitly unavailable; production/consumption history is not fabricated.

### WP-6 Refine pre-game screens against exports [x]
Agent: task-worker
Files: `client/scripts/Main.MenuDesign.cs`, pre-game-specific assets under `client/assets/menu/`, and this handoff. Do not edit `Main.cs`, HUD files, or tests.
Do: Compare the currently rendered menu and pre-game screens with the matching exports 01–12 at the same aspect ratio and correct the largest remaining visual differences across the available screens. Prioritize the main-menu landscape, logo, typography, geometry, controls and modal composition. Preserve functional navigation, settings and match setup; keep backend-dependent controls explicitly unavailable. Reuse user-provided artwork where appropriate without replacing interactive screens with flat screenshots. Do not add artificial players or fake status.
Check: Review each modified screen against its export; run focused validation if it does not conflict with WP-7. Record results and remaining discrepancies here, without editing other work packages or Next step.
Result:
- [~] Refined pre-game landscape gradients/curved hills and scene composition; aligned logo/menu positions, added framed panels and notched ribbons, ghost Back styling, and responsive typography/modal sizing.
- Corrected Start Game anchoring: removed right/top anchors so the positioned button remains within its panel after returning from a match; also corrected redundant modal dimming and made the resolution choice reflect the current display size.
- Files: `client/scripts/Main.MenuDesign.cs`, this WP-6 Result.
- Verification: `git diff --check` passed; calculated Start Game bounds are on-screen at 1152×648 and 1920×1080. The expanded real-click smoke/build is deferred because WP-7 is actively changing `Main.cs`; tests were not edited.
- Visual capture attempt: Godot Movie Maker produced no screenshot; headless capture crashed on a null texture. Export/spec comparison was source-based; final rendered review remains for WP-8.

### WP-7 Refine in-game screens against exports [x]
Agent: task-worker
Files: `client/scripts/Main.cs`, new HUD-specific assets, and this handoff. Do not edit `Main.MenuDesign.cs`, pre-game files or tests.
Do: Compare the current in-game HUD and windows against H01–H17 and improve visual fidelity, especially resource and bottom panels, construction categories/cards, selected state, windows and notifications. Use the same aspect ratio when comparing. Maintain live simulation data, real commands, input compatibility and responsive geometry; visibly disable unavailable functionality. Reuse the reference icon atlas; do not use flat screenshots as the interactive UI.
Check: Review modified views against exports; run focused validation if it does not conflict with WP-6. Record results and remaining discrepancies here, without editing other work packages or Next step.
Result:
- Refined the H01/H17 build-category strip with reference-atlas icons, active gold state, Q–O keycaps, tooltips and selected-category title.
- Selection actions offer Pause/Resume only for recipe buildings; P on non-production buildings retains explicit simulation rejection feedback.
- Files: `client/scripts/Main.cs`, this WP-7 Result. Reviewed H01/H03/H05/H07/H13/H14/H17; no rendered comparison claimed.
- Lifecycle correction withdrawn: `ShowDesignedMainMenu` already clears `_simulation`; no redundant lifecycle change retained in `Main.cs`.
- Verification: `git diff --check -- client/scripts/Main.cs` passed. Build/tests/render checks deferred while WP-6 edits `Main.MenuDesign.cs`.
- Leftover: rendered review after WP-6 is stable; WP-8 reports the 1152×648 Start Game regression for WP-6 investigation.

### WP-8 Integrate and verify visual refinements [~]
Depends on: WP-6, WP-7
Agent: inline
Files: tests, integration fixes and handoff.
Do: Exercise menu, selection, construction and windows with real interaction, compare renders against the supplied screenshots, fix integration issues, update documentation, and run tests, builds and Godot headless launch.
Check: All requested validation passes without runtime errors; describe any remaining differences honestly.
Result:
- Extended the smoke script to exercise real headquarters selection, control-group assignment/recall, multiplayer navigation with unavailable actions disabled, and returning from a match into settings and another match. Real mouse interaction with Start Game failed at 1152×648 after returning to setup; WP-6 is investigating. The main-menu entry already clears the previous simulation.
- Fixed Start Game anchoring and compilation; actual clicks now start a second match at 1152×648, 1280×720 and 1920×1080. Added category mouse/key, pause, economy table fit, and headquarters action checks. Solution tests 48/48, client/root builds and all three smoke runs passed.
- Rendered the menu, HUD and goods table and corrected menu logo overlap, notification card dimensions, management-window position, six-row fit and construction Close-button width. Additional goods remain accessible by scrolling; stock, notices and available buildings reflect real state rather than reference sample values.
- Still open: H08–H13 management tabs and H03–H06 selected-state presentation must be compared and refined, along with remaining pre-game states; see WP-9.
- Rendered skirmish, multiplayer, lobby and settings screens and corrected previously white-on-parchment labels and controls; added 4.5:1 contrast assertions. Rendered all economy tabs and added tests for their live content and unavailable controls.

### WP-9 Match economy and military tab layouts [~]
Agent: task-worker
Files: `client/scripts/Main.cs`, HUD-specific assets, and this handoff. Do not edit pre-game files or tests.
Do: Compare the actual H08–H13 screen exports and the existing Economy Chains/Distribution/Tools/Workers/Storage and Military tabs. Replace plain placeholder layouts with reference-shaped tables, cards and controls using live simulation data where available. Clearly disable and label unsupported operations and show unavailable metrics as placeholders, not invented counts. Keep correct scrolling, tab switching and simulation command ownership; do not make unsupported functions appear active. Reuse HUD icons and styles, preserve the H07 six-row fit and other existing interactions.
Check: Client/root build, plus appropriate headless and rendered checks if feasible. Record exactly what is implemented and any missing functionality under this WP.
Result:
- [~] Replaced plain Distribution, Tools, Workers and Storage text with reference-shaped live cards, tool stock/profession rows, workforce panels and storage inventory cards; unsupported controls are disabled or explicitly labeled.
- Reworked Chains into connected production nodes with live worker/progress state and a paused-chain alert callout; preserved Goods live stock grid.
- Reworked Military Forces into three reference columns with live troop counts, disabled recruitment steppers/costs, and tower health cards; existing Buildings tab remains live.
- Files: `client/scripts/Main.cs`, this WP-9 Result.
- Verification: solution tests 48/48 passed; client build passed; Godot headless launch passed; `git diff --check` passed.
- Leftover: rendered comparison against H08-H13 exports was not available in headless verification; unsupported distribution, tool production, workforce quotas, storage preferences and recruitment remain unavailable.
- Integration corrected invalid duplicate child insertion, avoided misidentifying Logs as no input, showed only actual recipe connections and damage rather than invented attack state, and rendered H08–H12 without Godot errors.

### WP-10 Match selected-state HUD panels [x]
Agent: task-worker
Files: `client/scripts/Main.cs`, HUD-specific assets, and this handoff. Do not edit pre-game files or tests.
Do: Compare H03–H06 with the current selected building, construction site, army, and individual unit panels. Make their layout, hierarchy, icons, health/progress displays and command controls resemble the supplied screens as closely as possible while displaying only authoritative live data. Preserve existing actions and keyboard shortcuts, clearly disable unavailable actions, and do not invent commands, capabilities or values. Keep bottom panels responsive, selection and control groups functional, and only submit simulation commands for gameplay changes.
Check: Client/root builds and focused selection checks; document exact verification and any unavailable states in this WP.
Result:
- Reworked H03–H06 selection layouts in `client/scripts/Main.cs`; compact, scrollable panels preserve selection, groups, and existing actions.
- Live-bound health, progress, materials, workers, priorities and action states without rebuilding controls each tick; bars now show actual fractions.
- Removed priority controls on non-production buildings; disabled unsupported orders, stance, formation and prayers; corrected Shift-right-click hint.
- Restored priority +10, focus and construction-menu actions; multiple selected entities can be focused via selection buttons.
- Capped army tiles and mixed-selection picker at eight per page, with navigation and hidden count; made construction portrait compact.
- Worker assignment now reports missing free settlers without submitting a release-all command.
- Verification at checkpoint: 48/48 solution tests; client and root builds; Godot editor build and headless launch; HudSmoke at 1152×648, 1280×720 and 1920×1080 all passed.
- HudSmoke exercises headquarters selection and real residence placement, selection and cancellation. Pagination, worker exhaustion, unit/group selection and live-progress changes still need focused interaction tests; rendered comparison remains for WP-8.

## Paused checkpoint

- The skirmish map preview is generated from a separate simulation using the chosen seed and map size; HudSmoke checks that changing the seed changes the preview.
- The UI is functional and buildable, but exact visual fidelity to all exported screens is not verified. H03–H06 and remaining pre-game states still need rendered comparisons; WP-8 and WP-9 remain open.
- Unsupported simulation or multiplayer actions remain disabled or labeled unavailable; do not replace them with invented data or behavior.
- Run smoke tests as `tools/godot/Godot_mono.app/Contents/MacOS/Godot --headless --path . --script tests/HudSmoke.gd -- 1152 648` (and similarly for other viewport sizes). Build `SettlementRTS.csproj` first so Godot uses the current root assembly.
- The Godot editor regenerates untracked reference-image `.png.import` files under `docs/design/ui/screens/`; remove only those generated files after editor verification.

## Decisions

- None.

## Open questions

- Confirm which reference screens describe implemented functionality versus future features during WP-3.
