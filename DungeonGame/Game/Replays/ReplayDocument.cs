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
/// state that a playback compares (not the game id, the messages or the commands).
/// </summary>
public sealed record ReplayCompletion(int FinalSeq, string FinalStateJson, string FinalStateHash);

/// <summary>A whole replay. <paramref name="Completion"/> is <c>null</c> while the replay is not finished.</summary>
public sealed record ReplayDocument(
    ReplayId Id,
    ReplayMetadata Metadata,
    IReadOnlyList<ReplayCommand> Commands,
    int LastSeq,
    ReplayCompletion? Completion);
