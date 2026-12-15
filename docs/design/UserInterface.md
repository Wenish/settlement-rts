# User Interface

Reference for implementing the game UI without access to the Penpot source file.
Every screen is exported as an image in [`ui/screens/`](ui/screens/) and described in:

- [Pre-game screens](ui/PreGameScreens.md): main menu, setup, lobby, settings, loading, dialogs
- [In-game HUD](ui/InGameHud.md): HUD, selection panels, economy and military windows, pause, results

Source of truth for design decisions: [DesignDecisions.md](../DesignDecisions.md) DD-003 (style),
DD-004 (HUD layout), DD-005 (priest prayers), DD-006 (replay flow). GDD §17.

The Penpot file `settlement-rts` (pages Design System, Pre-Game Screens, In-Game HUD) is the
original. If this document and the images disagree, the images win; if they disagree with a DD,
the DD wins.

![Design system](ui/screens/design-system.png)

## Principles

- **Handmade, not generic.** Parchment panels with a double frame, notched title ribbons, heraldic
  shields in player colours, chunky buttons with a solid bottom edge. No coloured left strips on
  cards, no accent-coloured card borders for decoration, no letter-spaced uppercase labels, no pill
  badges everywhere (DD-003).
- **Little text.** Short labels, no explanatory sentences. Tooltips carry details.
- **No AI-looking characters in copy.** No em or en dashes, middle dots, ellipsis characters,
  unicode arrows, emoji or unicode check marks. Icons, arrows, check marks and chevrons are drawn shapes.
- **The world stays visible.** HUD pieces sit at the screen edges; detail panels only appear for a selection.
- **Never colour alone.** Problems always combine colour with an icon and a word (GDD §17.8).
- **Every problem offers a fix** where possible, e.g. a "Build Mill" button next to a flour bottleneck (DD-006).

## Reference resolution and scaling

- Designed at 1920 × 1080. All sizes below are in pixels at that resolution.
- UI scale is a player setting (Settings > Graphics > UI scale). Anchor HUD pieces to screen edges,
  not to absolute positions.
- Outer screen margin for HUD pieces: 16 px.

## Colours

| Token | Hex | Use |
|---|---|---|
| ink | `#3B2A1E` | Main text |
| inkSoft | `#6B5442` | Labels, secondary text |
| parchment | `#F6E7C8` | Panels |
| parchmentDark | `#E6CFA0` | Inactive tabs |
| cream | `#FFF8EA` | Inputs, cards, rows, button text on dark buttons |
| rowAlt | `#FBF2DC` | Alternating rows, inset boxes |
| frame | `#B48A4E` | Outer panel stroke |
| frameLight | `#D9BE86` | Inner frame, card strokes |
| inputStroke | `#D4B47A` | Inputs, dropdowns, icon buttons |
| placeholder | `#A8957D` | Placeholder and disabled text |
| terracotta | `#C8553D` | Primary actions, active tab, ribbons |
| terracottaDark | `#9E3B28` | Primary button edge, ribbon tails, problem text |
| olive | `#7A8B3A` | Positive, join, ready, toggles on |
| oliveDark | `#56652A` | Olive button edge, "made" numbers |
| gold | `#E3A92B` | Highlight, selected category, ready button |
| goldDark | `#B07E14` | Gold edge, host label, awards, rank chevrons |
| overlay | `#2A1C12` | Dim layers (35–55 % opacity), shadows |
| alertBg | `#FBE3DA` | Problem cards and slots |
| alertStroke | `#E2A28F` | Problem card stroke |
| sky / skyDeep | `#9FD3F0` / `#4F8FBF` | World, water |
| grass / grassDark | `#8CC063` / `#5E9A43` | World |
| stone | `#8A7F72` | World |

Player colours: blue `#3D7FE0`, red `#D64545`, green `#4CAF50`, yellow `#F2C230`,
purple `#8E5BD6`, orange `#F08A2C`, teal `#2BB3A8`, pink `#E86BA8`.

## Typography

Titles use **Fraunces** (grown-up but charming serif). UI text uses **Nunito**. Cinzel is never used.
Both are Google Fonts (OFL).

| Style | Font | Weight | Size |
|---|---|---|---|
| Logo | Fraunces | 800, cream fill, `#5A3A22` outline and hard drop shadow | 96–128 |
| H1 | Fraunces | 700 | 56 |
| H2 / ribbon title / window section | Fraunces | 600–700 | 26–36 |
| H3 | Nunito | 800 | 24 |
| Button | Nunito | 800 | 22 (menu buttons 26) |
| Body | Nunito | 600–700 | 17–18 |
| Small | Nunito | 600–700 | 14–15 |
| Label | Nunito | 700, inkSoft, sentence case | 15 |
| Keycap | Nunito | 900 | 12 |

## Components

All components exist in the Penpot library; the table gives what is needed to rebuild them.

| Component | Spec |
|---|---|
| Button | Height 64 (menu 76), radius 16, text centred. Solid bottom edge: drop shadow offset y 6, blur 0, in the darker shade. Variants: **Primary** terracotta, cream text, edge terracottaDark. **Secondary** parchment, 3 px inner stroke `#D9BE86`, ink text, edge `#C9AE78`. **Gold** gold, ink text, edge goldDark. **Olive** olive, cream text, edge oliveDark. **Disabled** `#D8CDB8`, text `#9C8E7C`, edge `#BFB29B`. **Ghost** (Back on backgrounds) transparent, 2 px cream stroke at 70 %, cream text. |
| Panel | parchment, radius 22, 4 px stroke frame, inner frame inset 10 px (radius 14, 2 px frameLight), drop shadow y 10 blur 18 overlay 35 %. |
| Title ribbon | Sits centred on the panel's top edge, 40 px above it. Body terracotta 52 px high; notched tails terracottaDark; small folds `#7A2C1C`; title Fraunces 32 cream. |
| HUD panel | parchment, radius 18, 3 px stroke frame, shadow y 6 blur 14 overlay 35 %. |
| Window | Panel with ribbon plus close button (44 px, drawn X) top right; tab row under the ribbon; screen behind dimmed with overlay 35 %. |
| Text input | cream, radius 12, 2 px inputStroke, height 52, text 18. Placeholder in placeholder colour. |
| Dropdown | Like input, drawn terracotta triangle chevron at the right. Colour dropdown shows a 22 px player-colour dot. |
| Toggle | 64 × 36, radius 18; on olive, off `#D8CDB8`; cream knob 28. |
| Checkbox | 30 × 30, radius 8; on olive with drawn cream check; off cream with inputStroke. |
| Slider | Track 8 px `#D8C49C`, fill terracotta, knob 28 cream with 4 px terracotta stroke. |
| Tab | Height 52, radius 14. Active terracotta with cream text and edge shadow; inactive parchmentDark with inkSoft text. |
| Segmented control | Cream container (height 40–46, radius 12, 2 px frameLight), active segment terracotta with cream text. |
| Stepper | 150 × 44 cream box, drawn minus and plus, value centred. |
| Icon button | Square 44–72, radius 12, cream, 2 px inputStroke, edge shadow `#C9AE78`; active = gold with goldDark edge. Icon at 64 % size. |
| Keycap | Cream, radius 6, 1.5 px frame, height 22, width 14 + 8 per char; placed inside the bottom-right corner of the button it belongs to. |
| Notification | 360 × 54 cream card, radius 14, 36 px icon, one short line. Alert tone: alertBg and alertStroke. Stack top right, newest first, click jumps to the location. |
| Tooltip | Cream, radius 14, 2 px frame, shadow; title in Fraunces 22–24, content as icons rather than sentences. |
| Good slot | 92 × 92 card, 48 px good icon, amount "have / max" underneath. Missing input switches to alert tone with terracotta amount. |
| Progress bar | Track `#E3CC9C`, rounded; fill olive (done/normal), gold (in progress), terracotta (problem). |
| Player shield | Heraldic shield in player colour, 2.5 px cream outline, lighter horizontal band. Replaces avatars everywhere. |
| Ready indicator | 40 px circle: olive with drawn check, or `#E3D7BF` with `#C9AE78` stroke. |
| Rank | 1–3 stacked chevrons in goldDark. |
| Map card | Cream card, radius 18, minimap preview with player start dots, name and player count. Selected = gold 5 px stroke. |

## Icons

44 icons drawn from simple shapes on a 48 px grid, no emoji or font glyphs:
goods (logs, planks, stone, grain, flour, bread, fish, meat, water, coal, iron ore, gold ore, iron, gold,
tools, sword, bow, wine, mana), people (settler, soldier, carrier), building, clock, warning, pause, gear,
trash, up, and commands (move, attack, stop, hold, patrol, follow), prayers (heal, blessing, growth),
flag, shield, chart, chat, ping, menu.

![Icon set](ui/screens/icon-set.png)

## Backgrounds

- **Pre-game:** illustrated landscape (sky gradient `#7EC4EC` → `#D8F0FA` → `#FFF1D2`, sun, clouds,
  two layers of hills, Roman temple on the right hill, small village in the centre, round trees).
  Sub-screens dim it with overlay 25–35 %, modal dialogs with 55 %. In the game this can be a live
  3D menu scene in the same composition.
- **In-game:** the 3D world itself. HUD floats on top.

## Navigation

```
Main Menu
├─ Play ............ starts a skirmish vs AI with the last settings (DD-006) → Loading → Game
├─ Singleplayer .... Skirmish setup → Loading → Game
├─ Multiplayer ..... Multiplayer hub
│   ├─ Create Lobby → New Lobby dialog → Lobby
│   ├─ Browse Lobbies → Lobby browser → Lobby
│   ├─ Join by Code → Lobby
│   └─ Friends list: Join / Invite → Lobby
├─ Settings
├─ Credits
└─ Exit ............ Exit dialog
Lobby → (all ready, host starts) → Loading → Game → Match Results
Match Results → Play Again (same settings / lobby) | Lobby | Main Menu
Game → Esc → Pause menu (Resume, Settings, Hotkeys, Surrender, Leave Game)
Errors: Connection lost → Main Menu; Version mismatch → OK
```
