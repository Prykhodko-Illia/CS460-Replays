using System.Text.Json;
using System.Text.Json.Nodes;
using DungeonGame.Game.Replays;
using DungeonGame.Game.Saves;

namespace DungeonGame.Replays;

/// <summary>
/// Replays as files in <paramref name="directory"/>. While a replay is recorded, its batches are appended to a
/// draft, <c>&lt;id&gt;.draft.json</c>; <see cref="CompleteAsync"/> writes the replay format, version 2
/// (<see cref="ReplayFile"/>, <c>&lt;id&gt;.json</c>), with the completion's snapshots, and removes the draft. <see cref="GetAsync"/> takes an id or
/// a path to either file; a draft reads as a replay that is not finished. Either way the replay's id is the file's
/// name without its extension, never the path (so a fork's parent id is stable). The numbering rules are the server's:
/// a repeat is not added again, a gap or another command under a stored number is refused.
/// </summary>
public sealed class FileReplayStore(string directory) : IReplayStore
{
    private const string DraftExtension = ".draft.json";
    private const string FinalExtension = ".json";

    private static readonly JsonSerializerOptions DraftOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    private readonly Lock gate = new();

    /// <summary>A draft on disk: what the replay was created with and the commands appended so far.</summary>
    private sealed record Draft(ReplayMetadata Metadata, List<ReplayCommand> Commands);

    public Task<StoreResult<ReplayId>> CreateAsync(ReplayMetadata metadata)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        lock (gate)
            return Task.FromResult(Run(() =>
            {
                Directory.CreateDirectory(directory);
                ReplayId id;
                do id = new ReplayId(Guid.NewGuid().ToString("N")[..8]);
                while (File.Exists(DraftPath(id)) || File.Exists(FinalPath(id)));
                WriteDraft(id, new Draft(metadata, []));
                return new StoreResult<ReplayId>(true, id, null);
            }, error => new StoreResult<ReplayId>(false, null, error)));
    }

    public Task<AppendResult> AppendAsync(ReplayId id, CommandBatch batch)
    {
        ArgumentNullException.ThrowIfNull(id);
        lock (gate)
            return Task.FromResult(Run(() =>
            {
                if (ReadDraft(id) is not { } draft)
                    return Refused(File.Exists(FinalPath(id)) ? Completed(id) : NotFound(id));
                var result = Append(draft.Commands, batch);
                if (result is { Ok: true, IsDuplicate: false })
                    WriteDraft(id, draft);
                return result;
            }, Refused));
    }

    public Task<CompleteResult> CompleteAsync(ReplayId id, ReplayCompletion completion)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(completion);
        lock (gate)
            return Task.FromResult(Run(() =>
            {
                if (ReadDraft(id) is not { } draft)
                    return File.Exists(FinalPath(id)) ? CompleteAgain(id, completion) : Failed(NotFound(id));
                var last = draft.Commands.Count;
                if (completion.FinalSeq > last)
                    return Failed(new ReplayError(ReplayErrorCode.Conflict,
                        $"The replay ends at command {completion.FinalSeq}, but only {last} are stored.",
                        ExpectedFromSeq: last + 1, LastSeq: last, Conflict: ConflictType.Gap));
                if (completion.FinalSeq < last)
                    return Failed(new ReplayError(ReplayErrorCode.Conflict,
                        $"The replay ends at command {completion.FinalSeq}, but {last} are stored.",
                        LastSeq: last, ConflictSeq: completion.FinalSeq, Conflict: ConflictType.Mismatch));

                var commands = draft.Commands.Select(ReplayCommands.ToGame).ToList(); // InvalidDataException: refused
                var final = ReplayCommands.FinalState(completion);
                var snapshots = (completion.Snapshots ?? [])
                    .Where(snapshot => snapshot.Step > 0 && snapshot.Step <= last)
                    .Select(snapshot => new ReplayFileSnapshot(snapshot.Step, ReplayCommands.State(snapshot.StateJson)))
                    .ToList();
                new ReplayFile(ReplayFile.CurrentVersion, draft.Metadata.GameId, draft.Metadata.Seed, commands, final, draft.Metadata.Difficulty,
                        draft.Metadata.ParentId, draft.Metadata.ForkAt, snapshots)
                    .Write(FinalPath(id));
                File.Delete(DraftPath(id));
                return new CompleteResult(true, last, null);
            }, Failed));
    }

    public Task<StoreResult<ReplayDocument>> GetAsync(ReplayId id)
    {
        ArgumentNullException.ThrowIfNull(id);
        lock (gate)
            return Task.FromResult(Run(() =>
            {
                var path = new[] { id.Value, FinalPath(id), DraftPath(id) }.FirstOrDefault(File.Exists);
                if (path is null)
                    return new StoreResult<ReplayDocument>(false, null, NotFound(id));
                var stable = StableId(path);
                var document = path.EndsWith(DraftExtension, StringComparison.OrdinalIgnoreCase)
                    ? FromDraft(stable, ReadDraftAt(path))
                    : FromFile(stable, ReplayFile.Read(path));
                return new StoreResult<ReplayDocument>(true, document, null);
            }, error => new StoreResult<ReplayDocument>(false, null, error)));
    }

    /// <summary>The numbering rules: <paramref name="stored"/> gets the new commands of <paramref name="batch"/>.</summary>
    private static AppendResult Append(List<ReplayCommand> stored, CommandBatch? batch)
    {
        if (Invalid(batch) is { } invalid)
            return Refused(new ReplayError(ReplayErrorCode.InvalidBatch, invalid, LastSeq: stored.Count));
        var last = stored.Count;
        if (batch!.FromSeq > last + 1)
            return Refused(new ReplayError(ReplayErrorCode.Conflict,
                Missing(last + 1, batch.FromSeq - 1),
                ExpectedFromSeq: last + 1, LastSeq: last, Conflict: ConflictType.Gap));
        if (batch.Commands.FirstOrDefault(command => command.Seq <= last && stored[command.Seq - 1].Hash != command.Hash) is { } other)
            return Refused(new ReplayError(ReplayErrorCode.Conflict,
                $"Command {other.Seq} is stored with other content.",
                LastSeq: last, ConflictSeq: other.Seq, Conflict: ConflictType.Mismatch));
        var added = batch.Commands.Where(command => command.Seq > last).ToList();
        stored.AddRange(added);
        return new AppendResult(true, added.Count == 0, stored.Count, null);
    }

    /// <returns>Why <paramref name="batch"/> is invalid, or <c>null</c>.</returns>
    private static string? Invalid(CommandBatch? batch)
    {
        if (batch?.Commands is not { Count: > 0 } commands)
            return "The batch has no commands.";
        if (batch.FromSeq < 1)
            return $"fromSeq is {batch.FromSeq}; numbers start at 1.";
        for (var i = 0; i < commands.Count; i++)
        {
            var command = commands[i];
            if (command is null || string.IsNullOrWhiteSpace(command.Type) || command.JsonPayload is null || command.Hash is null)
                return $"Command {batch.FromSeq + i} is incomplete.";
            if (command.Seq != batch.FromSeq + i)
                return $"Command {i + 1} of the batch has number {command.Seq}, not {batch.FromSeq + i}.";
            if (!string.Equals(command.Hash, ReplayCommands.Sha256(command.JsonPayload), StringComparison.OrdinalIgnoreCase))
                return $"The hash of command {command.Seq} does not match its payload.";
        }
        return null;
    }

    /// <summary>The same completion again is a success; another one is a conflict.</summary>
    private CompleteResult CompleteAgain(ReplayId id, ReplayCompletion completion)
    {
        var stored = FromFile(id, ReplayFile.Read(FinalPath(id))).Completion!;
        var same = stored.FinalSeq == completion.FinalSeq &&
                   string.Equals(stored.FinalStateHash, completion.FinalStateHash, StringComparison.OrdinalIgnoreCase) &&
                   JsonNode.DeepEquals(JsonNode.Parse(stored.FinalStateJson), JsonNode.Parse(completion.FinalStateJson));
        return same
            ? new CompleteResult(true, stored.FinalSeq, null)
            : Failed(new ReplayError(ReplayErrorCode.Conflict, $"Replay {id} is already completed with another final state.",
                LastSeq: stored.FinalSeq, ConflictSeq: completion.FinalSeq, Conflict: ConflictType.Mismatch));
    }

    private static ReplayDocument FromDraft(ReplayId id, Draft draft) =>
        new(id, draft.Metadata, draft.Commands, draft.Commands.Count, null);

    /// <summary>A replay file (version 1 or 2, read as 2): every one of them is finished; its snapshots go with it.</summary>
    private static ReplayDocument FromFile(ReplayId id, ReplayFile file)
    {
        var commands = file.Commands.Select((command, i) => ReplayCommands.ToReplay(i + 1, command)).ToList();
        var metadata = new ReplayMetadata(file.Seed, Game.Difficulty.FromName(file.Difficulty).Name, file.GameId, file.ParentId, file.ForkAt);
        var snapshots = (file.Snapshots ?? [])
            .Select(snapshot => new ReplaySnapshot(snapshot.Step, JsonSerializer.Serialize(snapshot.State with { Commands = null }, GameSerializer.JsonOptions)))
            .ToList();
        return new ReplayDocument(id, metadata, commands, commands.Count, ReplayCommands.Completion(commands.Count, file.Final), snapshots);
    }

    /// <summary>The replay's id from its file: the name without <c>.draft.json</c> or <c>.json</c>.</summary>
    private static ReplayId StableId(string path)
    {
        var name = Path.GetFileName(path);
        foreach (var extension in new[] { DraftExtension, FinalExtension })
            if (name.Length > extension.Length && name.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
                return new ReplayId(name[..^extension.Length]);
        return new ReplayId(name);
    }

    private Draft? ReadDraft(ReplayId id) => File.Exists(DraftPath(id)) ? ReadDraftAt(DraftPath(id)) : null;

    private static Draft ReadDraftAt(string path)
    {
        try
        {
            return JsonSerializer.Deserialize<Draft>(File.ReadAllText(path), DraftOptions) is { Metadata: not null, Commands: not null } draft
                ? draft
                : throw new InvalidDataException($"Replay draft '{path}' is incomplete.");
        }
        catch (JsonException e)
        {
            throw new InvalidDataException($"Replay draft '{path}' is damaged: {e.Message}", e);
        }
    }

    /// <summary>Written next to it first, so a failed write never leaves half a draft behind.</summary>
    private void WriteDraft(ReplayId id, Draft draft)
    {
        var path = DraftPath(id);
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(draft, DraftOptions));
        File.Move(temporary, path, overwrite: true);
    }

    private string DraftPath(ReplayId id) => Path.Combine(directory, id.Value + DraftExtension);

    private string FinalPath(ReplayId id) => Path.Combine(directory, id.Value + FinalExtension);

    /// <summary>Runs <paramref name="work"/>; a file that cannot be used becomes a result, never an exception.</summary>
    private static T Run<T>(Func<T> work, Func<ReplayError, T> failed)
    {
        try
        {
            return work();
        }
        catch (InvalidDataException e)
        {
            return failed(new ReplayError(ReplayErrorCode.InvalidBatch, e.Message));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return failed(new ReplayError(ReplayErrorCode.Unavailable, e.Message));
        }
    }

    private static ReplayError NotFound(ReplayId id) => new(ReplayErrorCode.NotFound, $"There is no replay {id}.");

    private static ReplayError Completed(ReplayId id) =>
        new(ReplayErrorCode.Conflict, $"Replay {id} is completed: nothing can be appended to it.");

    private static AppendResult Refused(ReplayError error) => new(false, false, error.LastSeq ?? 0, error);

    private static CompleteResult Failed(ReplayError error) => new(false, error.LastSeq ?? 0, error);

    private static string Missing(int first, int end) =>
        (first == end ? $"Command {first} is missing" : $"Commands {first}–{end} are missing") + $": the next one expected is {first}.";
}
