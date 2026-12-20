using DungeonGame.Game;
using DungeonGame.Game.Replays;
using DungeonGame.Messages;

namespace DungeonGame.Replays;

public enum NavigatorStatus
{
    Ok,

    /// <summary>The step asked for is not in the replay (below 0, after the last step, or after a broken command).</summary>
    OutOfRange,

    /// <summary>The game at this step is over: it cannot be taken over.</summary>
    GameOver,

    /// <summary>The replay was taken over: the navigator no longer moves.</summary>
    TakenOver,
}

/// <summary>
/// The answer of a <see cref="ReplayNavigator"/> move. <paramref name="Step"/> is where the replay is after it (it
/// did not move when the move was refused); <paramref name="LastStep"/> is the last step that can be reached.
/// </summary>
public sealed record NavigatorResult(bool Ok, NavigatorStatus Status, int Step, int LastStep);

/// <summary>
/// The answer of <see cref="ReplayNavigator.TakeOver"/>: on success the game at <paramref name="ForkAt"/>, which
/// the player now plays, and the replay it was taken from (<paramref name="ParentId"/>).
/// </summary>
public sealed record TakeOverResult(bool Ok, NavigatorStatus Status, GameSession? Session, ReplayId ParentId, int ForkAt);

/// <summary>
/// Where a watched replay is, for its screen: the replay, the current step, how many commands it has, the last step
/// that can be reached (fewer when a command is broken), and how the replay ended when it was played through
/// (<see cref="ReplayMatched"/>, <see cref="ReplayDiffered"/>, <see cref="ReplayUnfinished"/>,
/// <see cref="ReplayBroken"/>).
/// </summary>
public sealed record ReplayPosition(ReplayId ReplayId, int Step, int Commands, int LastStep, Message? Verdict);
