using DungeonGame.Game.Replays;

namespace DungeonGame.Replays;

/// <summary>
/// The two tables of <see cref="OfflineReplayStore"/>: a replay's local id (made at once, <c>local-…</c>) to the id
/// the server gave it once its Create was confirmed, and a game's id to the local id of its replay. Kept on disk,
/// so they are still known after the game is restarted.
/// </summary>
public interface IReplayIdMappingStore
{
    /// <returns>The server's id of <paramref name="localId"/>, or <c>null</c> while its Create is not confirmed.</returns>
    Task<ReplayId?> FindServerIdAsync(ReplayId localId);

    Task SetServerIdAsync(ReplayId localId, ReplayId serverId);

    /// <returns>The local id of the latest replay of <paramref name="gameId"/>, or <c>null</c>.</returns>
    Task<ReplayId?> FindLocalIdAsync(string gameId);

    Task SetLocalIdAsync(string gameId, ReplayId localId);
}
