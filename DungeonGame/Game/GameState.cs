using DungeonGame.Game.Events;
using DungeonGame.Game.Objects;

namespace DungeonGame.Game;

/// <summary>Whether a game goes on or how it ended.</summary>
public enum GameStatus
{
    Running,
    Victory,
    Defeat,
}

/// <summary>
/// The status of one game, kept apart from the screens: the menu reads it to tell whether the game
/// can be resumed, the result screen to show how it ended. Once over, it stays over; the change is
/// published as <see cref="GameEnded"/>.
/// </summary>
public sealed class GameState(Map map, Player player, GameEvents events)
{
    public GameStatus Status { get; private set; } = GameStatus.Running;

    public bool IsOver => Status != GameStatus.Running;

    /// <summary>Recomputes <see cref="Status"/>: the player dead → defeat, no enemy left → victory.</summary>
    public GameStatus Update()
    {
        if (IsOver)
            return Status;
        if (player.IsDead)
            Status = GameStatus.Defeat;
        else if (!map.Objects.OfType<Enemy>().Any(enemy => !enemy.IsDead))
            Status = GameStatus.Victory;
        if (IsOver)
            events.Publish(new GameEnded(Status));
        return Status;
    }
}
