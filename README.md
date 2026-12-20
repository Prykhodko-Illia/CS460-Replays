# Dungeon Game: CS460 Assignment 2

A turn-based dungeon game in C# / .NET 10, continued from our Assignment 1. You explore a dungeon built by
the supplied generator (`DungeonMapStarter`), fight monsters and collect items. The game runs in the console
(default) or in a window (Raylib). Keys act instantly; the only thing you type is a save name.

**Checkpoint version:** git tag `checkpoint` (requirements 1 and 2).

**Replay assignment** (this repository): it starts from an unchanged copy of Assignment 2 (`5c38e7a`). Replays
are written and read through a replay store, on files or on a replay server (R1, R2), also without the server
(R3); a watched replay can be stepped through (R4) and taken over (R5); replay files have a version 2 with
snapshots, and version 1 files still play (R6): see [Replays](#replays).
The diagram of the target structure: [docs/diagrams/](docs/diagrams/README.md).

## What works

Requirements 1–10 (for 10 we chose **difficulty**).

- **Everything from Assignment 1:** main menu, save / load (`saves/<name>.json`), map with room outlines,
  legend, hidden objects and status, movement, sword and magic bolt, enemies acting after your turn, items and
  inventory, 2 AP per turn, victory / defeat, help on every screen, the last 5 messages.
- **1. New enemies** (one of each in every game):
  - *Skeleton archer* shoots you from up to 4 tiles away in its row or column when no wall or character is in
    between (pits do not block); next to you it hits as usual; otherwise it walks.
  - *Slime* splits into up to two *small slimes* on the free tiles next to it when defeated; they act after
    the enemies that were there before them.
  - *Mimic* looks like a chest (`c`) until it is revealed: when you are next to it at the enemies' turn, when
    you try to pick it up (C facing it) or when you hit it. Then it attacks but never moves. The game is won
    only when hidden mimics are defeated too.
- **1. New items** (every game has a bomb, a shield and two frost scrolls):
  - *Frost scroll*: 10 magical damage to the enemy in front; it skips its next turn.
  - *Bomb*: 15 physical damage to every enemy on the eight tiles around you (B on the map).
  - *Wooden shield*: its own slot next to the sword; physical damage you take is reduced by 3, to at least 1.
    Picking it up does not equip it; equip it in the inventory (1 AP). The equipped shield can't be dropped.
- **2. Window** (`--ui gui`): the map drawn with the supplied sprites (walls as room outlines), the player,
  enemies (frozen mark, health bar), items, a side panel with health, AP, turn, sword, shield, active items,
  hidden objects and the keys of the screen, the latest messages and the game's quests. The window starts
  on the difficulty of a new game. The other screens (menu, difficulty, inventory, help, game over, save
  name, achievements, quests) are the console screens drawn as text in the window.
- **3. Achievements:** ten, unlocked once per player profile (`profile.json`, next to `saves/`) and kept
  across games and restarts. An unlock is announced under the action that earned it
  (`★ Achievement unlocked: First Blood`); **A** in the main menu lists them all. Progress "in one game" is
  saved with the game; loading a save never locks or unlocks anything.
- **4. Quests:** every new game offers three of six (Exterminator, Bat Hunt, Collector, Careful Steps,
  Pit Master, Cold Blood), chosen with the game's seeded random numbers. **J** on the map lists them with
  their progress, goal and reward; the window shows them under the map. A reward (an item, +20 maximum health,
  +1 AP in the next turn) is given at once; a quest that can no longer be done fails at once. Progress,
  completion and failure are saved with the game.
- **5. Log:** every action a key runs (screen, result, time), every game event, failed saves and loads,
  mods and setup problems. Console: a file; window: the terminal. A failure to write never stops the game.
- **6. Analytics:** usage events to Amplitude (`session_started`, `game_started`, `game_loaded`,
  `game_finished`, `enemy_defeated`, `achievement_unlocked`, `quest_completed`, `quest_failed`), sent in the
  background; or written to a file. Off without a key.
- **7. Mods:** every DLL in `mods/` next to the game is loaded at start-up; its achievements and quests join
  the game's. `Dungeon.Mods` is an example mod (achievement *Bookworm*, quest *Marathon*). A mod that
  can't be loaded or a class that can't be created is reported in the log and skipped.
- **8. Replays:** every game is recorded (seed, every gameplay command, the state after the last one) in the
  replay store: files in `replays/` by default, or the replay server. The commands are appended after every
  action, so a game that never ends is recorded too; a saved and loaded game goes on in a new replay, from its
  first command. `--replay` plays it back at once and checks that the state is the same; `--seed <n>` starts
  the first game with a fixed seed.
- **9. Developer mode** (`--dev`): **T** on the map opens a prompt for `spawn <enemy> <direction>`,
  `give <item>`, `heal`, `reveal`, `teleport <x> <y>` (the same in the window). They cost no AP and do not end
  the turn. A game where one is used is a developer game (`[developer game]` in the status): no achievement
  is unlocked in it, analytics sends `developer_command_used`, and the mark is saved and replayed. Without
  `--dev`, T is an unknown key and help does not list it.
- **10. Difficulty:** **N** in the main menu opens the difficulty screen; **1** Easy, **2** Normal (the rules
  above), **3** Hard. It is saved with the game and in its replay; saves and replays without one are Normal.

  | | Easy | Normal | Hard |
  |---|---|---|---|
  | Enemy health (rounded, at least 1) | 75% | 100% | 125% |
  | Enemy attack (rounded, at least 1) | 75% | 100% | 125% |
  | Healing potions on the map | 1 per room (4) | 1 per 2 rooms (2) | 1 per 4 rooms (1) |
  | Your AP per turn | 3 | 2 | 2 |

  Enemies always have 2 AP. For one seed the map, the enemies and the other items are the same at every
  difficulty; only the extra potions are added, or the last ones left out.
- **Saves** keep everything above that belongs to a game: enemies (with their ids), items, hidden mimics,
  frozen enemies, the random sequence, achievement progress, quests, statistics, AP bonuses, maximum health.
  Saves from Assignment 1 and the checkpoint still load (with no quests).

## Build & run

Requires the .NET 10 SDK (Raylib-cs comes from NuGet; nothing else to install).

```sh
dotnet build Assignment1.slnx                     # the game, the example mod (copied to the game's mods/), the replay server, the tests
dotnet test Assignment1.slnx                      # the tests
dotnet run --project DungeonGame                  # console
dotnet run --project DungeonGame -- --ui gui      # window
```

A number is the seed of the first new game, for the same map every time (later new games get a random one):

```sh
dotnet run --project DungeonGame -- 42
dotnet run --project DungeonGame -- --ui gui 42
```

Without a seed a random one is used; the first message of a game shows it: `New game (seed …)`.

All options (any order):

| Option | Meaning |
|---|---|
| `--ui console\|gui` | The interface; console by default |
| `--seed <n>` or `<n>` | The seed of the first new game |
| `--replay <file or id>` | Play a recorded game back (see [Replays](#replays)) |
| `--replay-store file\|http` | Where games are recorded and replays read from: files in `replays/` (default) or the replay server |
| `--replay-url <url>` | The replay server's address; `http://localhost:5080` by default |
| `--snapshot-interval <n>` | A snapshot every *n* commands, written into a recorded replay file and kept while a replay is watched; 10 by default |
| `--dev` | Developer mode: developer commands on the map (T) |
| `--log <file>` | Where the log goes. Default: `dungeon.log` in the console, the terminal in the window |
| `--log-level debug\|info\|warning\|error` | What is logged; `info` by default |
| `--no-analytics` | Send no analytics, even with a key |
| `--analytics-file <file>` | Write the analytics events as JSON lines to the file instead of sending them |

The game keeps its files in the folder it runs from: `saves/`, `replays/`, `profile.json`, `dungeon.log`,
`device-id.txt` (analytics only). All of them are git-ignored, except the submitted replays.

### Replays

Every game is recorded while it is played, in one of two replay stores; an unknown store or address stops the
start with a message.

**Files** (the default): the commands of a game go to `replays/<replay id>.draft.json` after every action; when
the game ends, the replay is written as `replays/<replay id>.json`, version 2, and the draft is removed. To play one
back, give its file or its id:

```sh
dotnet run --project DungeonGame -- --replay replays/victory.json
dotnet run --project DungeonGame -- --ui gui --replay replays/defeat.json
dotnet run --project DungeonGame -- --replay 6a4a7c86            # replays/6a4a7c86.json, or its draft
```

**Replay file versions (R6).** Version 2: `version`, `gameId`, `seed`, `commands`, `final`, `difficulty` and
`snapshots` (the state every `--snapshot-interval` commands, taken while the game was played: `{ step, state }`),
and for a fork `parentId` and `forkAt`. Version 1 (Assignment 2, like the submitted `replays/*.json`) is read as
version 2 without snapshots (`ReplayFormatTransformer`); the file is not rewritten. Any other version stops the
start with `Can't play the replay: … has version 3; this game reads versions 1 and 2.` A watched replay starts from
the file's snapshots and keeps its own every `--snapshot-interval` commands where the file has none. Drafts have no
version; the server's replays (HTTP) do not change.

**The replay server** (in memory: its replays last as long as it runs). Start it in one terminal, then play with
`--replay-store http`; the log (`dungeon.log`) says `replay: game … is recorded as replay <id>`:

```sh
dotnet run --project ReplayServer.Presentation                                     # http://localhost:5080
dotnet run --project DungeonGame -- --replay-store http
dotnet run --project DungeonGame -- --replay-store http --replay <id>                 # the server's id or local-…
dotnet run --project DungeonGame -- --replay-store http --replay-url http://localhost:5081 # another address
```

**Offline play (R3).** With `--replay-store http` the game never waits for the server: a new replay gets a local id
at once (`local-…`, in the log), and every Create, Append and Complete is put in one ordered queue on disk,
`replays/replay-queue.jsonl`, and the game goes on. A background dispatcher sends the queue in order right after
start, when something is added and every 5 seconds; an entry is removed only once the server confirms it. With the
server down or slow (no answer in 3 seconds) the entries wait, also over a restart of the game; at exit the
dispatcher sends what waits for at most 2 more seconds. `replays/replay-ids.json` maps local ids to the server's,
so `--replay local-…` works once the replay has reached the server. An entry the server refuses (a conflict, an
invalid batch, or a replay the server no longer has after its own restart) is moved, with the rest of its replay,
to `replays/replay-queue.refused.jsonl` with the reason, and nothing more of that replay is sent.

To see it: play with the server stopped (the log says `replay queue: … wait`), then start the server and run the
game again; the log says `replay queue: local-… is replay <id> on the server`.

The server's routes (the bodies are JSON; a refusal has `{ code, message, expectedFromSeq, lastSeq, conflictSeq,
conflict }`):

| Route | Answer |
|---|---|
| `POST /replays` with `{ seed, difficulty, gameId }`, a fork also `parentId` and `forkAt` | 201 `{ id }` |
| `POST /replays/{id}/commands` with `{ fromSeq, commands: [{ seq, type, jsonPayload, hash }] }` | 200 `{ lastSeq, isDuplicate }`. The same commands again are not added twice |
| `POST /replays/{id}/complete` with `{ finalSeq, finalStateJson, finalStateHash }` | 200 `{ finalSeq }`; the same again is a success |
| `GET /replays/{id}` | 200 `{ id, metadata, commands, lastSeq, completion }` (`completion` is `null` while the game goes on) |
| `GET /replays/{id}/forks` | 200 `[{ id, forkAt, lastSeq, completed }]`: the replays taken over from this one (R5) |
| Errors | 404 unknown id; 409 `Conflict`: `Gap` (commands missing: `expectedFromSeq` says where to start) or `Mismatch` (another command under a stored number, or the final number does not match), also anything after complete; 400 `InvalidBatch`: no commands, `fromSeq` below 1, numbers that do not follow it, a hash that does not match, invalid JSON |

**Watching a replay (R4).** `--replay` plays the recorded commands at once and opens the replay screen at the last
step: the map of the game at that step, with `Replay <id>: step k of n` and the result under the keys,
`Replay: N commands played, the same state as recorded.` (also in the log). If the state differs, the result names
what differs; a replay that was not finished is only played. On this screen, in the console and in the window:

| Key | Action |
|---|---|
| ← | One step back (nothing at step 0) |
| → | One step forward (nothing at the last step) |
| G | Go to step *k*: type the number, Enter (Esc cancels). A step that is not in the replay is refused on the prompt |
| R | Take over the game at this step (R5) |
| H | Help: the keys of this screen (Esc back) |

Every other key is refused with a note. A snapshot of the game is kept every `--snapshot-interval` commands (10 by
default) while the replay is played through; a jump starts from the nearest one before it, or plays on from the
current step. If a command of the replay cannot be played, the steps after it cannot be reached. While a replay is
watched, achievements are read-only (nothing is unlocked) and no analytics are sent; it needs the same mods as the
recorded game (mods add quests to choose from).

```sh
dotnet run --project DungeonGame -- --replay replays/victory.json --snapshot-interval 5
```

**Taking over (R5).** R on the replay screen gives the game at the current step to the player: the map opens and the
game goes on as an ordinary one (achievements count again). It is recorded as a new replay, a fork, with
`parentId` (the replay's id: the file name for files, the server's id for HTTP) and `forkAt` (the step), and a copy
of the commands up to that step, so it plays without its parent; the parent does not change. A game that is over at
that step cannot be taken over. With the server, `GET /replays/{id}/forks` lists the forks of a replay.

### Analytics

Set the team's Amplitude key (never commit it) and run as usual:

```sh
export AMPLITUDE_API_KEY=<key>
dotnet run --project DungeonGame -- --log-level debug     # the log shows "analytics: N events sent"
```

Without the key, with `--no-analytics`, without network or with a slow network the game plays exactly the
same and never waits for the network; at exit, unsent events are tried once more for at most two seconds.
To see the events without sending them: `--analytics-file events.jsonl`.

### Mods

`dotnet build Assignment1.slnx` builds `Dungeon.Mods` after the game and copies `Dungeon.Mods.dll` to the
game's `mods/` folder (`DungeonGame/bin/<Configuration>/net10.0/mods/`); `dotnet run --project DungeonGame`
then finds it. To install a mod by hand, put its DLL into that folder. Without the folder the game runs
without mods; `dotnet clean` removes it. The log says what was loaded:

```text
21:36:54.042 INFO  mod loaded: Dungeon.Mods (Dungeon.Mods.dll)
21:36:54.055 INFO  11 achievements, 7 quests
```

A mod class may ask for these services in its constructor, in any order: `GameEvents`, `PlayerProfile`,
`Log`, `ScorecardKeeper` (player statistics), `GameAnalytics` ([DESIGN.md](DESIGN.md#services-a-mod-may-request)).

## Controls

The same keys in the console and in the window. **H** on any screen (except a save name) lists its keys; the
window also lists them in its side panel.

Main menu:

| Key | Action |
|---|---|
| N | New game: choose the difficulty (1 Easy, 2 Normal, 3 Hard; Esc back) |
| R | Resume the game in memory |
| S | Save the game in memory: type a name, Enter |
| L | Load a save: the existing ones are listed; type a name, Enter |
| A | Achievements: all of them, ★ on the unlocked ones |
| Q | Quit (nothing is saved) |

Map:

| Key | Action | AP |
|---|---|---|
| Q / E | Rotate left / right | 0 |
| W | Step one tile forward | 1, or 0 if blocked |
| A | Attack the tile in front with your sword | 1, or 0 if there's no enemy |
| F | Cast a magic bolt at the tile in front | 1, or 0 if there's no enemy |
| C | Pick up every item on your tile (or reveal a mimic in front) | 1, or 0 if there's nothing |
| P | Drink the active potion | 1, or 0 if there's none or health is full |
| S | Read the active scroll at the tile in front | 1, or 0 if there's no scroll or no enemy |
| B | Use a bomb: it explodes around you | 1, or 0 if you have none |
| Space | Wait: end the turn | the rest |
| V | Save the game: type a name, Enter | 0 |
| I | Inventory | 0 |
| T | Developer command, only with `--dev`: type it, Enter (e.g. `spawn skeleton archer up`, `give frost scroll`, `teleport 5 3`; the prompt lists them all and shows your position) | 0 |
| J | Quests of this game: progress, goal, reward | 0 |
| Esc | Back to the main menu; the game stays in memory | 0 |

Inventory (columns: weapon, shield, potion, scroll, bomb; the active or equipped item is in the first row):

| Key | Action | AP |
|---|---|---|
| W A S D | Move the cursor | 0 |
| Enter | Equip a sword or shield / make a potion, scroll or bomb active | 1 to equip, otherwise 0 |
| E | Inspect the item | 0 |
| X | Drop the item on your tile (not the equipped sword or shield) | 1 |
| Esc | Back to the map | 0 |

Typing a save name: letters, digits, spaces, `-` and `_`, up to 40; Backspace erases, Enter saves / loads,
Esc cancels. In the window letters are typed in lower case.

## Demo

Console, seed 42 (in the window: `dotnet run --project DungeonGame -- --ui gui 42`, which starts at step 2).
Run it in an empty folder, or delete `profile.json` first, to see the achievement unlock.

```sh
dotnet run --project DungeonGame -- 42
```

You (`@`) start in the top-left room facing right. The shield `d` lies right next to you on the left, a small
slime `o` two tiles further left; the goblin `g` is up and to the right.

| # | Keys | What happens |
|---|---|---|
| 1 | N | "New game (seed 42).", Turn 1, AP 2/2 |
| 2 | J, Esc | The three quests of this game with their progress; back to the map |
| 3 | Q, Q | Face left. Rotating is free |
| 4 | W | Step onto the shield's tile, AP 1/2 |
| 5 | C | Pick up the Wooden shield; AP is out, the enemies act: "Small slime moves, hits you for 2. Health: 98/100.", Turn 2 |
| 6 | I, D, Enter, Esc | Inventory, the Shield column, equip it (1 AP): "You equip Wooden shield."; the status line shows it |
| 7 | A | Hit the small slime for 10: it is defeated, then "★ Achievement unlocked: First Blood". The last AP: the enemies act, Turn 3 |
| 8 | E, E, Space | Face right and wait: the goblin walks next to you, Turn 4 |
| 9 | A, A | "You hit Goblin for 10. Goblin: 10/20.", then "Goblin is defeated.", Turn 5 |
| 10 | Esc, A, Esc | Back to the menu; the achievements, First Blood unlocked |
| 11 | Q | Quit. `dungeon.log` has every action and event of the session |

## Differences from the task

- **Keys instead of typed commands**, as in Assignment 1: [docs/GameDesign.md](docs/GameDesign.md) §7. The
  `achievements` command is **A** in the main menu, the `quests` command is **J** on the map.
- **A bomb explodes even with no enemy around** (team decision: it is a bomb, not an attack on a target).
- **The mimic is revealed at the enemies' turn** when you are next to it, so that you can still try to pick it
  up (C facing it) in your own turn after stepping next to it.
- **Window:** it starts on a new game; screens other than the map are text in the window, and ★ ✓ ✗ are drawn
  as `*` `+` `-` (Raylib's default font has only ASCII).
- **Two frost scrolls per game** (the generator adds a second one, placed last so that everything else keeps
  its position): with one, Cold Blood (freeze two enemies) could never be done.
- **Quests and achievements:** the rules we decided where the task leaves room are in
  [docs/GameDesign.md](docs/GameDesign.md) §9–§10.

## Game design

- Architecture and decisions: [DESIGN.md](DESIGN.md); diagram of the current structure:
  [docs/images/architecture.png](docs/images/architecture.png); the manual diagram of the target structure
  made before the main work: [docs/diagram.png](docs/diagram.png).
- Screens, keys, inventory, turn rules, achievements and quests: [docs/GameDesign.md](docs/GameDesign.md).

## AI usage

Full AI histories of every team member: [docs/ai_usage/](docs/ai_usage/README.md).

## Assignment

The original task text, unchanged (headings moved two levels down).

### Assignment 2: Dungeon Game, Continued

#### Overview

Continue your Assignment 1 game. Add new enemies and items, a graphical interface next to the console one,
achievements, quests, logging, analytics, mods, and replays. Most of the new features react to what happens in the game
rather than to what the player types, and several of them must work without your game knowing about them in advance.
How easily they fit into your code shows how good your design is.

#### Design goal

Keep the game rules in one place and let everything else (interfaces, achievements, quests, logs, analytics, mods)
depend on them, never the other way around. Use a pattern only when it solves a problem you actually have, and justify
it in `DESIGN.md`.

**Where requirements are ambiguous or incomplete, the team may decide; document the choice and reasoning without
contradicting explicit requirements.**

#### Schedule and assessment

**Teams of three, as in Assignment 1.** You may change teams if needed; tell the course team before you start.

- Checkpoint: **Wednesday, November 25, 23:59 (Kyiv time)** — requirements 1 and 2.
- Final submission: **Wednesday, December 2, 23:59 (Kyiv time)** — all requirements.

Both submissions include a commit reference and the demonstration instructions in `README.md`; preserve the checkpoint
version.

**Design quality and understanding take priority over feature completeness.** A smaller working subset with a clear
design that the team understands can be rated higher than everything implemented without understanding.

Everything that worked in Assignment 1 must still work. The individual defense (without AI) follows the same rules as
in Assignment 1: explain a design choice and its trade-offs, trace the code, and make a focused change, for example
add an enemy, an achievement, a developer command or a mod.

#### Starting point

Continue **your own Assignment 1 game** in this repository. The first commit copies the final Assignment 1 `main` of
your team unchanged; write the link to that repository and the commit hash under "Starting point" in `DESIGN.md`. If
your Assignment 1 game does not run, the first job is to make it run; agree on it with the course team before the
checkpoint. If your team changed, continue the Assignment 1 game of one of its members.

**Need help with the starting point** (a working Assignment 1 game to build on)? Contact the course team.

This repository supplies `assets/` (sprites, see [Supplied](#supplied)) and the `DESIGN.md` template. Keep both.

#### Rules

The AI rules, AI-history requirements, contribution and defense rules of Assignment 1 apply unchanged. In addition:

1. `main` must build and run at every push.
2. Commit a manually created diagram of the target structure (responsibilities and dependencies) **before** the main
   work on requirements 2–4. You may update it later; the history will show both versions.
3. Write the contracts yourselves (interfaces, method signatures, data records). A prompt that asks AI to "add
   achievements", "make it extensible" or "apply a pattern" delegates the design and is not permitted.
4. For every pattern you use, fill in the worksheet in `DESIGN.md`: **problem** (what goes wrong without it in this
   game), **main idea**, **how it is implemented here** (classes and files), **limitations and risks**.
5. **Third-party packages.** Only these are allowed:
   - an HTTP client library (the built-in `System.Net.Http` is enough);
   - Raylib-cs, or another UI framework if you justify the choice in `DESIGN.md` (what it gives you that Raylib-cs
     does not, and what it costs);
   - test frameworks.

   **No dependency-injection, service-locator, assembly-scanning or plugin libraries**, including
   `Microsoft.Extensions.DependencyInjection`: object creation and wiring are part of the design you are assessed on.

#### Requirements

##### 1. New enemies and items

Add the following to the game. Every new game contains at least one of each new enemy and each new item, placed by
the same rules as in Assignment 1 (inside rooms, on free floor, reachable). You may change the supplied generator.

**Enemies**

| Enemy | Health | Attack | Movement | Physical received | Magical received |
|---|---:|---:|---|---|---|
| Skeleton archer | 15 | 4 | Walks | Half | Full |
| Slime | 24 | 3 | Walks | Full | Double |
| Small slime | 8 | 2 | Walks | Full | Double |
| Mimic | 25 | 8 | Does not move | Full | Full |

- **Skeleton archer.** If the player is in the same row or column up to 4 tiles away with no wall and no character in
  between (pits do not block arrows), the archer shoots instead of moving. An adjacent player is attacked as usual.
  Otherwise it behaves like other enemies.
- **Slime.** When defeated, it splits into two small slimes on free tiles next to it (walkable floor, no character); if
  there is no free tile, fewer appear. Small slimes do not split. New slimes act from the next enemy turn, after all
  enemies that were there before them.
- **Mimic.** Looks like a treasure chest item on the map and in the list of hidden items until the player stands next
  to it, tries to pick it up, or attacks it. Then it is revealed and attacks like other enemies. A hidden mimic does
  not act. The game is won only when every enemy, including hidden mimics, is defeated.

**Items**

| Item | Effect |
|---|---|
| Frost scroll | 10 magical damage; the target skips its next turn; consumed; requires a direction |
| Bomb | 15 physical damage to every enemy on the eight tiles around the player (walls do not protect); consumed; no direction |
| Wooden shield | Equipped in a separate shield slot next to the sword; reduces every physical damage the player receives by 3, to a minimum of 1; can be replaced and dropped like a sword; the player starts without a shield |

Damage received by the player is physical for every enemy attack, including arrows. Achievements, quests, saves, both
interfaces, replays and the log must handle the new enemies and items too.

##### 2. Graphical interface

Add a graphical interface next to the console one (Raylib-cs or another framework, see rule 5). The interface is
chosen at start-up; the console stays the default:

```sh
dotnet run --project <YourApp>                  # console
dotnet run --project <YourApp> -- --ui gui      # window
```

- The window shows the map as tiles, the player, enemies, items, health, AP, the equipped sword and shield, and the
  latest game messages. Walls are drawn as room outlines, like in the console, not as filled blocks; each wall tile
  picks its piece (straight, corner, T-junction, cross) from its neighbours. Drawing the console text in a window does
  not count.
- The player controls the game with the keyboard and/or mouse: moving, attacking, casting, picking up, waiting, and
  the inventory (use, equip, drop). The main menu and saves may be simplified in the window (for example, five save
  slots instead of typed names); document the simplification.
- Game rules exist once. Both interfaces must behave identically for the same actions: same damage, turns, enemy
  moves, victory and defeat.
- `HELP` in the console still lists only the commands available in the current context; the window shows the
  available keys for the current context.

##### 3. Achievements

Achievements are unlocked once per player profile and stay unlocked across games and restarts of the application. The
profile is stored separately from game saves: loading an older save never locks or unlocks achievements. When an
achievement is unlocked, both interfaces announce it; the console has an `achievements` command in the main menu, the
window has an achievements screen.

| Achievement | Condition |
|---|---|
| First Blood | Defeat an enemy |
| Golem Breaker | Defeat a golem that received only magical damage (bolts or scrolls) |
| Double Tap | Defeat two enemies in the same turn |
| Untouchable | Win a game without losing any health |
| Last Breath | Win a game with 10 health or less |
| Hoarder | Carry six or more items at once |
| Alchemist | Use three healing potions in one game |
| Swift | Win a game in 25 turns or fewer |
| Not a Chest | Reveal a mimic by trying to pick it up |
| Slime Time | Defeat a slime and both small slimes it split into |

```text
> attack right
You hit the goblin for 10 damage. Goblin health: 0/20. The goblin is defeated.
★ Achievement unlocked: First Blood
```

"In one game" counts across saves and loads of that game. Adding another achievement must require only a new class:
no list, `switch` or registration code to edit.

##### 4. Quests

Each new game offers three different quests chosen at random from the pool below. Quests are shown with their progress
in both interfaces (`quests` command in gameplay; a panel in the window). A completed quest gives its reward
immediately; a quest whose deadline passes fails and cannot be completed any more. Quest progress, completion and
failure are saved and loaded with the game.

| Quest | Goal | Reward |
|---|---|---|
| Exterminator | Defeat 3 enemies | Iron sword |
| Bat Hunt | Defeat every bat before turn 20 | +20 maximum health |
| Collector | Pick up a potion, a scroll and a sword (in any order) | Fire scroll |
| Careful Steps | Reach turn 15 with health above 50 | Healing potion |
| Pit Master | Defeat two flying enemies while they are above pits | +1 AP in the next turn |
| Cold Blood | Freeze two different enemies, then defeat both of them | Bomb |

```text
> quests
Exterminator   2/3 enemies defeated
Bat Hunt       0/1 bats defeated, 6 turns left
Collector      potion ✓, scroll ✗, sword ✗
```

A reward item goes to the inventory. A goal that is already impossible (for example Bat Hunt after the turn limit)
fails at once.

##### 5. Log

The application writes a log: every handled player action with its result and how long it took, every game event
(damage, deaths, achievements, quests), and errors such as failed saves or loads. In the console interface the log goes
to a file (`--log <file>`); in the window interface it goes to the terminal. `--log-level debug|info|warning|error`
selects what is written; the default is `info`. A failure to write the log never stops the game.

```text
11:04:12.031 INFO  action "attack right" -> ok (2 ms)
11:04:12.033 INFO  goblin defeated by player (physical, 10)
11:04:12.034 INFO  achievement "First Blood" unlocked
11:04:20.410 WARN  load "slot3" failed: file is damaged
```

Logging must not require changes in every action handler.

##### 6. Analytics

The game sends usage events to [Amplitude](https://amplitude.com/docs/apis/analytics/http-v2) through its HTTP API:
at least `session_started`, `game_started`, `game_finished` (result, turns), `enemy_defeated` (kind, damage type),
`achievement_unlocked`, `quest_completed`, `quest_failed`.

- The API key is read from the environment variable `AMPLITUDE_API_KEY` and is never committed. Use the key the course
  gives your team.
- The device is identified by a random ID stored locally; no names, logins or other personal data are sent.
- Without a key, with `--no-analytics`, without network or with a slow network the game works exactly as before and
  never waits for the network during play. Events may be lost only if sending fails repeatedly; unsent events are
  attempted once more at exit for at most two seconds.
- `--analytics-file <file>` writes the same events as JSON lines to a file instead of sending them (used for grading).

##### 7. Mods

Add a class library `Dungeon.Mods` to your solution. Your game project **must not reference it**; after building, its
DLL is copied to a `mods/` folder next to the game. At start-up the game loads every DLL from `mods/` and adds the
achievements and quests it contains. Without the folder the game works as before.

- A class in a mod may ask for game services in its constructor, in any number and order, from the list you publish
  in `DESIGN.md` (for example the game events, player statistics, the log). The game provides them; the mod never
  creates game services itself.
- Put at least one achievement and one quest that need constructor dependencies into `Dungeon.Mods`.
- A broken mod (a class that cannot be created, or a DLL that cannot be loaded) is reported in the log and skipped; the
  game still starts.

##### 8. Replays

Every game is recorded: the seed and every player action. `--replay <file>` plays a recording back and must reach
exactly the same state (map, positions, health, inventory, turns, achievements and quests). `--seed <n>` starts a new
game with a fixed seed. Submit at least three recordings in `replays/`: a victory, a defeat, and a game with a
completed quest.

##### 9. Developer mode

Started with `--dev`, the game offers developer commands in gameplay; the window offers the same actions (keys or a
panel, your choice):

| Command | Effect |
|---|---|
| `spawn <enemy> <direction>` | Creates an enemy on the free tile next to the player (a mimic is created hidden) |
| `give <item>` | Puts an item into the inventory |
| `heal` | Restores full health |
| `reveal` | Reveals every hidden mimic |
| `teleport <x> <y>` | Moves the player to a free floor tile |

- Developer commands cost no AP and do not end the turn.
- Without `--dev` they do not exist: `help` does not list them and typing one reports an unknown command.
- A game in which a developer command was used is marked as a developer game: no achievement can be unlocked in it
  (quests still work), analytics sends `developer_command_used`, and the mark is saved and replayed with the game.
- Adding another developer command must not require changes in the normal gameplay commands.

##### 10. One option of your choice

Implement **one** of the following and say which in `DESIGN.md`:

- **Difficulty:** `Easy`, `Normal` (current rules), `Hard`, chosen for a new game and saved with it. You decide what
  changes (enemy health and attack, number of potions, AP); document the table.
- **Status effects:** the fire scroll also sets the target burning (3 damage at the end of each of its next 3 turns);
  add a new enemy, the Spider (15 health, 4 attack, walks, full damage received), whose attack poisons the player
  (2 damage at the end of each of the player's next 4 turns). Effects of the same kind do not stack; a new one restarts
  the duration. Effects are saved.
- **Second language:** the console interface also works in Ukrainian (`--lang uk`): all messages, help and the
  legend. Game logic does not change.

#### Supplied

- **Raylib-cs** (NuGet `Raylib-cs` 8.1.0; .NET 10; Windows, macOS, Linux). Add it with
  `dotnet add <YourApp> package Raylib-cs --version 8.1.0`; no other install is needed. Raylib cannot load JPEG; use PNG.
- **Sprites** in `assets/` (AI-generated, free to use in this course; 128×128 PNG with transparency). You may replace
  them or draw or generate your own; if you generate them with AI, include the prompts in your AI history.

| Group | Files |
|---|---|
| Tiles | `floor`, `wall` (texture), `pit`, `stairs` |
| Walls (outline pieces) | `wall-vertical`, `wall-horizontal`, `wall-corner-topleft`, `wall-corner-topright`, `wall-corner-bottomleft`, `wall-corner-bottomright`, `wall-t-left`, `wall-t-right`, `wall-t-up`, `wall-t-down`, `wall-cross` |
| Player | `player` |
| Enemies | `goblin`, `bat`, `golem`, `wisp`, `skeletonarcher`, `slime`, `smallslime`, `mimic` (revealed; a hidden mimic is a `chest`) |
| Items | `healingpotion`, `ironsword`, `firescroll`, `frostscroll`, `bomb`, `woodenshield`, `chest` |
| Effects and UI | `arrow`, `frozen`, `explosion`, `achievement` |
| Extra (unused by the task) | `bones`, `torch`, `key` |

Wall pieces are named after the directions the wall continues in: `wall-corner-topleft` (Г) continues right and down,
`wall-t-left` (┤) continues up, down and left.

#### What to submit (in `main`)

- Working code; Assignment 1 behaviour preserved.
- `README.md`: how to build, run both interfaces, build and install the mod, run a replay, and enable analytics.
- The diagram (rule 2).
- `DESIGN.md` (the template has the headings; fill them in).
- `replays/` (requirement 8).
- AI histories of every member (Assignment 1 rules).
