namespace DungeonGame.Game.Replays;

/// <summary>
/// Where the game writes and reads its replays. The game rules own this interface; the implementations (a file,
/// HTTP) are outside the rules and chosen in the composition root. Commands are appended in batches; the replay
/// is finished once with <see cref="CompleteAsync"/>, and nothing is appended after that. Every method reports a
/// failure in its result, never as an exception.
/// </summary>
public interface IReplayStore
{
    /// <summary>A new, empty replay of the game in <paramref name="metadata"/>.</summary>
    Task<StoreResult<ReplayId>> CreateAsync(ReplayMetadata metadata);

    /// <summary>Appends <paramref name="batch"/>. Commands already stored with the same hashes are not added again.</summary>
    Task<AppendResult> AppendAsync(ReplayId id, CommandBatch batch);

    /// <summary>Finishes the replay with its final state. The same completion sent again is a success.</summary>
    Task<CompleteResult> CompleteAsync(ReplayId id, ReplayCompletion completion);

    /// <summary>The whole replay: its metadata, commands and, if it was finished, its completion.</summary>
    Task<StoreResult<ReplayDocument>> GetAsync(ReplayId id);
}
