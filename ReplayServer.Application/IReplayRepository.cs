using ReplayServer.Domain;

namespace ReplayServer.Application;

/// <summary>Where the replays are kept. The use cases load a replay, change it, and save it back.</summary>
public interface IReplayRepository
{
    /// <summary>An id that no replay has.</summary>
    Task<string> NextIdAsync(CancellationToken token);

    Task<Replay?> FindAsync(string id, CancellationToken token);

    Task AddAsync(Replay replay, CancellationToken token);

    Task UpdateAsync(Replay replay, CancellationToken token);
}
