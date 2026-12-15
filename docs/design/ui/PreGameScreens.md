# Pre-game screens

Everything a player sees before a match starts. Tokens and components: [UserInterface.md](../UserInterface.md).
All screens use the pre-game landscape background. Sub-screens show a ghost **Back** button
(150 × 56) at the top left (60, 48); Esc does the same.

## 01 Main menu

![Main menu](screens/01-main-menu.png)

- Logo "Settlement" (placeholder title, GDD §23) top left at (120, 110), Fraunces 128.
- Menu column at x 120, y 380, width 460: **Play** (primary menu button), then Singleplayer,
  Multiplayer, Settings, Credits, Exit (secondary menu buttons, 76 px high, 16 px gap).
- Version label bottom right, Nunito 15 cream.
- **Play** starts a skirmish against the AI with the last used settings, no further steps (DD-006).
- Background undimmed; the village in the centre stays visible.

## 02 Singleplayer (skirmish setup)

![Singleplayer](screens/02-singleplayer.png)

- Panel 1720 × 840 with ribbon "Skirmish".
- Left: "Players" with column labels (Player, Type, AI, Team, Color, Start) and up to 8 player slots.
- Player slot (68 px row, cream, radius 14): slot number, shield in player colour, name; dropdowns
  for slot type (Human, AI, Open, Closed), AI difficulty (AI only), team, colour, start position.
  Closed slots use a darker row (`#EADFC8`) and greyed text. The local human player has no type dropdown.
- Right: "Map" with map card (preview shows start positions in player colours), then dropdowns
  "Starting resources" and "Victory".
- **Start Game** primary button bottom right.
- Covers GDD §11.3–11.5.

## 03 Multiplayer hub

![Multiplayer](screens/03-multiplayer.png)

- Left panel "Multiplayer": **Create Lobby** (primary), Browse Lobbies, Join by Code.
- Right panel "Friends": Steam friends with status dot (olive online or in lobby, gold in game,
  grey offline). Friend in a lobby: olive **Join**. Online friend: **Invite**. Offline: no action.

## 04 Lobby browser

![Lobby browser](screens/04-lobby-browser.png)

- Panel "Lobbies": search input, **Refresh** button.
- Columns: Lobby, Host, Map, Players ("3/4"), action.
- Rows 76 px; hovered or selected row gets a slightly darker fill (`#FBEFD3`) and frame stroke,
  not an accent border. Full lobbies: greyed name and a disabled **Full** button; otherwise olive **Join**.

## 05 Create lobby (dialog)

![Create lobby](screens/05-create-lobby.png)

- Modal over dimmed background (55 %). Panel 720 × 560, ribbon "New Lobby".
- Name input (prefilled "<player>'s lobby"), visibility tabs **Public** / **Friends only**,
  Players dropdown, optional Password input.
- **Cancel** (secondary) and **Create** (primary).

## 06 Lobby (host view)

![Lobby](screens/06-lobby.png)

- Panel 1760 × 880, ribbon with the lobby name.
- Player slots as in 02 plus a **Ready** column (ready indicator). The open slot carries an
  **Invite** button. Host is marked with a small goldDark "Host" label under the name.
- Lobby chat below the slots: messages as "Name  text" with the name in the player colour,
  input at the bottom.
- Right column: map card, Starting resources, Victory (host can edit; clients see them read-only).
- Bottom right: **Start** (disabled until everyone is ready; host only) and **Ready** (gold).
- Covers GDD §13.3, §13.5.

## 07 Settings

![Settings](screens/07-settings.png)

- Panel 1100 × 780, ribbon "Settings". Tabs: Graphics, Audio, Controls, Game.
- Graphics tab: Resolution, Window, Quality (dropdowns), VSync (toggle), UI scale (slider with value).
  Rows separated by thin dividers (`#E3CC9C`).
- Other tabs are not drawn yet; use the same row pattern. Planned content: Audio (master, music,
  effects, voices sliders), Controls (key bindings with keycaps, click to rebind, GDD §17.7),
  Game (language, edge scrolling, tooltip delay).
- **Reset** (secondary) and **Apply** (primary).

## 08 Credits

![Credits](screens/08-credits.png)

- Panel 900 × 500, ribbon "Credits". Role in terracotta Nunito 18, name in Fraunces 30, centred.

## 09 Loading

![Loading](screens/09-loading.png)

- Undimmed landscape, logo top left.
- Card at the bottom (1200 × 200): map name, then one entry per player with shield, name and
  progress bar (olive when done, terracotta while loading). No tip texts.
- Start is synchronized: the game begins when all bars are full (GDD §13.5).

## 10 Exit dialog

![Exit dialog](screens/10-exit-dialog.png)

- Modal 640 × 300, ribbon "Leave?", one short line ("Your settlers will miss you."),
  **Stay** (secondary) and **Exit** (primary).

## 11 Connection error

![Connection error](screens/11-connection-error.png)

- Modal, ribbon "Disconnected", one line with the reason (e.g. "The host left the game."),
  **Main Menu** button. Same pattern for timeout and desync (GDD §13.6).

## 12 Version mismatch

![Version mismatch](screens/12-version-mismatch.png)

- Modal, ribbon "Update needed", one line with both versions, **OK**.
