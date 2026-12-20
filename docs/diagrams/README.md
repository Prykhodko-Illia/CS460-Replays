# Diagrams

## Target structure, R1 and R2 (2026-12-20, before the main work)

![Hand-drawn target structure for R1 and R2](2026-12-20_target-structure_r1-r2_hand-drawn.jpg)

**Drawn by hand by Illia Prykhodko.** The text below only writes down Illia's own explanation of the drawing from
the AI chat; it was typed and translated into English by Claude, which added no design to it.
R3–R6 are not on this drawing yet.

**How to read the arrows**

- **Solid line:** a dependency.
- **Dashed line:** *not* a dependency. It shows what is used at run time, through the interface.

**R1, the client**

- `IReplayStore` is an interface; `HTTPReplayStore` and `FileReplayStore` implement it.
- A command-line argument chooses the implementation: `http` or `file`. With any other value the game does not start.

**R2, the server**

- Presentation: the `/replays` endpoints given in the assignment.
- Application: Create / Append / Get, and the `IReplayRepository` interface.
- Infrastructure: the implementation of `IReplayRepository`.
- Domain: `Replay`.

### Clarified by Illia after the drawing (same day)

The photo is unchanged; where it differs, this list is newer.

- `ReplayRecorder` calls `IReplayStore`. `GameSession` does not depend on writing or reading replays (the drawing
  shows an arrow from it to the interface).
- Without the option the game uses the file store. The server address is a separate option, localhost by default.
- The implementations are chosen and created in the composition root: on the client from the command-line argument,
  on the server in its `Program.cs`.
- `Replay` (Domain) checks the sequence. The Append use case (Application) loads the replay through
  `IReplayRepository`, calls its append and saves the state.
- The server does not know the game's command types, so an unknown command alone is not a 400.

| Status | When |
|---|---|
| 404 | Unknown id |
| 409 | Sequence gap: `fromSeq` is greater than the last number plus 1. Sequence conflict: the other sequence problems. The body names the problem and the expected number |
| 400 | `fromSeq` below 1, invalid JSON, no commands |
| 5xx | Problems of the server itself |

An exact repeat of a batch is accepted and not duplicated. After "same number, different content" the client creates
a new replay; the old one does not change. Two requests for one replay at the same time are handled one after another
(a lock on that replay).

- The server compares hashes of the JSON: the same hash means a repeat, which is not written again.
- `IReplayStore` also has Complete, with the final sequence number and the final state. `FileReplayStore` appends the
  batches to a draft and Complete finalizes it. The server gets one more route, `POST /replays/{id}/complete`, and
  still does not know the game rules. A final number that does not match the last command is a gap or a conflict.
- The link between a game id and its replay id is kept in a local map.
- After a conflict the HTTP client creates a new replay; with files a separate file is created.
- All methods of `IReplayStore` are asynchronous (`Task`). The interface is placed next to `ReplayRecorder`.
- `--replay` takes a file path with the file store and a replay id with the HTTP store.
- A batch that overlaps commands already stored is accepted when their hashes match; only the new commands are
  added. Each command has its own hash.
- Complete is called after `ActionFinished` of the session's final event. No Append after Complete: a loaded save
  goes on in a separate replay.
- `IReplayStore` lives where the game rules are, in `DungeonGame`; `ReplayRecorder` stays in `Replays` and calls it.
  The adapter is still chosen in the composition root.
- Errors are explicit results.

## Target structure, R3 (2026-12-20, before the work on R3)

![Hand-drawn target structure for R3](2026-12-20_target-structure_r3_hand-drawn.jpg)

**Drawn by hand by Illia Prykhodko.** As above, the text only writes down Illia's explanation from the AI chat,
typed and translated into English by Claude.

- `ReplayRecorder` (the game) calls `IReplayStore`. **New:** `OfflineReplayStore` implements `IReplayStore`; it is
  a decorator around `HttpReplayStore`, which it gets in its constructor (the inner store), together with the queue
  and the mapping of local ids to server ids. It lives in `DungeonGame/Replays` and is put together in the
  composition root.
- **Create** makes a temporary client-side replay id at once, marked as local (`local-…`). A mapping store
  (`IReplayIdMappingStore`) keeps two tables: local id → server id, and game id → local id.
- **The queue** holds every operation, Create, Append and Complete, in one shared ordered queue: an Append cannot
  go before its Create, and Complete goes after all the Appends. It is a JSON Lines file in the replays directory.
  An entry is removed only after the server has explicitly confirmed it.
- **Append** puts the commands in the queue and returns success at once (not a duplicate), so the game never waits.
- **A background dispatcher** sends the queue: right after the game starts, when a new entry appears, and on a
  timer. Writing and reading the queue never happen at the same time (a semaphore). It sends in order: Create, the
  Appends by growing `fromSeq`, then Complete.
- When the server is down, or does not have the replay yet, the entry stays in the queue as not synchronized and is
  sent later. Later conflicts are handled by the dispatcher, not by `ReplayRecorder`: an entry with a mismatch or a
  conflict is moved to a separate JSON Lines file for such entries, and nothing more is done for that replay until
  its state is synchronized.

## R4 and R5: decided in the chat before the drawing (2026-12-20)

Illia's answers, written down by Claude; the drawing for R4 and R5 comes next.

- While a replay plays, in both interfaces: **←** one step back, **→** one step forward, **G** opens a number prompt
  to jump to step *k*.
- **R** takes over (first said T, then changed to R): the player gets control at the current step (R5). Until then
  every other key is blocked.
- *N*, how often a snapshot is kept, is a command-line option, `--snapshot-interval`, 10 by default.
- A step back at step 0 and a step forward at the last step do nothing. A *k* outside the replay is an explicit
  error status, and the player is told it cannot be done.
- In a broken replay (a command fails at step *m*) only the steps up to *m* can be reached.

## Target structure, R4 and R5 (2026-12-21, before the work on R4 and R5)

![Hand-drawn target structure for R4 and R5](2026-12-21_target-structure_r4-r5_hand-drawn.jpg)

**Drawn by hand by Illia Prykhodko.** The text writes down Illia's explanation from the AI chat, typed and
translated into English by Claude.

**Correction to the drawing:** on the photo *TakeOver* is written under **G**. Illia changed it afterwards:
**G** opens the number prompt to jump to step *k*, and **R** takes over. (T stays the developer key.)

- The command line gives `--snapshot-interval N` (10 by default) to `ReplayNavigator`.
- **`ReplayNavigator`** (in `DungeonGame/Replays`) moves through a replay: `StepBackward`, `StepForward`, `Seek(k)`
  and `TakeOver`, each returning a result like the store results of R1 and R2 (a navigator result, a take-over
  result); a *k* outside the replay is an explicit `OutOfRange` status. It depends on `GameSerializer`,
  `SnapshotCache` and the `ReplayDocument`.
- **`SnapshotCache`** keeps a snapshot every *N* commands, in memory. Snapshots are taken gradually, while the
  replay is played through, not for the whole replay at once. A snapshot is the state without the list of commands.
- Forward to a near *k* with no snapshot in between: the commands are simply played on. When *k* is far, or a
  snapshot is nearer, the navigator starts from that snapshot. `GameSerializer.Restore` stays as it is; the
  navigator brings the rest up to date after a restore.
- The same state (for the test of every *k*): the fields `ReplayCommands.Differences` compares. The message log is
  cut and rebuilt up to *k*. Achievements are read-only while a replay is watched: watching does not roll back or
  change progress.
- **`ReplayOverlayScreen`** is a screen of its own: it shows step *k* of *n*, the replay's status and the keys.
  Only its keys work while a replay is watched.
- **R** takes over: `ReplayRecorder.StartForkAsync` gets the session, the parent replay's id, the step and the
  metadata, and creates a new replay through `IReplayStore`. The fork is a whole replay with a copy of the commands
  (it plays without its parent). After that the game is an ordinary session, and achievements count for real. A
  finished game cannot be taken over.
- The parent id is the stable replay id: not a path in the file store, the server's id with HTTP. If the parent is
  still `local-…` in the queue (R3), the local id is written and replaced by the server's after it is synchronized.
- The server lists the forks: `GET /replays/{id}/forks`, a use case for it, and `IReplayRepository.GetForksAsync`.
- Added later by Illia (2026-12-21): **H** works on the replay screen too, as on every screen; it lists the replay
  screen's keys, and Esc comes back.

## Target structure, R6 (2026-12-21, before the work on R6)

![Hand-drawn target structure for R6](2026-12-21_target-structure_r6_hand-drawn.jpg)

**Drawn by hand by Illia Prykhodko.** The text writes down Illia's explanation from the AI chat, typed and
translated into English by Claude.

- `--snapshot-interval N` reaches `FileReplayStore.Complete`, which writes version 2 through `ReplayFile.Write`:
  `version = 2`, `parentId`, `forkAt` and the snapshots, every *N* commands. Only `FileReplayStore.Complete` writes
  version 2; drafts stay without a version field.
- Version 2 needs `version`, `gameId`, `seed`, `commands`, `final`, `difficulty` and `snapshots`; `parentId` and
  `forkAt` are there only in a fork.
- A version 1 file goes through **`ReplayFormatTransformer`**, which turns it into version 2, then `ReplayFile.Read`;
  a version 2 file goes to `ReplayFile.Read` directly. Old files are not rewritten. An unknown version does not
  crash the game: it shows a clear error that the replay cannot be loaded.
- `ReplayFile.Read` gives a `ReplayDocument`, which goes on to the replay timeline: the navigator loads the file's
  snapshots into `SnapshotCache` as ready restore points; when the file's step differs from `--snapshot-interval`,
  it starts from the ready ones and caches the missing ones on the way.
- HTTP does not change: R6 is only about the file format.
- Tests: the three version 1 replays read and give the right state at every step; a written version 2 file is
  checked for its metadata (`parentId`, `forkAt`), its snapshots, and the same state at every *k*.
- Decided by Illia afterwards (2026-12-21): **`ReplayRecorder` takes the snapshots** every *N* commands while the
  game is played and passes them in `ReplayCompletion`, so `FileReplayStore.Complete` can write them.
