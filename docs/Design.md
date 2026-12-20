# Architecture Description

> Living document, maintained by the team. Each section records **what** we decided, **who** decided it,
> and **why**. AI involvement for any section is logged in [`ai_usage/`](ai_usage/README.md).

## 1. Existing components (from the starter)

| Component | Responsibility | Notes |
|---|---|---|
| `DungeonMapStarter.Map` | Generated terrain, rooms, spawn positions. **Not** live game state. | Immutable after generation. |
| `DungeonMapStarter.MapGenerator` | `Generate(seed, width, height)` → `Map` | Must be used as-is (README requirement). |
| `DungeonMapStarter.MapPrinter` | Renders a `Map` to a string with legend | Not used by the game: our `Map` draws itself with the same outline algorithm, adapted to live objects (§4.2). |
| `DungeonMapDemo/Program.cs` | Demo entry point: generate + print | Kept as in the starter. The game is `DungeonGame`. |

---

## 2. Command Handler

**Status:** superseded on 2026-10-23, code removed (decision 16 in §7) · **Design author:** Illa Prykhodko (diagram below) · **Date:** 2026-10-23

> Kept as a record of the first input design. The game now uses single-key input with
> `KeyBindings` and actions (§3, §4); see decision 16 for why the handler was removed.

![Command Handler diagram](images/command-handler.png)

### 2.1 Idea

User input is resolved through a **dictionary of commands**:

```
Dictionary<string, IFunction>      "move"   -> MoveFunction
                                   "attack" -> AttackFunction
                                   "help"   -> HelpFunction
                                   ...
```

Every entry implements one common abstraction, `IFunction`, which exposes:

1. **the list of arguments it expects** (`List<Args...>()` in the diagram), and
2. **a `call(Args...)` method** that executes the command with those arguments.

Each command **handles itself**: it validates its own arguments and performs its own action.
The handler only parses the input line, looks up the command by name, and delegates.

### 2.2 Structure

```
            ┌──────────────────────────────┐
            │ CommandHandler               │
            │  Dictionary<string,IFunction>│
            └──────────────┬───────────────┘
                           │ looks up & calls
                           ▼
              ┌───────────────────────────┐
              │ «interface» IFunction     │
              │  Args : List<ArgSpec>     │
              │  Call(args)               │
              └───────────▲───────────────┘
           ┌──────────────┼──────────────┐
       Func1 (move)   Func2 (attack)   Func3 (...)
```

### 2.3 Interface sketch (C#)

Signatures only, to pin down the contract. Names are placeholders the team can rename.

```csharp
// Describes one expected argument: used both for validation and for HELP output.
public sealed record ArgSpec(string Name, string Description, bool Optional = false);

public interface IFunction
{
    string Description { get; }              // one-line text for HELP
    IReadOnlyList<ArgSpec> Args { get; }      // "List<Args...>()" from the diagram
    CommandResult Call(IReadOnlyList<string> args);  // "call(Args...)" from the diagram
}

public sealed class CommandHandler
{
    private readonly Dictionary<string, IFunction> commands; // "List of commands available"

    public void Register(string name, IFunction function);
    public CommandResult Handle(string inputLine);            // parse -> lookup -> Call
    public IEnumerable<(string Name, IFunction Function)> Available { get; } // for HELP
}
```

### 2.4 Request flow

1. Read a line, e.g. `move left`.
2. Split it into a name (`move`) and raw arguments (`["left"]`).
3. Look up `move` in the dictionary. If it's unknown, report an error and leave state unchanged.
4. Compare the raw argument count with `function.Args` (required/optional). If it doesn't match, report an error and leave state unchanged.
5. `function.Call(args)`: the command parses and validates its own values (e.g. `left` → `Direction`) and acts.
6. Return a `CommandResult` (message, plus whatever the game loop needs, e.g. AP spent or a context switch).

### 2.5 How this meets the README requirements

| Requirement | How the design covers it |
|---|---|
| `HELP` in every context, showing only available commands with syntax, args, description | `HelpFunction` iterates the dictionary and prints `name`, `Args`, and `Description`. Nothing is hard-coded. |
| `help`/`HELP` both accepted | Dictionary created with `StringComparer.OrdinalIgnoreCase`. |
| Invalid commands/arguments report errors without state change | Unknown name and wrong arity are rejected by the handler *before* `Call`; value errors are rejected inside `Call` before any mutation. |
| Different command sets (main menu / gameplay / inventory) | See open decision D1. |
| New commands (Open/Closed) | Add a class implementing `IFunction` and register it; the handler doesn't change. |

### 2.6 Open decisions (team to decide and record the reason)

- **D1: contexts.** One `CommandHandler` (dictionary) per context, swapped by the game loop? Or one dictionary plus an "is available in context X" check?
- **D2: argument typing.** Keep `Call(IReadOnlyList<string>)` with each command parsing its own strings? Or have `ArgSpec` carry a type/parser so the handler converts values (e.g. `Direction`, item ID) before `Call`?
- **D3: AP cost.** Does each `IFunction` report its AP cost (via `CommandResult`), or does the turn system decide? README: failed or unchanged actions cost 0 AP, so the cost depends on the outcome, not only on the command.
- **D4: dependencies of commands.** How does `MoveFunction` reach the game state (constructor injection of a game/session object, a context object passed to `Call`, …)?
- **D5: `CommandResult` shape.** Which fields: message, AP spent, next context, game over?

---

## 3. Core: application, layers, events

**Status:** implemented · **Design author:** Andrii Klykavka · **Date:** 2026-10-23

> Sections 3–5 and Andrii's rows in §7 were written up by Claude from what Andrii said in his AI
> session ([`ai_usage/`](ai_usage/README.md)). The decisions and their reasons are Andrii's;
> quotes are his words (translated from Ukrainian where needed). "—" means he gave no reason.

### 3.1 Responsibilities

| Type | Responsibility |
|---|---|
| `IApplication` | What layers and game code may ask of the running application: push / get / pop a layer, raise an event, request a render, run, stop. |
| `Application` (abstract) | The generic part: owns the `Window` and the `LayerStack`, runs the main loop. Knows nothing about the game. |
| `GameApplication` | The game: owns the current `GameSession`, builds the key bindings and pushes the first layer. |
| `LayerStack` | Ordered collection of screens. Only stores them; `Application` calls their lifecycle methods. |
| `ILayer` | One screen of the game: `OnAttach`, `OnDetach`, `OnEvent`, `OnUpdate`, `OnRender(Window)`, `IsTransitive`. |
| `Window` | The console: text output for layers to draw into, and key input for the main loop. |
| `Event`, `KeyEvent`, `Key`, `EventType` | Events passed through the layers. `KeyEvent` is one key press, mapped from the console onto our own `Key` enum. |
| `EventDispatcher` | Calls a handler only if the event is of the requested type (`Dispatch<TEvent>(Func<TEvent, bool>)`); the handler's result marks the event handled. |

### 3.2 Main loop

1. Update the top layer (`OnUpdate`).
2. If a render was requested, the top layer draws itself (`OnRender(window)`).
3. Wait for one key, and raise it as a `KeyEvent`.
4. The event goes from the top layer down. It stops when a layer marks it handled, or when the
   layer is not transitive.

A render is requested by pushing or popping a layer, and by `TurnManager.AfterAction()` after an
action that changed the game (§4.3).

### 3.3 Decisions

- **The application owns the whole game; screens are layers.** A layer is "a screen instance for the
  game (different layers for main gameplay, inventory on top)". The top layer is the one rendered.
- **The layer renders itself into the `Window`.** "Window is passed as param, game objects decide on
  implementation."
- **Only the top layer is updated and rendered.** "Since the game is simple, only the top layer will
  execute OnUpdate, OnRender." A covered screen is therefore paused without a separate flag.
- **Events carry `IsHandled`**, "to check if the event is handled on the layer", and the
  `EventDispatcher` routes each event type to its handler inside `OnEvent`: "Event type will be
  handled in the OnEvent method in Layer."
- **Input is single keys that act instantly.** "We do not have terminal commands, we have only letters
  which are responded instantly." Typing text is reserved for a later `InputState`: "if GameMode,
  instant hotkey reaction; if InputMode, a line is inputted", for save names. Keys are echoed only in
  InputMode, so at the checkpoint nothing is echoed. The conflict with the README's typed commands is
  listed in [`GameDesign.md`](GameDesign.md) §7.
- **The loop is generic, the game is a subclass.** "Make Application an interface too, then a base
  implementation GameApplication." The loop stays "general"; the special rule of our game is that
  "only the top layer is updated".
- **Every layer has `IsTransitive`, default `false`.** "If yes, it passes the event down; if not, it
  doesn't." So a key the top screen doesn't use never reaches the screen below.

## 4. Game model

**Status:** implemented for the checkpoint · **Design author:** Andrii Klykavka · **Date:** 2026-10-23

### 4.1 Session

`GameApplication` owns one **`GameSession`**: the `Map` with its objects, the `Player`, the
`Inventory`, the `TurnManager` and the `MessageLog`. A separate **`Generator`** builds it from the
supplied `MapGenerator`: the terrain goes into the `Map`, the spawn positions become live objects.

### 4.2 Objects on the map

```
MapObject ── position, full name, display symbol, ZLayer, Rigidity; MoveTo(), Render()
├── Entity ── max health, health, raw attack, weapon, facing; Heal(), ConsumeDamage(), RotateLeft/Right()
│   ├── Player ── weapon = the inventory's active weapon
│   └── Enemy  ── checkpoint: a dummy with stats, does not act
└── Item
    ├── Weapon ── attack
    ├── Potion ── heal amount
    └── Scroll ── damage
```

- These are "the classes the Map stores. They have basic functionality on themselves, and how
  exactly that functionality is combined is a separate task, in Actions."
- **ZLayer**: "bigger is visible above other elements". **Rigidity**: "Hard: entities are hard,
  cannot stand together. Soft: items can be with entities or other items." Both are fixed per class.
- **Raw attack** is "attack with fists": enemies use it, and so does the player when there is no
  weapon in hand.
- **`Map`** "stores the structure of the field and the objects with their coordinates", and has the
  internal logic of how pits, floor and walls interact with entities and items. It answers
  `ObjectsAt`, `EntityAt`, `CanMoveTo`, removes objects (`RemoveObject`) and generates its own text
  lines, including the list of hidden objects.

### 4.3 Actions and turns

- Every logical game action is an **`IAction`** with `ActionResult Execute()`: "in `Execute()` lives
  the logic of what exactly happens in the command … and so for every logical action in the game."
  Checkpoint actions: `RotateAction`, `MoveAction`, `AttackAction`, `QuitAction`.
- An action is **created once** with the objects it needs (player, map, turn manager, …).
- **`MoveAction` is the main checker**; the `Map` provides checks such as `CanMoveTo`.
- **`AttackAction` calls `target.ConsumeDamage(...)`**: "that is more correct". Damage types come
  later.
- **AP and turn logic live in `TurnManager`**, not in `Player`, "because it is somewhat more than the
  player entity".
- **`TurnManager` requests the redraw.** Some commands change what is on screen and some don't; the
  ones that do get the `TurnManager` and call `AfterAction()`, which ends the turn when AP has run
  out and asks the application to render, "so rendering leaves the [layer's] life cycle".

### 4.4 Inventory

Three lists: weapons, potions, scrolls, each with one active item. Picking up and the active items
are Inventory logic. The player's weapon refers to the inventory's active weapon. Items are used
through the active slot: "`use <id>` is replaced with the active item, so no id is needed. The active
item can be changed in the inventory."

### 4.5 Keys

A layer gets the application, the session and its **`KeyBindings`**: "a list of binds, where every
key has a command to execute. The dispatcher gets the key and calls the OnKey method, which executes
the command." Switching screens is a binding too. Each binding has a description for help.
`MapLayer` is the checkpoint's only layer: map, hidden objects, legend, status, the 5-line message
log from the session, and the key hints.

## 5. Dependencies

```
DungeonGame.Core      ← depends on nothing in the game
DungeonGame.Game      → Core, DungeonMapStarter (MapGenerator, generated layout)
  Game.Objects        → Game (Player → Inventory, Entity → Direction)
  Game.Actions        → Game, Game.Objects, Core (QuitAction → IApplication)
DungeonGame.Layers    → Core, Game
```

`TurnManager` holds an `IApplication` to request renders. The diagrams generated from the code are in
[`diagrams/architecture.md`](diagrams/architecture.md).

## 6. Enemies, menu, saves (final submission)

### 6.1 Turns, enemies and items

**Status:** implemented · **Design author:** Bohdan Hupalo · **Date:** 2026-11-03

#### 6.1.1 Idea

This part manages turns, player actions (movement, combat, items), and enemy turns. The player and each enemy get 2 Action Points (AP) per turn. If an action fails (for example, walking into a wall or attacking empty air), it costs 0 AP. I put all game rules inside separate Action classes instead of inside Player or Enemy, so entities only store their own data and basic operations on themselves, like how much damage they take.

#### 6.1.2 Responsibilities

| Type | Responsibility | Depends on |
|---|---|---|
| `EnemyTurnAction` | Runs the enemies turn, each enemy spends up to 2 AP to attack or walk closer to the player. |  Map, Player, MessageLog |
| `TurnManager` (changed) | Counts AP and turns. Discards AP on wait and starts enemy turn when AP reaches 0. | IApplication, IAction |
| `EnemyType` | A simple record with enemy stats: HP, attack damage, flying flag, and damage modifiers. | None |
| `DamageType`, `Entity.DamageReceived` | Defines physical/magical damage and calculates how much damage an entity takes. | None |
| `DamageAction` → `AttackAction`, `CastAction`, `UseScrollAction` | Base class and concrete attacks that check the target tile, deal physical/bolt/scroll damage, and remove dead enemies | Player, Map, TurnManager, Inventory |
| `UsePotionAction` | Drinks the active potion to restore health and spends 1 AP; fails safely if health is full. | Player, Inventory, TurnManager |
| `PickupAction` | Picks up all items from the current tile into the inventory (costs 1 AP, or 0 if empty). | Player, Map, Inventory, TurnManager |
| `WaitAction` | Drops remaining AP to 0 so the player turn ends and enemies can move. | TurnManager |
| `InventoryLayer`, `InventoryCursor` | Draws the 3-column inventory table (weapons, potions, scrolls) and moves the selection cursor. | GameSession, InventoryCursor, KeyBindings |
| `MakeActiveAction`, `InspectAction`, `DropAction`, `MoveCursorAction` | Inventory controls: change selection, view item stats, equip weapons, drop items. | InventoryCursor, Inventory, Player, Map, TurnManager |
| `OpenLayerAction`, `CloseLayerAction` | Opens or closes a screen (like opening the inventory or going back). | IApplication, ILayer |
| `KeyBindings.Handle` | The single pipeline for all keys: runs the action, adds the message to the log, and calls TurnManager.AfterAction() | KeyBinding, MessageLog, TurnManager, IAction|

Diagrams: [architecture.md](diagrams/architecture.md) (§1c actions, §3 key path, §4 enemy turn).

#### 6.1.3 Turn flow

1. Key press: The player presses a key, and KeyBindings.Handle finds the right action.
2. Execute action: The action runs. If it succeeds, it changes state, it either spends 1 AP via TurnManager.SpendActionPoint() or it's free, and returns ActionResult.Ok. If it fails (blocked path, no target), it costs 0 AP and returns ActionResult.Fail.
3. Check turn (AfterAction): The game adds the message to MessageLog and calls TurnManager.AfterAction(). If the player has AP left, the screen just redraws.
   If AP is 0 (or after pressing Space to wait), EnemyTurnAction runs all enemy turns one by one.
4. Next turn: When enemies finish, TurnManager increases TurnNumber, resets player AP to 2, and asks for a redraw.

#### 6.1.4 Trade-offs

Many constructor parameters: each action is created once, at the start, and gets every object it works on in its constructor (player, map, inventory, turns). So actions like `PickupAction` or `DropAction` take 4–5 arguments, and if an action needs one more object, both its constructor and the place in GameApplication where it is created have to change.

AP inside inventory: Equipping a sword or dropping an item spends 1 AP and can start enemy turns even while the inventory screen is open.

Shared cursor: InventoryCursor is shared directly between the inventory screen and actions. Gameplay actions directly depend on a UI object.

### 6.2 Main menu, help, save / load, game over

**Status:** implemented · **Design author:** Illa Prykhodko · **Date:** 2026-11-03

> Written up by Claude from the decisions Illa gave in the session
> [`ai_usage/2026-11-03_illa_claude-code_menu-gameover-saves.md`](ai_usage/2026-11-03_illa_claude-code_menu-gameover-saves.md).
> Quotes are Illa's words, translated from Ukrainian. Details Claude proposed and Illa accepted are
> marked *(proposed by Claude)*.

#### 6.2.1 Decisions

- **The menu is just another layer.** "Let's make the menu simply one more layer in the layer stack;
  at the start it is pushed first." `MainMenuLayer` stays at the bottom; the game screens go on top
  of it.
- **Menu commands are actions.** "The menu commands should have a structure like the commands we have
  in the game itself: each one a separate `IAction`." `NewGameAction`, `ResumeAction`,
  `OpenSaveAction`, `QuitAction` are bound to keys in `KeyBindings`, like on the map.
- **Esc returns to the menu.** "Esc should return to the menu, not close the game completely." The
  game stays in memory and R resumes it; only Q in the menu quits.
- **The status is computed right after the player's turn and the enemies' turn.** "Let's compute the
  status right after the player's move and the enemies' move; when it's the end, close all the
  layers and show the result."
- **The status is stored separately.** "The state must be stored separately." `GameState`
  (Running / Victory / Defeat) is part of the session, apart from the screens, so the menu can refuse
  to resume or save an ended game.
- **Clear the menu's messages.** "Then add Clear for 'No game to resume'." `MessageLog.Clear()`
  runs when a game is entered.
- **A separate serializer writes a snapshot to its own file.** "Add a separate class that works as a
  serializer and writes the state to a separate file: just a snapshot of everything on the map."
  → `GameSerializer`, `GameSnapshot`.
- **Every save is its own file.** "The `saves/` folder: every game is a separate file."
  → `saves/<name>.json`.
- **Typing is a separate layer.** "Just a separate layer that stores the pressed keys to get the
  text." → `TextInputLayer` with a `TextInput` model.
- **The keys.** "S: save from the menu, L: load, V: the only one of these that is not in the menu but
  on the map, to save the game state."
- **The game starts on the menu.** "Add N as creating a new game at the start, starting from the
  menu" (README, demo).

Accepted from Claude's proposals:

- The screens of a session (`MapLayer`, `InventoryLayer`, their help) are **built again for every new
  or loaded session** (`GameApplication.StartSession`), because their actions hold that session's
  objects *(proposed by Claude, from the risks it listed before the menu was written)*.
- **`GameOverAction`** is given to `TurnManager` like the enemy turn, and calls
  `GameApplication.ShowResult()`, which pops every layer above the menu and pushes `GameOverLayer`;
  Esc goes back to the menu *(proposed by Claude)*.
- Screens without turns (menu, help, text input, result) run their keys through
  `KeyBindings.Execute`; the game screens keep `KeyBindings.Handle` *(proposed by Claude)*.
- The terrain is not written to the save; it is regenerated from the seed *(proposed by Claude)*.
- Hotfix: an unknown key reports an error on every screen, and a `saves/` folder without access
  reports an error instead of crashing. "They don't need extra architectural decisions any more, so
  just make them" *(found by Claude while checking against the README)*.

#### 6.2.2 Responsibilities

| Type | Responsibility | Depends on |
|---|---|---|
| `MainMenuLayer` | First screen, bottom of the stack: menu keys and the menu's own messages | IApplication, MessageLog, KeyBindings |
| `NewGameAction` | N: generates a session (`Generator`) and starts it | GameApplication |
| `ResumeAction` | R: shows the game in memory; fails if there is none or it has ended | GameApplication |
| `QuitAction` | Q: stops the application, nothing is saved | IApplication |
| `HelpLayer` | H on any screen: lists that screen's keys | IApplication, KeyBindings |
| `GameApplication` (changed) | Owns the menu, the game in memory and the `GameSerializer`; `StartSession` builds a session's screens, `ShowGame`, `ShowResult` | Application, layers, actions |
| `GameState`, `GameStatus` | Running / Victory / Defeat of one game; `Update()` from the map and the player | Map, Player |
| `TurnManager` (changed) | `AfterAction()` updates the status after the player's action and after the enemies' turn; runs `gameOver` at the end | IApplication, GameState, IAction |
| `GameOverAction`, `GameOverLayer` | Close the game screens and show the result; Esc → menu | GameApplication / GameSession, KeyBindings |
| `GameSerializer` | `Save` / `Load` / `ListSaves`: one JSON file per save in `saves/` | GameSnapshot, Generator, MapGenerator, EnemyType |
| `GameSnapshot` and its records | The whole game as plain data: seed, map objects in map order, inventory, turn, AP, messages | — |
| `TextInputLayer`, `TextInput` | Collects pressed keys into a line (save name); Enter / Backspace / Esc are bindings | IApplication, KeyBindings, MessageLog |
| `OpenSaveAction`, `SaveGameAction`, `LoadGameAction`, `EraseAction` | S / V open the save prompt; Enter saves or loads; Backspace erases | GameApplication, GameSerializer, TextInput |

New dependency: `DungeonGame.Game.Saves → Game, Game.Objects, Core, DungeonMapStarter, System.Text.Json`.
Diagrams: [architecture.md](diagrams/architecture.md) (§1a, §1d saves, §5 screens).

#### 6.2.3 Flows

- **Game over:** a key → `KeyBindings.Handle` → `TurnManager.AfterAction()`: status updated; if the
  game goes on and AP is 0, the enemies act and the status is updated again; a new turn starts only
  while the game goes on. If it is over, `GameOverAction` → `ShowResult()` → `GameOverLayer` over the
  menu.
- **Save:** S (menu) or V (map) → `OpenSaveAction` checks there is a running game → `TextInputLayer`
  → Enter → `SaveGameAction` → `GameSerializer.Save` (through a temporary file) → the prompt closes
  and the message goes to the screen below.
- **Load:** L → `TextInputLayer` (lists the saves) → Enter → `LoadGameAction` → `GameSerializer.Load`
  rebuilds the session (`Generator.Assemble`) → `StartSession` → the map. A failure keeps the prompt
  open and changes nothing.

#### 6.2.4 Trade-offs

*(Noted by Claude during the session; Illa to confirm or add his own.)*

- **The terrain comes from the seed**, not from the file: smaller saves and no change to the
  starter's `Map`, but a save depends on the generator staying the same (the save has a format
  version). GameDesign §7 #20.
- **No help while typing a name**: H is a letter there; the key hints are shown instead.
  GameDesign §7 #3.
- **Menu actions depend on the concrete `GameApplication`** (`StartSession`, `ShowGame`,
  `ShowResult`), not on an interface: simpler, but these actions can't be used with another
  application.
- **`GameApplication` builds every screen and binding**, so it grows with every new screen.

## 7. Decision log

| # | Date | Decision | Alternatives considered | Reason | Decided by |
|---|---|---|---|---|---|
| 1 | 2026-10-23 | Commands resolved via `Dictionary<string, IFunction>`; each command validates and executes itself. **Superseded by 16.** | *(fill in: e.g. switch/case on the input string)* | *(fill in)* | Illa Prykhodko |
| 2 | 2026-10-23 | The application owns the game; screens are layers in a `LayerStack`; the top layer is rendered | — | "A layer is a screen instance for the game (different layers for main gameplay, inventory on top)" | Andrii Klykavka |
| 3 | 2026-10-23 | `OnRender(Window)`: the layer draws itself into the window | — | "Game objects decide on implementation" | Andrii Klykavka |
| 4 | 2026-10-23 | `Event` with `IsHandled`; generic `EventDispatcher.Dispatch<TEvent>` | — | `IsHandled` "to check if the event is handled on the layer"; the dispatcher is "responsible for all commands across the system" | Andrii Klykavka |
| 5 | 2026-10-23 | Single keys that act instantly; no typed commands | Typed commands as in the README; keys as shortcuts on top of typed commands (suggested by Claude) | — (conflict with the README recorded in GameDesign §7) | Andrii Klykavka |
| 6 | 2026-10-23 | Render only when requested, not on every key | Render every pass; keep line input (options listed by Claude) | — (chosen from Claude's options; the problem Claude raised: with one event per key the map would reprint on every keystroke) | Andrii Klykavka |
| 7 | 2026-10-23 | Only the top layer is updated and rendered; a covered game screen is paused | A Running / Stopped flag on the game layer (Andrii's earlier idea) | "Since the game is simple, only the top layer will execute OnUpdate, OnRender" | Andrii Klykavka |
| 8 | 2026-10-23 | Game data in a `GameSession` owned by `GameApplication` | An invisible `GameLayer` at the bottom of the stack that owns the data and filters access (Andrii's earlier idea) | "A GameState object in Application is a better choice" (after Claude pointed out the layer would never render) | Andrii Klykavka |
| 9 | 2026-10-23 | `IApplication` + generic abstract `Application` + `GameApplication` | Loop inside `GameApplication` | The loop stays "general"; `Core` doesn't depend on the game (location of the interface suggested by Claude) | Andrii Klykavka |
| 10 | 2026-10-23 | Map objects hold basic operations on themselves; rules that combine them are `IAction`s, created once and bound to keys | — | "How exactly that functionality is combined is a separate task, in Actions" | Andrii Klykavka |
| 11 | 2026-10-23 | AP and turns in `TurnManager`, not in `Player` | AP fields in `Player` (Andrii's first draft) | "It is somewhat more than the player entity" | Andrii Klykavka |
| 12 | 2026-10-23 | `TurnManager.AfterAction()` requests the redraw for actions that change the screen | The layer requests the render itself | "So rendering leaves the [layer's] life cycle" | Andrii Klykavka |
| 13 | 2026-10-23 | `AttackAction` calls `target.ConsumeDamage(...)` | `Entity.Attack(target)` deals the damage itself (options listed by Claude) | "That is more correct" | Andrii Klykavka |
| 14 | 2026-10-23 | `ZLayer` and `Rigidity` fixed per class; raw attack ("attack with fists") instead of a weapon for enemies | Values per instance; a weapon object for enemies | — | Andrii Klykavka |
| 15 | 2026-10-23 | `ILayer.IsTransitive`, default `false` | Every layer marks every key as handled; events to the top layer only (options listed by Claude) | — (the problem Claude raised: a key the top screen doesn't use would reach the screen below) | Andrii Klykavka |
| 16 | 2026-10-23 | Remove `CommandHandler` (and the draft command layer) | Keep it next to the key bindings | "It is not needed now, I will rework it later" | Andrii Klykavka |
| 17 | 2026-10-23 | Checkpoint scope: enemies don't act, AP only on the game screen | Enemy turns at the checkpoint | — | Andrii Klykavka |
| 18 | 2026-11-03 | Enemy turn is an action (`EnemyTurnAction`) run by `TurnManager` | Logic in `TurnManager`; `Enemy.TakeTurn()` | It fits our architecture best: game logic lives in actions. | Bohdan Hupalo |
| 19 | 2026-11-03 | Screens, not actions, call `TurnManager.AfterAction()` | Actions write their own message to the log | Actions shouldn't control the turn cycle. They should only do their action and return a result. | Bohdan Hupalo |
| 20 | 2026-11-03 | Enemy kinds as `EnemyType` records | More fields in `Enemy`; subclasses per kind | We don't blow up the constructor, and we don't make subclasses we don't need. | Bohdan Hupalo |
| 21 | 2026-11-03 | Entity applies damage modifiers itself (`DamageReceived`) | Each action computes the modifier | The player takes no magic damage now, but that doesn't mean it never will. Computing it in each action looks like a hack. | Bohdan Hupalo |
| 22 | 2026-11-03 | Shared base `DamageAction` for attack, bolt, scroll | Copy of `AttackAction`; one parametrised `AttackAction` | No duplicated code, and a clear split. | Bohdan Hupalo |
| 23 | 2026-11-03 | Magic bolt hits only the adjacent tile | Bolt flies to the first wall (tried, dropped) | A bolt that flies to the first wall was way too overpowered. | Bohdan Hupalo |
| 24 | 2026-11-03 | Pickup is an action (`PickupAction`) | `Player.PickUp(map)`; `Inventory.TakeFrom(map)` | We do everything through actions. Depending on four objects is not the end of the world. | Bohdan Hupalo |
| 25 | 2026-11-03 | Inventory cursor shared with actions; one key path `KeyBindings.Handle` | `IItemAction.Execute(item)`; logic inside the layer | So there is only one key pipeline. | Bohdan Hupalo |
| 26 | 2026-11-03 | Equip/drop cost 1 AP; scroll with no target is kept (README, GameDesign #16, #17) | Free equip/drop; scroll always consumed | Follow the assignment. | Bohdan Hupalo |
| 27 | 2026-11-03 | Wait discards AP; the turn still ends only in `AfterAction` | Spend AP in a loop; separate `EndTurn()` | One place where the turn changes, no hacks. | Bohdan Hupalo |
| 28 | 2026-11-03 | The main menu is one more layer (`MainMenuLayer`), pushed first, at the bottom of the stack | — | "Simply one more layer in the layer stack; at the start it is pushed first" | Illa Prykhodko |
| 29 | 2026-11-03 | Menu commands are separate `IAction`s bound in `KeyBindings` | — | "A structure like the commands we have in the game itself" | Illa Prykhodko |
| 30 | 2026-11-03 | Esc on the map returns to the menu; the game stays in memory | Esc quits (checkpoint) | "Return to the menu, not close the game completely" | Illa Prykhodko |
| 31 | 2026-11-03 | Status (`GameState`) stored separately in the session, updated after the player's action and after the enemies' turn; at the end every layer closes and the result is shown | — | "Compute the status right after the player's move and the enemies' move"; "the state must be stored separately" | Illa Prykhodko |
| 32 | 2026-11-03 | Screens of a session are rebuilt for every new or loaded session | Refill the old session in place | Actions hold the session's objects (risk raised by Claude before the menu was written) | Illa Prykhodko (proposed by Claude) |
| 33 | 2026-11-03 | `GameOverAction` given to `TurnManager`; `GameOverLayer` over the menu, Esc → menu | Result as a menu message | — | Illa Prykhodko (proposed by Claude) |
| 34 | 2026-11-03 | A separate `GameSerializer` writes a snapshot of the whole game; one file per save in `saves/` | — | "Just a snapshot of everything on the map"; "every game is a separate file" | Illa Prykhodko |
| 35 | 2026-11-03 | The terrain is regenerated from the saved seed, not stored | Store the tiles (needs a way to build the starter's `Map`) | Keeps the starter unchanged; risk recorded in GameDesign §7 #20 | Illa Prykhodko (proposed by Claude) |
| 36 | 2026-11-03 | Text input is a separate layer (`TextInputLayer`) that stores the pressed keys | An `InputState` flag (GameDesign rev 6) | "Just a separate layer that stores the pressed keys to get the text" | Illa Prykhodko |
| 37 | 2026-11-03 | S saves from the menu, L loads, V saves from the map | S lists saves (GameDesign rev 6) | "V: the only one of these that is not in the menu but on the map" | Illa Prykhodko |
| 38 | 2026-11-03 | Hotfix: unknown keys report an error; save-folder access errors are reported, not thrown | — | README: invalid commands report errors; failures preserve the game and saves (found by Claude) | Illa Prykhodko |
