using System.Collections.Concurrent;
using ReplayServer.Application;
using ReplayServer.Domain;

namespace ReplayServer.Infrastructure;

/// <summary>Replays in memory: they last as long as the server runs. Ids are 12 random hex digits.</summary>
public sealed class InMemoryReplayRepository : IReplayRepository
{
    private readonly ConcurrentDictionary<string, Replay> replays = new();
    private readonly ConcurrentDictionary<string, long> added = new(); // the order replays were added in
    private long count;

    public Task<string> NextIdAsync(CancellationToken token)
    {
        string id;
        do id = Guid.NewGuid().ToString("N")[..12];
        while (replays.ContainsKey(id));
        return Task.FromResult(id);
    }

    public Task<Replay?> FindAsync(string id, CancellationToken token) =>
        Task.FromResult(replays.GetValueOrDefault(id));

    /// <exception cref="InvalidOperationException">A replay with this id already exists.</exception>
    public Task AddAsync(Replay replay, CancellationToken token)
    {
        if (!replays.TryAdd(replay.Id, replay))
            throw new InvalidOperationException($"Replay {replay.Id} already exists.");
        added[replay.Id] = Interlocked.Increment(ref count);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Replay replay, CancellationToken token)
    {
        replays[replay.Id] = replay;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Replay>> GetForksAsync(string id, CancellationToken token) =>
        Task.FromResult<IReadOnlyList<Replay>>(replays.Values
            .Where(replay => replay.Metadata.ParentId == id)
            .OrderBy(replay => added.GetValueOrDefault(replay.Id))
            .ToList());
}
