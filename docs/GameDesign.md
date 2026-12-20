# Game design: screens, controls, inventory

> **Status:** draft, not yet agreed by the team · **Design author:** Andrii Klykavka · **Date:** 2026-10-23
>
> The design below is Andrii's. Claude wrote it up from his specification and added
> §7 (comparison with the README) and §8 (open questions). Choices Andrii delegated to Claude are
> marked **(proposed by Claude)**; everything else was decided by Andrii.
> This is the gameplay/UI spec; the team's architecture description is [`Design.md`](Design.md).

## Changelog

- **Rev 13 (2026-12-01, Assignment 2, requirements 3–7; architecture decided by Andrii Klykavka, the detailed
  readings in §9–§10 *(proposed by Claude)*):** **A** in the main
  menu lists the achievements (§9), **J** on the map lists the game's quests (§10). Quest rewards can raise
  maximum health and give AP for the next turn. The game writes a log, sends analytics and loads mods (§11).
  Every game has a second frost scroll (§10.3). The layers are now built by screen classes
  (`MapScreen`, `MenuScreen`, …) as `ScreenLayer`s; the names below (`MapLayer`, …) are the screens'
  historical names.
- **Rev 12 (2026-11-03, decided by Illa Prykhodko):** final main menu, help, game over and saves.
  The game starts on `MainMenuLayer` (bottom of the stack): **N** new, **R** resume, **S** save,
  **L** load, **Q** quit, **H** help. **S** now *saves* the game in memory (it used to list saves); the
  existing saves are listed on the save and load prompts. **V** on the map saves too. Esc on the map
  returns to the menu and keeps the game. InputMode is a separate layer, `TextInputLayer`, that collects
  the typed keys. Every save is its own file, `saves/<name>.json`, a snapshot of the whole game.
  The status (running / victory / defeat) is kept in `GameState` and checked after the player's action
  and after the enemies' turn; at the end every game screen closes and `GameOverLayer` shows the result
  over the menu. Screens are rebuilt for every new or loaded session (§8 Q4).
- **Rev 11 (2026-11-03, decided by Bohdan Hupalo):** follow the README on two points that were
  conflicts (§7 #16, #17). Equipping a sword and dropping an item in the inventory cost **1 AP**, and
  when AP runs out there the enemies act while the inventory stays open. **S** with no enemy in front
  does nothing: the scroll is kept and no AP is spent. Choosing the active potion or scroll stays free.
- **Rev 10 (2026-10-23):** no `GameLayer`. The game data lives in a `GameSession` owned by
  `GameApplication` (which implements `IApplication`) and is passed to the layers that need it.
  Each layer has `IsTransitive` (default `false`): a non-transitive layer never passes events down.
  Keys are bound to actions in `KeyBindings`. Checkpoint implementation: `MapLayer` only, keys
  Q / E / W / A and Esc (quit, until the main menu exists).
- **Rev 9 (2026-10-23):** new layer stack `GameLayer → MapLayer → InventoryLayer / HelpLayer`.
  `GameLayer` is invisible, owns the game data and handles commands sent down by the layers above;
  the visible game screen is now called `MapLayer`. No main menu at the checkpoint.
  How the layers communicate is still being designed by Andrii.
- **Rev 8 (2026-10-23):** stacks follow the README: no uppercase rule. A tile shows one item's normal
  letter (the last dropped); the other items appear in the hidden list. Echo only in InputMode.
- **Rev 7 (2026-10-23):** top item of a stack = the last one dropped from the inventory.
  Running / Stopped comes from the layer stack: only the top layer is updated and rendered, so a
  covered `GameLayer` is paused without a separate flag.
- **Rev 6 (2026-10-23):** `InputState` (GameMode / InputMode) for typing save names; default keys for
  every action and the main menu; potion and scroll get letter symbols; `GameLayer` has a
  Running / Stopped state.
- **Rev 5 (2026-10-23):** current direction is saved; items are used through the active slot instead
  of `use <id>`.
- **Rev 4 (2026-10-23):** instant single-key input, no typed commands; checkpoint scope (enemies don't
  act, AP only on the game screen); rotating free; S fires without a target; 5-line message buffer;
  stack symbol rule.
- **Rev 3 (2026-10-23):** A attacks; Q/E called "rotate"; turns and AP described from the README.
- **Rev 2 (2026-10-23):** unlimited inventory with table scrolling; pickup takes all items and appends
  them; Q/E rotate, W steps forward; message line; legend and status on the game screen; help shows
  the current screen's commands.
- **Rev 1 (2026-10-23):** first write-up.

## 1. Input

The game is always in one of two input states:

| State | Behaviour | Used for |
|---|---|---|
| **GameMode** | Every key acts **instantly** (hotkeys). Nothing is typed. | Everything except names |
| **InputMode** | Keys build a **line of text**: printable characters are typed, Backspace erases, **Enter** submits, **Esc** cancels. Then the game returns to GameMode. | Save name, load name |

Typed characters are echoed on screen **only in InputMode**; in GameMode a key press prints nothing.

InputMode is not a flag: it is its own layer, **`TextInputLayer`** (Rev 12). While it is on top, every
key that isn't bound (Enter, Backspace, Esc) is added to its text, so letters never reach the screen
below. A failed Enter (bad or unknown name) keeps the prompt open and shows why. It is the one screen
without **H**: H is a letter of the name; the key hints are shown at the bottom instead.

- Each screen has its own key map. A key means one thing per screen.
- There are no typed commands: actions are triggered by keys only.

## 2. Layers

### 2.0 Layers and game data

```mermaid
flowchart BT
  App["GameApplication : IApplication<br/>owns the GameSession<br/>(map, player, inventory, turns, messages, state)"]
  Menu["MainMenuLayer<br/>always at the bottom"]
  M["MapLayer<br/>visible game screen"]
  I["InventoryLayer"]
  H["HelpLayer<br/>over any screen"]
  T["TextInputLayer<br/>save / load name"]
  G["GameOverLayer<br/>Victory / Defeat"]
  App -. "session, key bindings" .-> M
  Menu --- M
  M --- I
  Menu --- G
  Menu --- T
  M --- T
  I --- H
```

- **`GameApplication`** owns the current **`GameSession`**: the map with its objects, the player,
  the inventory, the turn manager and the message log. It is not a layer.
- Each layer is created with the application, the session and its own **`KeyBindings`**
  (key → action + description).
- **MapLayer** is the visible game screen (§2.2). Every in-game layer returns to it.
- **MainMenuLayer** is pushed first and stays at the bottom; the game screens go on top of it.
- **InventoryLayer** is opened on top of MapLayer; **HelpLayer** on top of any screen but the text input.
- `MapLayer`, `InventoryLayer` and their help screens are **built for every session** (new or loaded):
  their actions hold that session's objects.
- **`IsTransitive`** (every layer, default `false`): a transitive layer passes events it doesn't
  handle to the layer below; a non-transitive one never does. So keys don't fall through by default.
- **Checkpoint (tag `checkpoint`):** only `MapLayer` existed; no main menu, Esc quit the game.

Screen transitions:

```mermaid
stateDiagram-v2
  [*] --> MainMenuLayer
  MainMenuLayer --> MapLayer : N, R, or L + Enter
  MapLayer --> MainMenuLayer : Esc (game kept)
  MainMenuLayer --> TextInputLayer : S / L
  MapLayer --> TextInputLayer : V
  TextInputLayer --> MainMenuLayer : Esc / saved (if opened there)
  TextInputLayer --> MapLayer : Esc / saved (if opened there)
  MapLayer --> GameOverLayer : victory / defeat
  InventoryLayer --> GameOverLayer : defeat
  GameOverLayer --> MainMenuLayer : Esc
  MainMenuLayer --> [*] : Q
  MapLayer --> InventoryLayer : I
  InventoryLayer --> MapLayer : Esc
  MapLayer --> HelpLayer : H
  InventoryLayer --> HelpLayer : H
  HelpLayer --> MapLayer : Esc (if opened there)
  HelpLayer --> InventoryLayer : Esc (if opened there)
```

### 2.1 MainMenuLayer (keys proposed by Claude; S changed in Rev 12)

The first screen. Shows its keys and its own messages (e.g. "No game to resume."), which are cleared
when a game is entered.

| Key | Action |
|---|---|
| N | New game (generate a map, enter `MapLayer`). The seed given on the command line is used for the first one |
| R | Resume the game in memory (error message if there is none, or it has ended) |
| S | Save the game in memory: InputMode for the name (error if there is none, or it has ended) |
| L | Load: InputMode for the name, with the existing saves listed; then enter `MapLayer` |
| A | Achievements: every achievement, ★ on the unlocked ones (Rev 13) |
| Q | Quit without autosaving |
| H | Help |

New games and successful loads replace the game in memory.

### 2.2 MapLayer

What the player sees, top to bottom:

```text
┌────────────┐       ┌────────────┐
│ @  ·  ·  p │       │ ·  ·  g  · │
│ ·  ·  ·  · └───────┘ ·  ·  ·  · │
│ ·  ·  ·  ·  ·  ·  ·  ·  ·  ·  · │
│ s  ·  ·  · ┌───────┐ r  ~  b  · │
└────────────┘       └────────────┘

Under you: Iron sword, Healing potion
Above pit: b (9,3)

@ You       · Floor     ~ Pit
p Potion    s Sword     r Scroll
g Goblin    b Bat       G Golem    w Wisp

Health: 100/100     AP: 2/2     Weapon: Basic sword     Direction: →

> You hit Goblin for 10. Goblin: 0/20. Goblin is defeated.
> You hit Goblin for 10. Goblin: 10/20.
> You picked up Iron sword.
>
>

Potion: Healing potion  Scroll: Fire scroll
```

| Block | Content |
|---|---|
| Map | Terrain, items, characters (symbol rules below) |
| Hidden list | Everything a symbol covers: items under the player or an enemy, enemies above pits, stacks of several items |
| Legend | All symbols |
| Status | Health, AP, active weapon, current direction (arrow) |
| Message buffer | 5 reserved lines. A new message goes on the **top** line, the others move one line down, and the bottom one disappears |
| Active items | The potion and scroll that **P** and **S** will use |

Map symbols:

- One symbol per tile, by priority: **character > item > terrain**.
- Items use **letters only**: `s` sword, `p` potion, `r` scroll *(letters `p`, `r` proposed by Claude)*.
- A tile with **several items** shows the normal letter of the item **dropped last** (stacks only form
  by dropping: the generator never stacks items, and pickup takes the whole tile). The other items
  on that tile are listed in the hidden list under the map.

Keys:

| Key | Action |
|---|---|
| Q | Rotate left (current direction counter-clockwise) |
| E | Rotate right (clockwise) |
| W | Step one tile in the current direction |
| A | Attack in the current direction with the active weapon |
| F | Cast magic bolt in the current direction *(proposed by Claude)* |
| P | Use the active potion |
| S | Use the active scroll in the current direction |
| C | Pick up **all** items on the player's tile |
| Space | Wait: end the turn, discarding remaining AP *(proposed by Claude)* |
| V | Save: InputMode for the save name; free *(proposed by Claude)* |
| I | Open `InventoryLayer` |
| J | Quests of this game: progress, goal and reward; Esc back (Rev 13) |
| H | Open `HelpLayer` |
| Esc | Back to the main menu; the game stays in memory, R resumes it *(proposed by Claude)* |

### 2.3 InventoryLayer

Opened with **I**, closed with **Esc**. Shows a table with one column per category:

| | Weapon | Potion | Scroll |
|---|---|---|---|
| **Active** | Basic sword | Healing potion | Fire scroll |
| | Iron sword | Healing potion | — |
| | … | … | … |

- The first row holds the active items; every other item is listed below it in its column.
- The inventory is unlimited. When the list is taller than the terminal, the table scrolls.

| Key | Action |
|---|---|
| W A S D | Move the cursor |
| Enter | Make the item under the cursor the active one of its column; for a sword this is equip (1 AP) |
| E | Inspect: show the item's effect / damage *(proposed by Claude)* |
| X | Drop the item on the player's tile (1 AP); the active weapon can't be dropped *(proposed by Claude)* |
| H | Help |
| Esc | Back to the game |

### 2.4 HelpLayer

Opened with **H** from any screen except the text input (§1), closed with **Esc**, which returns to that screen.
It lists the keys of the screen it was opened from, each with a one-line description.
There is nothing to interact with, it changes no state and costs no AP.

### 2.5 Game over

All enemies defeated → `Victory`; player health 0 → `Defeat`. The status lives in `GameState`, part of
the session, and is checked **after the player's action and again after the enemies' turn**; a new turn
starts only while the game goes on. When it ends, the game stops immediately: every screen above the
menu closes (the inventory too) and **`GameOverLayer`** shows `Victory` or `Defeat`, the turn, the seed
and the last messages; **Esc** returns to the menu. A finished game can't be resumed or saved; earlier
saves stay available.

### 2.6 Saves

- **S** in the menu or **V** on the map ask for a name (§1): letters, digits, spaces, `-` and `_`, up
  to 40. Every save is **its own file**, `saves/<name>.json`, in the folder the game runs from; the
  same name replaces it.
- A save is a **snapshot of the whole game**: every object on the map in map order (so the enemies'
  order and the top item of a stack are kept), with health and facing, the inventory with its active
  items, turn, remaining AP and messages. The terrain is regenerated from the saved seed.
- **L** lists the saves and loads the typed one straight into `MapLayer`: no enemy acts, AP isn't
  replenished. A missing or damaged save keeps the prompt open with the reason; the game in memory and
  the other saves are untouched. Writing goes through a temporary file, so a failed save never damages
  the old one.

## 3. Player and inventory

- Unlimited. Each item has its own ID (internal: the player never types it).
- Three categories: weapon, potion, scroll. Each has one **active** item:
  **A** uses the active weapon, **P** the active potion, **S** the active scroll.
- Items are always used **through the active slot**, which replaces the README's `use <id>`.
  The active item is changed in the inventory (§2.3).
- Using a potion or scroll consumes it; the **next one in its column becomes active**.
- Choosing the active potion or scroll costs **no AP**. Equipping another sword costs **1 AP** (README).
- The active (equipped) weapon cannot be dropped.
- **Pickup (C):** every item on the player's tile is **appended** to the end of its category.
  Picking up never changes which item is active.

## 4. Items and enemies

Item effects and enemy stats are as in the README (§ Items, § Enemies and combat).

## 5. Turns and AP

README rules:

1. The player has **2 AP** per turn. Move, attack, cast, pickup, use, equip and drop cost **1 AP**;
   repeats are allowed. Help, browsing, saving and switching screens are free and never reset AP.
   Failed or unchanged actions are free (blocked move, empty target, empty pickup tile,
   equipping the already-equipped sword).
2. The turn ends at 0 AP or on wait; unused AP is discarded.
3. Then every surviving enemy acts, in a fixed order, 2 AP each: attack if adjacent, else step
   horizontally toward the player, else vertically, else end its turn.
4. The inventory shares the player's AP; enemies act when it runs out, even with the inventory open.

Team decisions:

- **Checkpoint scope (tag `checkpoint` only):** enemies did not act. In the final version they do.
- Every screen sends its keys the same way (`KeyBindings.Handle`), so AP can run out on the game
  screen or in the inventory; either way the enemies act at once, and the inventory stays open (README).
  Help is free.
- Rotating (Q/E) is **free**. The current direction is **saved** with the game.
- **S with no enemy in front** does nothing: the scroll is kept and no AP is spent (README).

What each key costs (game screen):

| Key | AP |
|---|---|
| W | 1, or 0 if blocked |
| A | 1, or 0 if no enemy there |
| F | 1, or 0 if no enemy there *(README rule for empty targets)* |
| P | 1, or 0 if unusable (e.g. full health) |
| S | 1, or 0 if no enemy there or no scroll |
| C | 1, or 0 if the tile is empty |
| Space | ends the turn |
| Q, E, V, I, J, H, Esc | 0 |

Saving, loading and the game-over screen cost nothing.

In the inventory, Enter on a sword that isn't equipped (equip) and X (drop) cost 1 AP; the other
inventory keys are free. Every key in help and the main menu costs 0.

## 6. Still to be designed

Assignment 1: nothing. Assignment 2: replays, developer mode and the option of our choice (requirements 8–10).

## 7. Comparison with the README

The README lets the team decide where the requirements are *ambiguous or incomplete*, as long as
the decision is documented "**without contradicting explicit requirements**".

- **OK**: matches the README.
- **Addition**: not in the README; allowed if the required behaviour still exists.
- **Conflict**: contradicts an explicit requirement as written.
- **Final**: allowed for the checkpoint, required by the final submission.

| # | This design | README | Status |
|---|---|---|---|
| 1 | Layers: MainMenuLayer, MapLayer, InventoryLayer, HelpLayer (data in GameSession) | Contexts: main menu, gameplay, inventory | OK since Rev 12 |
| 2 | Instant hotkeys; text only for save/load names (InputMode) | "The game runs through terminal commands"; commands with syntax: `move <direction>`, `attack <direction>`, `cast <direction>`, `pickup`, `use <id> [direction]`, `equip <id>`, `drop <id>`, `inspect <id>`, `save <name>`, `load <name>`, … | **Conflict** |
| 3 | Help lists the current screen's keys; none while typing a name (H is a letter there, key hints are shown instead) | "HELP is required in every context (accept `help` too) … with syntax, arguments, and a short description" | **Conflict** on typed `help` and on syntax/arguments; per-context listing is OK. The text input is a prompt, not a context |
| 4 | Q/E rotate, W steps forward, A/F attack forward | Directions `up`, `down`, `left`, `right` as arguments | **Conflict** (part of #2) |
| 5 | Active slot instead of item IDs | `inspect <id>`, `use <id> [direction]`, `equip <id>`, `drop <id>` | **Conflict** on syntax (part of #2). Team reasoning: the active slot replaces `<id>` |
| 6 | Save / load by typed name (InputMode) | `save <name>`, `load <name>`; identical names overwrite | OK |
| 7 | Main menu: N new, R resume, S save, L load (the saves are listed on the prompt), Q quit | `new`, `resume` (error if absent), `saves`, `load <name>`, `quit` | OK as keys (see #2). `saves` is the list on the load / save prompt; saving from the menu is an addition |
| 8 | Unlimited inventory, item IDs, scrolling table | "Inventory is unlimited; each item has its own ID" | OK |
| 9 | Pickup appends, never changes the active item | "Pickup does not equip." "Replaced swords remain carried." | OK |
| 10 | C picks up all items on the tile | "collect all items on the tile" | OK |
| 11 | Status: health, AP, weapon, direction | "Health, AP, Weapon" | OK (direction is an addition) |
| 12 | Legend and hidden list on the game screen | "a legend"; "list hidden items and enemies above pits below the map" | OK |
| 13 | 5-line message buffer | "Display damage and remaining health"; report enemy actions | OK |
| 14 | Letter symbols for potion/scroll; a stack shows one item, the rest in the hidden list | Example display uses `!` and `?`; "list hidden items … below the map"; which item shows on a stack is not specified | Addition / OK |
| 15 | Checkpoint: enemies didn't act | Checkpoint: "sword combat against a goblin. Turns, damage, health, and enemy removal must work together." | Checkpoint only; enemies act in the final version |
| 16 | Equip (Enter on a sword) and drop (X) cost 1 AP; choosing the active potion/scroll is free | "equip … and drop cost 1 AP"; "Inventory shares the player's AP; enemies act when it runs out, even with inventory open" | OK since Rev 11: equip and drop cost 1 AP, enemies act with the inventory open |
| 17 | S with no target does nothing (scroll kept, 0 AP) | "Failed or unchanged actions also cost nothing: … empty targets"; "Invalid item use … consumes nothing" | OK since Rev 11 |
| 18 | F with no target: 0 AP | "empty targets" cost nothing | OK |
| 19 | Victory / Defeat checked after the player's action and after the enemies' turn; every screen closes, `GameOverLayer` shows the result, Esc → menu | "Stop immediately, display `Victory`/`Defeat`, close inventory, and return to menu. Completed games cannot resume" | OK (the menu is one Esc away) |
| 20 | A save stores the seed and regenerates the terrain from it; all live state is stored | "Restore the map … Loading enters gameplay without regeneration" | OK as long as the generator stays the same for a seed; the save has a format version. Storing the terrain itself would remove this dependency |
| 21 | One file per save in `saves/`; a save is possible mid-turn, from the map (V) or the menu (S) | "Named saves persist across restarts; identical names overwrite. Save whenever awaiting player input, including mid-turn" | OK; not from the inventory (`save` is a gameplay command in the README) |

## 8. Open questions

1. ~~Where `InputState` lives.~~ Answered in Rev 12: InputMode is its own layer, `TextInputLayer`.
2. Confirm the keys and letters marked *(proposed by Claude)*.
3. ~~How `Victory` / `Defeat` is shown.~~ Answered in Rev 12: `GameOverLayer` over the menu (§2.5).
4. ~~New / Load replace the `GameSession`.~~ Answered in Rev 12: the screens and their actions are
   rebuilt for every session (`GameApplication.StartSession`).

## 9. Achievements (Rev 13)

- **Profile:** the unlocked achievements, one per player, in `profile.json` next to `saves/`. It is written
  the moment something unlocks and is **never part of a save**: loading any save, older or newer, cannot lock
  or unlock anything, and an unlock survives quitting or a crash.
- **"In one game"** progress (Alchemist's potions, Untouchable's lost health, Slime Time's slimes…) is part
  of the game and saved with it; a new game starts at zero, a loaded game gets its own progress back.
- **Announcement:** `★ Achievement unlocked: <name>` comes after the action's own messages (also on the result
  screen). An achievement already in the profile is not announced again.
- **A** in the main menu lists every achievement with its condition, ★ on the unlocked ones, in name order.

| Achievement | When it unlocks (our reading) |
|---|---|
| First Blood | Any enemy is defeated |
| Golem Breaker | A golem is defeated that never took physical damage (sword, bomb) |
| Double Tap | Two defeats with the same turn number (the player's actions of one turn) |
| Untouchable | Victory, and the player never lost health in this game. Saves from before Assignment 2 have no record of lost health |
| Last Breath | Victory with 10 health or less |
| Hoarder | After an action, 6 or more items in the inventory, equipped ones included, from any source |
| Alchemist | The third healing potion drunk in one game |
| Swift | Victory in turn 25 or earlier |
| Not a Chest | C (pick up) facing a hidden mimic |
| Slime Time | A slime split into two small slimes and all three are defeated. A slime with room for fewer cannot count |

## 10. Quests (Rev 13)

### 10.1 Offer, progress, end

- A new game offers **3 different quests**, drawn with the game's own seeded random numbers from the quests
  that can still be done in it (a quest impossible from the start is not offered). The same seed offers the
  same quests (as long as the same mods are installed).
- **J** on the map lists them in the order offered: name, progress (or `completed` / `failed`), goal and
  reward. The window shows one line per quest under the messages, green when completed, red when failed.
- A quest is **completed** the moment its goal is reached: the reward is given at once, and
  `Quest completed: <name>.` and what was received are added after the action's own messages.
- A quest **fails** as soon as its goal cannot be reached any more (checked after every action):
  `Quest failed: <name>.` A completed or failed quest never changes again.
- Everything is **saved with the game**: which quests, their status and their progress. Saves from before
  quests existed load with no quests.
- Quests still active when the game ends stay active (the game is over; nothing is announced).

### 10.2 The quests

| Quest | Goal | Reward | Our reading |
|---|---|---|---|
| Exterminator | Defeat 3 enemies | Iron sword | Any enemy, small slimes included. Fails if fewer enemies are left than still needed (a slime counts as 3) |
| Bat Hunt | Defeat every bat before turn 20 | +20 maximum health | Every bat of the game: those defeated and those on the map. Fails when turn 20 starts. Health itself does not rise |
| Collector | Pick up a potion, a scroll and a sword | Fire scroll | Only items picked up from the map count (not rewards). Fails if a kind still needed is no longer on the map |
| Careful Steps | Reach turn 15 with health above 50 | Healing potion | Decided when turn 15 starts, after the enemies' turn: above 50 completes it, anything else fails it |
| Pit Master | Defeat two flying enemies above pits | +1 AP in the next turn | Fails if fewer flying enemies are left than needed, or the map has no pit |
| Cold Blood | Freeze two different enemies, then defeat both | Bomb | An enemy counts when it is defeated after a frost scroll froze it (it need not be frozen still). Fails if the frozen enemies alive plus the frost scrolls left cannot make two |

Rewards: an item goes to the inventory (active only if its column was empty); **+N maximum health** raises
the maximum only; **+1 AP in the next turn** goes to the turn after the one in which the quest was completed,
even if that action ended the turn; the status line then shows `AP: 3/3`.

### 10.3 Two frost scrolls

Cold Blood needs two different enemies frozen, and only a frost scroll freezes. With the one frost scroll per
game required by requirement 1 it could never be done, so the generator places a **second frost scroll**,
last, so that every other object keeps its position for a seed.

### 10.4 Mods

A mod's quests join the pool, so a mod changes which quests a seed offers. The example mod adds
**Marathon** (walk 40 steps before turn 30, +10 maximum health) and the achievement **Bookworm** (read 2
scrolls in one game).

## 11. Log, analytics, mods (Rev 13)

- **Log:** `HH:mm:ss.fff LEVEL text` lines: every action a key runs (`action "Attack" (Map) -> ok (2 ms)`),
  every game event (damage, defeats, turns at debug level, quests, achievements, rewards), failed saves and
  loads (warnings), mods and setup problems. The action line comes after the events it caused, because its
  time is known only at the end. Console: `--log <file>` or `dungeon.log`; window: the terminal.
- **Analytics:** usage events (README §Analytics), sent in the background; the game never waits for them.
- **Mods:** see the README (§Mods) and [DESIGN.md](../DESIGN.md#services-a-mod-may-request).
