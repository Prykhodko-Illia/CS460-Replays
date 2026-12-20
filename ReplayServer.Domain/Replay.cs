using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ReplayServer.Domain;

/// <summary>
/// What a replay is created with. A fork also has the replay it was taken over from, <paramref name="ParentId"/>,
/// and the step, <paramref name="ForkAt"/>; both are <c>null</c> for a replay that is not a fork.
/// </summary>
public sealed record ReplayMetadata(int Seed, string Difficulty, string GameId, string? ParentId = null, int? ForkAt = null);

/// <summary>
/// One command: its number (from 1), its type and the command as JSON, which the server never reads, and the
/// SHA-256 of <paramref name="JsonPayload"/> (lower-case hex), which it checks.
/// </summary>
public sealed record ReplayCommand(int Seq, string Type, string JsonPayload, string Hash);

/// <summary>How a replay ended: the number of its last command and the final state, as the game sent it.</summary>
public sealed record ReplayCompletion(int FinalSeq, string FinalStateJson, string FinalStateHash);

/// <summary>
/// One recorded game. It keeps the numbering of its commands: they are appended in batches; a batch whose
/// commands are already stored with the same hashes adds only what is new (a repeat adds nothing); a batch that
/// starts after the next number (a gap), or that has another command under a stored number, is refused, and so is
/// anything appended after <see cref="Complete"/>. It does not know the game rules: a command is text and a hash.
/// </summary>
public sealed class Replay
{
    private readonly List<ReplayCommand> commands = new();

    private Replay(string id, ReplayMetadata metadata)
    {
        Id = id;
        Metadata = metadata;
    }

    public string Id { get; }

    public ReplayMetadata Metadata { get; }

    public IReadOnlyList<ReplayCommand> Commands => commands;

    /// <summary>The number of the last stored command; 0 when there is none.</summary>
    public int LastSeq => commands.Count;

    /// <summary><c>null</c> while the replay is not finished.</summary>
    public ReplayCompletion? Completion { get; private set; }

    /// <summary>A new, empty replay.</summary>
    public static Result<Replay> Create(string id, ReplayMetadata? metadata)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        return Validate(metadata) is { } error
            ? Result<Replay>.Failure(error)
            : Result<Replay>.Success(new Replay(id, metadata!));
    }

    /// <returns>Why a replay cannot be created with <paramref name="metadata"/>, or <c>null</c>.</returns>
    public static ReplayError? Validate(ReplayMetadata? metadata)
    {
        if (metadata is null || string.IsNullOrWhiteSpace(metadata.Difficulty) || string.IsNullOrWhiteSpace(metadata.GameId))
            return ReplayError.Invalid("A replay needs a seed, a difficulty and a game id.");
        if (string.IsNullOrWhiteSpace(metadata.ParentId) != metadata.ForkAt is null)
            return ReplayError.Invalid("A fork needs both parentId and forkAt; a replay that is not a fork has neither.");
        if (metadata.ForkAt < 0)
            return ReplayError.Invalid($"forkAt is {metadata.ForkAt}; steps start at 0.");
        return null;
    }

    public AppendResult Append(int fromSeq, IReadOnlyList<ReplayCommand>? batch)
    {
        if (Completion is not null)
            return AppendResult.Refused(new ReplayError(ReplayErrorCode.Conflict,
                $"Replay {Id} is completed: nothing can be appended to it.", LastSeq: LastSeq));
        if (Invalid(fromSeq, batch) is { } invalid)
            return AppendResult.Refused(ReplayError.Invalid(invalid, LastSeq));
        if (fromSeq > LastSeq + 1)
            return AppendResult.Refused(new ReplayError(ReplayErrorCode.Conflict,
                Missing(LastSeq + 1, fromSeq - 1),
                ExpectedFromSeq: LastSeq + 1, LastSeq: LastSeq, Conflict: ConflictType.Gap));
        if (batch!.FirstOrDefault(command => command.Seq <= LastSeq && !SameHash(commands[command.Seq - 1].Hash, command.Hash)) is { } other)
            return AppendResult.Refused(new ReplayError(ReplayErrorCode.Conflict,
                $"Command {other.Seq} is stored with other content.",
                LastSeq: LastSeq, ConflictSeq: other.Seq, Conflict: ConflictType.Mismatch));

        var added = batch!.Where(command => command.Seq > LastSeq).ToList();
        commands.AddRange(added);
        return new AppendResult(true, added.Count == 0, LastSeq, null);
    }

    /// <summary>Finishes the replay. The same completion again is a success; another one is a conflict.</summary>
    public CompleteResult Complete(ReplayCompletion? completion)
    {
        if (completion is null || string.IsNullOrWhiteSpace(completion.FinalStateHash) || !IsJson(completion.FinalStateJson))
            return CompleteResult.Refused(ReplayError.Invalid("A completion needs the final number, the final state as JSON and its hash.", LastSeq));
        if (Completion is { } stored)
        {
            var same = stored.FinalSeq == completion.FinalSeq && SameHash(stored.FinalStateHash, completion.FinalStateHash) &&
                       JsonNode.DeepEquals(JsonNode.Parse(stored.FinalStateJson), JsonNode.Parse(completion.FinalStateJson));
            return same
                ? new CompleteResult(true, stored.FinalSeq, null)
                : CompleteResult.Refused(new ReplayError(ReplayErrorCode.Conflict,
                    $"Replay {Id} is already completed with another final state.",
                    LastSeq: LastSeq, ConflictSeq: completion.FinalSeq, Conflict: ConflictType.Mismatch));
        }
        if (completion.FinalSeq > LastSeq)
            return CompleteResult.Refused(new ReplayError(ReplayErrorCode.Conflict,
                $"The replay ends at command {completion.FinalSeq}, but only {LastSeq} are stored.",
                ExpectedFromSeq: LastSeq + 1, LastSeq: LastSeq, Conflict: ConflictType.Gap));
        if (completion.FinalSeq < LastSeq)
            return CompleteResult.Refused(new ReplayError(ReplayErrorCode.Conflict,
                $"The replay ends at command {completion.FinalSeq}, but {LastSeq} are stored.",
                LastSeq: LastSeq, ConflictSeq: completion.FinalSeq, Conflict: ConflictType.Mismatch));

        Completion = completion;
        return new CompleteResult(true, LastSeq, null);
    }

    /// <summary>The SHA-256 of <paramref name="text"/> as UTF-8, in lower-case hex: how the game hashes a command.</summary>
    public static string Sha256(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    /// <returns>Why the batch is invalid, or <c>null</c>.</returns>
    private static string? Invalid(int fromSeq, IReadOnlyList<ReplayCommand>? batch)
    {
        if (batch is not { Count: > 0 })
            return "The batch has no commands.";
        if (fromSeq < 1)
            return $"fromSeq is {fromSeq}; numbers start at 1.";
        for (var i = 0; i < batch.Count; i++)
        {
            var command = batch[i];
            if (command is null || string.IsNullOrWhiteSpace(command.Type) || command.JsonPayload is null || command.Hash is null)
                return $"Command {fromSeq + i} is incomplete.";
            if (command.Seq != fromSeq + i)
                return $"Command {i + 1} of the batch has number {command.Seq}, not {fromSeq + i}.";
            if (!SameHash(command.Hash, Sha256(command.JsonPayload)))
                return $"The hash of command {command.Seq} does not match its payload.";
        }
        return null;
    }

    private static bool SameHash(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private static bool IsJson(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;
        try
        {
            JsonNode.Parse(text);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static string Missing(int first, int end) =>
        (first == end ? $"Command {first} is missing" : $"Commands {first}–{end} are missing") + $": the next one expected is {first}.";
}
