# DECISIONS


## R1

### Done 
* The game reads and writes replays through `IReplayStore`, so `Model` and `GameSession` do not know about files or HTTP
* There are two main stores: `FileReplayStore` and `HttpReplayStore`
* The composition root picks the store from a CLI option

### Alternative rejected and why
GameSession directly writes in file. 

Rejected because it would create more dependenices for the GameSession and also would break SR principle


## R2

### Done 
* There is a small ASP.NET Core minimal API as a Clean Architecture
* Endpoints: `POST /replays` creates a replay and returns its ID, `POST /replays/{id}/commands` appends commands in batches with `fromSeq`, and `GET /replays/{id}` returns the replay
* Duplicate batches do not add commands twice
* Batches with a gap are rejected with a clear error, and the client can recover

### Alternative rejected and why
Server takes full file and rewrites it then, instead batches with `FromSeq`. 

Rejected: It would taske much more time and resources: for every syncronisation - whole file should be rewritten. Also, it is harder to control and compare full image

## R3

### Done 
* `OfflineReplayStore` wraps `IReplayStore` so the game can keep working offline
* Pending actions are saved in `ReplayQueue` (JSONL) with retries and dead-lettering
* `IReplayIdMappingStore` maps temporary `local-...` IDs to server IDs


### Alternative rejected and why
Logic directly inside `HttpReplayStore` instead Decorator. 

Rejected because SR principle again is violated. As well, more exact logic will be created inside, which is not good. It would be hard to migrate from http to other implementation.

## R4

### Done 
* `ReplayNavigator` in `DungeonGame/Replays/` handles moving through a replay
* Snapshots are taken every `N` steps (`--snapshot-interval`, default `10`) and kept in `SnapshotCache` in memory
* Controls in both UIs: Left and Right arrows step, `G` jumps to `k`, `H` opens help

### Alternative rejected and why
Snapshot after every step. 

Rejected because it takes more resources and such number of snapshot actully is not needed.

## R5

### Done 
* Pressing `R` in `ReplayOverlayScreen` lets the player take control at step `k`
* `ReplayRecorder.StartForkAsync()` creates a new replay with a new `GameId`, `ParentId`, and `ForkAt = k`
* After `R`, game keys unlock, recording moves to the new branch

### Alternative rejected and why
Storing fork as file containing new commands and reference to the parent. 

Rejected as it makes it more complicated while loading or validating. Also, in that scenario broken or missed parent file would break all childs as well, making it not reliable.

## R6

### Done 
* `FileReplayStore.Complete` writes finished replays in version 2 with `snapshots` and optional `parentId` and `forkAt`
* No changes for HTTP
* Old v1 files stay untouched on disk and updated in memory with `ReplayFormatTransformer` on read
* Unknown versions or broken v2 files return a clear error instead of crashing the game

### Alternative rejected and why
Overwrite legacy v1 files on disk to v2 on first open

Cahnging existing replays would change its expected represantation which may lead to failure later. As well, it may be corrupted. Taking them as read-only and then update on the read is much more better option.