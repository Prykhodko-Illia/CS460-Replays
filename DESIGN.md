# Design

<!-- Write this file yourselves. Keep it short: the reader is a reviewer who knows the task. -->

## Starting point

- Repository: https://github.com/CS460-Software-Architecture-2026/assignment-i-ooo-leg-tinkoff
- Commit: `09ec3ea7e7e6cb15f2e40938cb67dd7f1f37e8ec` (final `main` of Assignment 1)

## Diagram

- Target structure, made by hand before the main work: [docs/diagram.png](docs/diagram.png)
- Current structure (requirements 1–7), generated: [docs/images/architecture.png](docs/images/architecture.png)

## Structure and dependencies

MVC with a passive Model. Every dependency points towards the Model, and the Model depends only on `Messages`
(plain records). Nothing in the Model knows a screen, a listener, the log or analytics.

| Block | Responsibility | Depends on |
|---|---|---|
| `Core` | Main loop, layer stack, key events, `IView` / `IScreenController`, `ClassFactory<T>`, `ModFolder` | nothing |
| `Messages` | Message records (what happened, no words) and `MessageLog` | nothing |
| `Game` (Model) | The rules: `GameSession`, `GameHandler` (every player action), turns, combat, enemies, items, saves; the event bus `GameEvents` | Messages |
| Listeners: `Achievements`, `Quests`, `Statistics`, `Logging`, `Analytics`, `Profile` | React to game events; their per-game state lives in `GameSession` | Game, Messages |
| `Views`, `Gui` | Draw the Model and the screen state; choose the words for messages | Core, Game, Messages, read-only listener data |
| `Controller` | Keys → actions, navigation, every screen, the composition root `GameApplication` | everything |
| `Dungeon.Mods` | Example mod (separate project) | the game; the game never references it |

Game rules live in one place: an action (`IAction`) is one line that calls one `GameHandler` operation, so
both interfaces play by the same rules. The Model never calls the application: it publishes what happened
on `GameEvents`, and the controller subscribes (e.g. `GameEnded` → result screen).

## Interfaces: input and loop

MVC: views read the Model directly and never write it; `KeyBindings` maps a key to an action; the screen's
controller runs it. We did not use MVP because the Model is already easy to read, so a separate Presenter
would be overkill. The loop is different between UIs: the console waits for a key press and blocks, while
Raylib must draw every frame and cannot wait. Each UI has its own loop host (`IPlatform`: `Window`,
`RaylibWindow`); the game logic doesn't know which one is running. Both UIs share the same screens (built by
`Controller/Screens`, one class each) and differ only in `IScreens` (`ConsoleScreens`, `GuiScreens`).

## Object creation and wiring

No DI library (rule 5). `Program` reads the command line (`StartupOptions`) and creates the two things that
depend on it: the `Log` and `GameAnalytics`. `GameApplication` is the **composition root**: it creates every
other object by hand, in one constructor (one `GameEvents` bus for the application, generator, saves,
profile, trackers, listeners, navigation, screens), and makes **every bus subscription in one method,
`Subscribe`, in the order the listeners hear an event**: log, scorecard, quests, achievements, analytics,
navigation. Achievements and quests are found by reflection: `ClassFactory<T>` creates every non-abstract
subclass in the game's assembly and in the mods' assemblies (`ModFolder` loads `mods/*.dll`), filling the one
public constructor's parameters from a dictionary of services. No list or registration code.

### Services a mod may request

A mod's achievement or quest asks for any of these in its constructor, in any number and order.

| Service | What it gives |
|---|---|
| `GameEvents` | The game's event bus (the base classes already subscribe through it) |
| `PlayerProfile` | The achievements unlocked by the player |
| `Log` | The application's log (`Debug`, `Info`, `Warning`, `Error`) |
| `ScorecardKeeper` | Player statistics: `Current` is the scorecard of the game being played (`Stat` names its counts) |
| `GameAnalytics` | `Track(eventType, properties)`: send a usage event |

## Patterns

### Strategy(IEnemyBehavior)

- **Problem:** All enemies moved the same way inside EnemyTurnAction. Adding archer, mimic, and freeze would create a lot of ifs.
- **Main idea:** Each enemy type holds its own way to act
- **How it is implemented here:** IEnemyBehavior in Game/Behaviors/, with WalkBehavior, ArcherBehavior, SlimeBehavior, and MimicBehavior, stored in EnemyType.Behavior
- **Limitations and risks:** One behavior object is shared by all enemies of the same type, so per-enemy state (IsHidden, frozen) must stay in Enemy, not in the behavior.

### Composition

- **Problem:** Archer and slime also need normal walking, and we do not want to copy-paste that code from normal enemies
- **Main idea:** Instead of inheritance, ArcherBehavior and SlimeBehavior hold a WalkBehavior inside and call it when they need to walk.
- **How it is implemented here:** ArcherBehavior and SlimeBehavior wrap WalkBehavior
- **Limitations and risks:** They depend on WalkBehavior directly (including its extra helpers), not just on IEnemyBehavior

### Screen Factory

- **Problem:** Console and window need different screens and different loops, while the game logic must stay the same.
- **Main idea:** Keep one shared screen stack and game logic, and swap the loop host and screen factory per UI.
- **How it is implemented here:** IScreens with ConsoleScreens and GuiScreens, the loop host is IPlatform with Window(console) and RaylibWindow
- **Limitations and risks:** Only the map is graphical in the window. Inventory, help, menu, achievements and quests are console text drawn inside the window; Raylib's font has only ASCII, so `GuiText` draws ★ ✓ ✗ as `*` `+` `-`.

### Command (IAction)

- **Problem:** Before the refactor every action ran the turn itself (template method inside the action), so the actions touched the whole Model and the view saw the controller.
- **Main idea:** A key runs a small command object; the rule it triggers lives in the Model.
- **How it is implemented here:** `Controller/Actions/*Action : IAction`, bound to keys in `KeyBindings`; each game action calls one `GameHandler` operation (`Attack()`, `PickUp()`…), which applies the rule, logs its message, calls `TurnManager.AfterAction()` and publishes `ActionFinished`. `KeyBindings.Execute` is the one place every action runs, so the log times them all (`ActionLogger`).
- **Limitations and risks:** Actions are not data (no arguments to record), so replays will need commands as data.

### Observer (GameEvents)

- **Problem:** Achievements, quests, the log, statistics, analytics and the result screen all react to the same things (damage, defeats, turns, the end of the game). Calling them from the rules would make the Model depend on all of them.
- **Main idea:** The Model publishes what happened; whoever cares subscribes.
- **How it is implemented here:** `Game/Events/GameEvents` (`Subscribe<T>`, `Publish`), one bus for the application created in the composition root; `GameEvent` records (`EnemyDefeated`, `TurnStarted`, `GameEnded`, `ActionFinished`…) published by `GameHandler`, `Combat`, `TurnManager`, `GameState`, the behaviours, `Generator` and `GameSerializer`. Listeners follow the current game through `GameCreated` / `GameRestored`. Quests see events only while active (`QuestEvents`).
- **Limitations and risks:** Delivery is synchronous, in subscription order, so the order in `GameApplication.Subscribe` matters (the log first, the scorecard before its readers). An exception in a listener (e.g. a mod) is not isolated and stops the action. The Model never subscribes to itself: rules call each other directly.

### Memento (GameSnapshot)

- **Problem:** A save must restore the whole game, including state the rules never read (achievement progress, quests, statistics), without the Model knowing the file format details or the listeners.
- **Main idea:** The game's state is captured as plain data and restored into a new session.
- **How it is implemented here:** `GameSession` (originator) holds everything a game is, including the listeners' per-game data (`Progress`, `QuestBook`, `Scorecard`); `GameSerializer.Capture/Restore` turns it into `GameSnapshot` (memento, JSON, version 2; version 1 saves still load). The player profile is deliberately not in it.
- **Limitations and risks:** The terrain is regenerated from the seed, so the generator must stay the same for a seed (new items are placed last for that reason). Every new piece of game state needs a snapshot field.

### Factory with constructor injection (ClassFactory)

- **Problem:** Adding an achievement or quest, also from a mod the game doesn't know, must need only a new class, and a class may need game services.
- **Main idea:** Find the classes by reflection and create each with the services its constructor asks for.
- **How it is implemented here:** `Core/ClassFactory<T>` over the game's and the mods' assemblies; one public constructor, parameters filled from the services dictionary built in the composition root; a class that cannot be created, or a duplicate name, is reported in the log and skipped.
- **Limitations and risks:** Mistakes show at start-up, not at compile time; services are matched by exact type.

### Template base classes (Achievement, Quest)

- **Problem:** Every achievement and quest needs the same plumbing: the current game, per-game counters saved with it, unlocking once, completing or failing once.
- **Main idea:** A base class does the plumbing; a subclass says only what to watch and when its condition holds.
- **How it is implemented here:** `Achievement` (`Subscribe`, `Count` / `Ids`, `Unlock`) with `AchievementTracker` (profile, announcement); `Quest` (`Subscribe`, `Progress`, `IsImpossible`, `Complete`, `Fail`, `Reward`) with `QuestTracker` (offer, rewards, failure, announcement). Rewards are the Model's own `Reward` kinds, applied by `GameHandler.Grant`, so a quest never changes the game itself.
- **Limitations and risks:** A mod can only give the three reward kinds the Model knows.

## Option (requirement 10)

<!-- Difficulty, status effects or second language; for difficulty, the table. -->

## Simplifications and decisions

1. Combat is the only place where enemies take damage and die, so sword, scroll, and bomb handle death, slime split, and mimic reveal the same way. Achievements, quests, and the log subscribe to the events it publishes.
2. Mimic reveals on the enemy turn, not right when you step next to it. Otherwise you could never try to pick it up, and Not a Chest would be impossible.
3. A hidden mimic blocks movement because it is still an enemy.
4. A bomb always explodes even with no enemies around (uses the bomb and 1 AP). This differs from the A1 rule where empty targets cost nothing.
5. Bombs are regular items in the inventory column; pressing B uses the first one, because all bombs are the same and there is nothing to choose.
6. FrostScroll is a subclass of Scroll with OnHit, so UseScrollAction has no if on scroll type.
7. The shield reduces physical damage in Player.DamageReceived, because all damage to the player goes through it, so one check works for all enemies.
8. Picking up a shield does not equip it automatically.
9. The window starts right away on a new game. Menu, inventory, help and saves are console text screens drawn inside the window.
10. The game has its own seeded random numbers (`GameRandom`, saved with the game): the same seed gives the same quests, and a loaded game continues the same sequence.
11. Every enemy has an id from a per-game counter (saved), so achievements and quests can tell enemies apart (Golem Breaker, Slime Time, Cold Blood).
12. Achievements and quests are announced after the action (on `ActionFinished`), so the announcement comes after the action's own messages and also reaches the result screen.
13. Every game has two frost scrolls; with one, Cold Blood could never be done. Quest rules in detail: [docs/GameDesign.md](docs/GameDesign.md) §10.
14. Analytics never blocks the game: events are queued and sent by a background task; unsent ones are tried once more at exit for at most two seconds.
15. The log's action line comes after the events the action caused, since its duration is known only at the end.

## Who did what

| Member | Contribution |
|---|---|
| Bohdan Hupalo | Checkpoint (requirements 1–2, architecture diagram) |
| Andrii Klykavka | MVC refactor (GameHandler, NavigationHandler, event bus, composition root, screens), requirements 3–7 (with Claude, see [AI usage](docs/ai_usage/README.md)) |
| Illa Prykhodko | Requirements 8–10: architecture and decisions for replays (GameCommand, recording, ReplayRecorder), developer mode (DeveloperCommand, DeveloperHandler) and difficulty (Difficulty, difficulty screen); implemented with Claude Code (see [AI usage](docs/ai_usage/README.md)); tested both interfaces |
| | |
