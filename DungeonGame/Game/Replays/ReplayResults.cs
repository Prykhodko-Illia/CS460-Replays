namespace DungeonGame.Game.Replays;

public enum ReplayErrorCode
{
    NotFound,
    Conflict,
    InvalidBatch,
    Unavailable,
}

/// <summary>What kind of <see cref="ReplayErrorCode.Conflict"/> it is.</summary>
public enum ConflictType
{
    /// <summary>The batch starts after the next expected number.</summary>
    Gap,

    /// <summary>A command with a number already stored has another hash, or the final number does not match.</summary>
    Mismatch,
}

/// <summary>
/// Why a store refused. The numbers and <paramref name="Conflict"/> are set only where they mean something
/// (e.g. <paramref name="ExpectedFromSeq"/> for a gap), otherwise <c>null</c>.
/// </summary>
public sealed record ReplayError(
    ReplayErrorCode Code,
    string Message,
    int? ExpectedFromSeq = null,
    int? LastSeq = null,
    int? ConflictSeq = null,
    ConflictType? Conflict = null);

/// <param name="IsDuplicate">Every command of the batch was already stored: nothing was added.</param>
/// <param name="LastSeq">The number of the last stored command.</param>
public sealed record AppendResult(bool Ok, bool IsDuplicate, int LastSeq, ReplayError? Error);

public sealed record CompleteResult(bool Ok, int FinalSeq, ReplayError? Error);

public sealed record StoreResult<T>(bool Ok, T? Value, ReplayError? Error);
