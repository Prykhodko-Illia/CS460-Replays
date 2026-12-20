using ReplayServer.Domain;

namespace ReplayServer.Application;

/// <summary><c>POST /replays</c>: a new, empty replay; its id.</summary>
public sealed class CreateReplay(IReplayRepository replays)
{
    public async Task<Result<string>> HandleAsync(ReplayMetadata? metadata, CancellationToken token)
    {
        // The metadata is checked before an id is taken.
        if (Replay.Validate(metadata) is { } error)
            return Result<string>.Failure(error);
        var replay = Replay.Create(await replays.NextIdAsync(token), metadata).Value!;
        await replays.AddAsync(replay, token);
        return Result<string>.Success(replay.Id);
    }
}

/// <summary><c>POST /replays/{id}/commands</c>: loads the replay, appends the batch, saves it.</summary>
public sealed class AppendCommands(IReplayRepository replays, ReplayLocks locks)
{
    public Task<AppendResult> HandleAsync(string id, int fromSeq, IReadOnlyList<ReplayCommand>? commands, CancellationToken token) =>
        locks.RunAsync(id, async () =>
        {
            if (await replays.FindAsync(id, token) is not { } replay)
                return AppendResult.Refused(ReplayError.NotFound(id));
            var result = replay.Append(fromSeq, commands);
            if (result is { Ok: true, IsDuplicate: false })
                await replays.UpdateAsync(replay, token);
            return result;
        }, token);
}

/// <summary><c>POST /replays/{id}/complete</c>: loads the replay, finishes it, saves it.</summary>
public sealed class CompleteReplay(IReplayRepository replays, ReplayLocks locks)
{
    public Task<CompleteResult> HandleAsync(string id, ReplayCompletion? completion, CancellationToken token) =>
        locks.RunAsync(id, async () =>
        {
            if (await replays.FindAsync(id, token) is not { } replay)
                return CompleteResult.Refused(ReplayError.NotFound(id));
            var result = replay.Complete(completion);
            if (result.Ok)
                await replays.UpdateAsync(replay, token);
            return result;
        }, token);
}

/// <summary><c>GET /replays/{id}/forks</c>: the replays taken over from this one; unknown id: not found.</summary>
public sealed class ListForks(IReplayRepository replays)
{
    public async Task<Result<IReadOnlyList<ForkView>>> HandleAsync(string id, CancellationToken token)
    {
        if (await replays.FindAsync(id, token) is null)
            return Result<IReadOnlyList<ForkView>>.Failure(ReplayError.NotFound(id));
        var forks = await replays.GetForksAsync(id, token);
        return Result<IReadOnlyList<ForkView>>.Success(forks.Select(ForkView.Of).ToList());
    }
}

/// <summary><c>GET /replays/{id}</c>: the whole replay.</summary>
public sealed class GetReplay(IReplayRepository replays, ReplayLocks locks)
{
    public Task<Result<ReplayView>> HandleAsync(string id, CancellationToken token) =>
        locks.RunAsync(id, async () =>
            await replays.FindAsync(id, token) is { } replay
                ? Result<ReplayView>.Success(ReplayView.Of(replay))
                : Result<ReplayView>.Failure(ReplayError.NotFound(id)), token);
}
