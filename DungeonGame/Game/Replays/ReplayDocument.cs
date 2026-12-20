namespace DungeonGame.Game.Replays;

/// <summary>
/// What a replay is created with. A fork (R5) also has the replay it was taken over from,
/// <paramref name="ParentId"/>, and the step it was taken over at, <paramref name="ForkAt"/>; both are <c>null</c>
/// for a replay that is not a fork.
/// </summary>
public sealed record ReplayMetadata(int Seed, string Difficulty, string GameId, string? ParentId = null, int? ForkAt = null);

/// <summary>
/// One recorded command: its number in the replay (from 1), its type, the command as JSON, and the SHA-256 of
/// <paramref name="JsonPayload"/>, so a store can tell a repeated command from a different one.
/// </summary>
public sealed record ReplayCommand(int Seq, string Type, string JsonPayload, string Hash);

/// <summary>Commands numbered <paramref name="FromSeq"/>, <paramref name="FromSeq"/> + 1, … in order.</summary>
public sealed record CommandBatch(int FromSeq, IReadOnlyList<ReplayCommand> Commands);

/// <summary>
/// How a replay ended: the number of its last command, the final state as JSON, and the hash of the fields of the
/// state that a playback compares (not the game id, the messages or the commands). <paramref name="Snapshots"/> are
/// the states the recorder took every N commands while the game was played (R6), for a store that keeps them.
/// </summary>
public sealed record ReplayCompletion(int FinalSeq, string FinalStateJson, string FinalStateHash, IReadOnlyList<ReplaySnapshot>? Snapshots = null);

/// <summary>The state after the first <paramref name="Step"/> commands, as JSON, kept in a replay file (version 2).</summary>
public sealed record ReplaySnapshot(int Step, string StateJson);

/// <summary>
/// A whole replay. <paramref name="Completion"/> is <c>null</c> while the replay is not finished.
/// <paramref name="Snapshots"/> are the states a replay file keeps (version 2), ready restore points for watching it;
/// none for other replays.
/// </summary>
public sealed record ReplayDocument(
    ReplayId Id,
    ReplayMetadata Metadata,
    IReadOnlyList<ReplayCommand> Commands,
    int LastSeq,
    ReplayCompletion? Completion,
    IReadOnlyList<ReplaySnapshot>? Snapshots = null);
