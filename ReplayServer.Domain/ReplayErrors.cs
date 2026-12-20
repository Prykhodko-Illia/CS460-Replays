namespace ReplayServer.Domain;

public enum ReplayErrorCode
{
    NotFound,
    Conflict,
    InvalidBatch,
}

/// <summary>What kind of <see cref="ReplayErrorCode.Conflict"/> it is.</summary>
public enum ConflictType
{
    /// <summary>The batch starts after the next expected number, or the final number is beyond the last command.</summary>
    Gap,

    /// <summary>A command with a number already stored has another hash, or the final number or state does not match.</summary>
    Mismatch,
}

/// <summary>
/// Why a request was refused. The numbers and <paramref name="Conflict"/> are set only where they mean something
/// (e.g. <paramref name="ExpectedFromSeq"/> for a gap), otherwise <c>null</c>.
/// </summary>
public sealed record ReplayError(
    ReplayErrorCode Code,
    string Message,
    int? ExpectedFromSeq = null,
    int? LastSeq = null,
    int? ConflictSeq = null,
    ConflictType? Conflict = null)
{
    public static ReplayError NotFound(string id) => new(ReplayErrorCode.NotFound, $"There is no replay {id}.");

    public static ReplayError Invalid(string message, int? lastSeq = null) => new(ReplayErrorCode.InvalidBatch, message, LastSeq: lastSeq);
}

/// <summary>A value, or why there is none.</summary>
public sealed record Result<T>(bool Ok, T? Value, ReplayError? Error)
{
    public static Result<T> Success(T value) => new(true, value, null);

    public static Result<T> Failure(ReplayError error) => new(false, default, error);
}

/// <param name="IsDuplicate">Every command of the batch was already stored: nothing was added.</param>
/// <param name="LastSeq">The number of the last stored command.</param>
public sealed record AppendResult(bool Ok, bool IsDuplicate, int LastSeq, ReplayError? Error)
{
    public static AppendResult Refused(ReplayError error) => new(false, false, error.LastSeq ?? 0, error);
}

public sealed record CompleteResult(bool Ok, int FinalSeq, ReplayError? Error)
{
    public static CompleteResult Refused(ReplayError error) => new(false, error.LastSeq ?? 0, error);
}
