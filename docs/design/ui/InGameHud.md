# In-game HUD

Everything a player sees during a match. Layout decided in DD-004, hotkeys in DD-007, GDD §17.3.
Tokens and components: [UserInterface.md](../UserInterface.md).

## Layout

| Region | Position (1920 × 1080) | Content |
|---|---|---|
| Top bar | x 16, y 12, full width minus margins, height 60 | Goods with counts, population "current / max", free settlers, match timer, buttons Economy (F1), Military (F2), Chat (Enter), Menu (Esc) |
| Notifications | top right, x 1544, y 90, width 360 | Stack of short notification cards |
| Minimap | bottom left, 290 × 290 | Map, territories, units, camera frame, alerts; buttons Territory and Ping (or Alt + click) next to it |
| Context panel | bottom centre, 1000 × 250 | Build menu when nothing is selected, otherwise info and commands for the selection |
| Settlers panel | bottom right, 300 × 250 | Free, Carriers, Builders, Workers, Soldiers |
| Control groups | directly above the context panel, left aligned | Shown when an army exists |
| Windows | centred, 1400 wide | Economy and Military; dim the world with overlay 35 % |

Rules:
- Goods that run out turn their number terracotta in the top bar.
- Selection in the world: soft yellow ring (`#FFF3B0`) under the building or unit.
- Move orders show a dashed white path with numbered flags for queued waypoints (Shift queues).
- Hotkeys are shown as keycaps inside buttons and cards.

## H01 Default HUD (nothing selected)

![Default HUD](screens/h01-default-hud.png)

- Context panel = **build menu**: row of nine category icon buttons (hotkeys Q–O; active one gold),
  category title right aligned in Fraunces, then up to seven building cards.
- Building card 128 × 150: building picture with a small product icon, name, cost icons with amounts,
  hotkey keycap (A, S, D, F, G, H, J) top right.
- Notifications examples: Tower finished, Bakery needs flour, Woodcutter needs an axe, Under attack (alert tone).
- Minimap shows an alert ring where the attack happens.

## H02 Build placement

![Build placement](screens/h02-build-placement.png)

- Hovered card gets a darker fill and goldDark stroke; tooltip above it: name, input goods, drawn
  arrow, output good, worker, costs.
- In the world: semi-transparent building preview on footprint tiles (green free, red blocked) and
  a white ring for the work area.
- Hint chip top centre: "Place Bakery" plus keycap R "Rotate". Right click or Esc cancels.

## H03 Production building selected

![Building selected](screens/h03-building-selected.png)

- Portrait (150 × 150) with building picture, name in Fraunces, worker below.
- "Needs" good slots and "Makes" good slot with a drawn arrow between them; production progress bar.
- Problem line in alert tone with icon and short text ("Waiting for flour").
- Priority segmented control Low / Mid / High, stock bar and produced count.
- Right column of icon buttons: Chain (opens the Chains tab for this good), Pause (P), Demolish (Del).
- Covers GDD §17.5 (type, worker, state, inputs, outputs, progress, missing goods, tools).

## H04 Construction site selected

![Construction site](screens/h04-construction-site.png)

- Portrait with scaffold, name, state "Building".
- Progress bar with percentage, material slots (delivered / needed, missing in alert tone),
  crew box with builders and carriers on the way.
- Priority (construction priority, GDD §5.9), Pause, Cancel (Del).

## H05 Army selected

![Army selected](screens/h05-army-selected.png)

- Control group tabs above the panel: number, unit icon, count; active group gold.
- Unit tiles 64 × 72: unit icon, rank chevrons, health bar (green > 50 %, gold > 25 %, red below).
  Clicking a tile focuses that unit.
- Orders grid: Move (M), Attack (A), Stop (S), Hold (H), Patrol (P), Follow (F).
- Stance: Attack / Defend / Hold. Formation: Line / Column / Box.
- Hint "Shift queues orders".
- Covers GDD §9.4, §9.8, §9.10, §17.7 (control groups, command queue, move target markers).

## H06 Single unit selected (priest)

![Unit selected](screens/h06-unit-selected.png)

- Portrait with rank, name, rank text.
- Stats: Health bar with value, Mana, Damage; current order box; stance control.
- Prayers (DD-005): Heal (Q), Blessing (W), Transmute (E), Growth (R), Courage (T), each with mana cost.
  Active prayer gold; cooling down = dark overlay with remaining seconds.
- Hovering a prayer shows a tooltip and its range as a blue area in the world.
- Soldiers use the same panel without the prayer column.

## H07–H12 Economy window

Window "Economy" with tabs Goods, Chains, Distribution, Tools, Workers, Storage (GDD §17.4).

### H07 Goods

![Goods](screens/h07-economy-goods.png)

Two columns of goods: icon, name, stock (terracotta when 0), made per minute (oliveDark, "+n"),
used per minute (terracottaDark, "-n").

### H08 Chains

![Chains](screens/h08-economy-chains.png)

Chain selector (Bread, Meat, Tools, Weapons, Mana). Building nodes with count and state connected by
arrows carrying good icons. The bottleneck node and its outgoing arrow are in alert tone. A callout
names the problem in a few words and offers the fix as a button ("Build Mill", DD-006).

### H09 Tools

![Tools](screens/h09-economy-tools.png)

Left: tools (Axe, Pickaxe, Scythe, Fishing rod, Hammer, Shovel) with the profession that needs them,
stock and a "Make next" stepper; Auto toggle. Right: weapon ratio slider Swords / Bows and the
smith's queue.

### H10 Distribution

![Distribution](screens/h10-economy-distribution.png)

Good selector (Food, Coal, Iron, Planks). One slider per consumer building with share in percent.
Box "Miners eat" with checkboxes per food type.

### H11 Workers

![Workers](screens/h11-economy-workers.png)

Professions with current count. Carriers: Auto / Fixed. Builders and diggers: stepper.
Production professions are "by buildings". Free settlers with a bar.

### H12 Storage

![Storage](screens/h12-economy-storage.png)

Storehouse selector. Grid of goods; each card cycles Off / Accept / Prefer (Prefer shows a drawn
check, Off is greyed) and shows the amount stored.

## H13 Military window

![Military](screens/h13-military.png)

Three columns: Troops (per type with count by rank), Recruit (unit with costs and a stepper,
barracks queue with progress), Towers (garrison slots filled / empty, tower under attack in alert
tone, jump button).

## H14 Pause menu

![Pause menu](screens/h14-pause-menu.png)

Dimmed world (50 %), panel "Paused": **Resume**, Settings, Hotkeys, Surrender, Leave Game.
In multiplayer the game does not pause for others; the panel title stays "Paused" only in singleplayer.

## H15 Team chat and ping

![Team chat](screens/h15-team-chat.png)

- Chat above the minimap on a translucent dark box (overlay 55 %): "Name  message" with the name
  in the player colour, channel control Team / All, input.
- Ping (Alt + click, or the Ping button): marker in the world in the pinging player's colour with a name label,
  plus a ring on the minimap (GDD §17.7).

## H16 Match results

![Match results](screens/h16-match-results.png)

- Landscape background, panel with ribbon "Victory" or "Defeat", match duration.
- Tabs Overview / Economy / Military. Overview columns: Buildings, Goods made, Soldiers, Defeated, Land.
- Every player gets an award (e.g. Master Builder, Busy Hands, Iron Fist, Good Harvest).
- New personal bests of the local player: value in goldDark with a drawn gold star.
- Population chart per player colour.
- Buttons: Main Menu, Lobby, **Play Again** (primary, same settings or same lobby) (DD-006, GDD §11.7).

## H17 Build menu categories

![Build menu categories](screens/h17-build-menu-categories.png)

| Key | Category | Buildings (A, S, D, F, G, H, J) |
|---|---|---|
| Q | Housing | Small House, House, Large House |
| W | Wood | Woodcutter, Forester, Sawmill |
| E | Stone | Stonecutter, Stone Mine |
| R | Food | Fisher, Farm, Mill, Bakery, Waterworks, Livestock, Butcher |
| T | Mining | Coal Mine, Iron Mine, Gold Mine, Iron Smelter, Gold Smelter |
| Y | Crafts | Tool Smith, Weapon Smith |
| U | Military | Barracks, Small Tower, Large Tower, Castle, Lookout, Healer |
| I | Temple | Winery, Small Temple, Large Temple |
| O | Logistics | Storehouse |

Costs shown in the mockups are placeholders until construction costs are defined (GDD §23).

## Hotkeys (DD-007)

All keys can be rebound (Settings > Controls).

| Key | Context | Action |
|---|---|---|
| 1–9 | always | Select control group (Ctrl + 1–9 assigns) |
| Q, W, E, R, T, Y, U, I, O | nothing selected | Build category |
| A, S, D, F, G, H, J | build category open | Building in that category |
| M, A, S, H, P, F | army selected | Move, Attack, Stop, Hold, Patrol, Follow |
| Q, W, E, R, T | priest selected | Heal, Blessing, Transmute, Growth, Courage |
| P, Del | building selected | Pause, demolish or cancel |
| Shift | orders | Queue orders |
| R | placing a building | Rotate preview |
| Alt + click | always | Ping |
| F1, F2 | always | Economy window, Military window |
| Enter | always | Chat |
| Esc | always | Cancel, close window, then pause menu |
