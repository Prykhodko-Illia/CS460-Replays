using DungeonGame.Game.Events;

namespace DungeonGame.Game;

/// <summary>
/// The player's action points and the turn they belong to.
/// <see cref="GameHandler"/> calls <see cref="AfterAction"/> after every player action: when AP has run out,
/// <paramref name="enemyTurn"/> runs and the next turn starts. <paramref name="state"/> is updated after the
/// player's action and after the enemies' turn. It knows nothing about screens: the end of a turn, the start
/// of the next and the end of the game are published on <paramref name="events"/>.
/// </summary>
/// <param name="playerActionPoints">The player's AP per turn, from the game's <see cref="Difficulty"/>.</param>
public sealed class TurnManager(EnemyTurn enemyTurn, GameState state, GameEvents events, int playerActionPoints)
{
    /// <summary>Every enemy gets this many AP per turn, whatever the difficulty.</summary>
    public const int EnemyActionPoints = 2;

    /// <summary>The player's AP per turn, without bonuses.</summary>
    public int PlayerActionPoints { get; } = playerActionPoints > 0 ? playerActionPoints : throw new ArgumentOutOfRangeException(nameof(playerActionPoints));

    /// <summary>The AP this turn started with: <see cref="PlayerActionPoints"/> plus a bonus given for it.</summary>
    public int MaxActionPoints => PlayerActionPoints + BonusActionPoints;

    /// <summary>Extra AP of the current turn (a quest reward earned in the turn before).</summary>
    public int BonusActionPoints { get; private set; }

    /// <summary>Extra AP the next turn will start with; <see cref="AddNextTurnActionPoints"/> adds to it.</summary>
    public int NextTurnBonusActionPoints { get; private set; }

    public int ActionPoints { get; private set; } = playerActionPoints;

    /// <summary>Starts at 1.</summary>
    public int TurnNumber { get; private set; } = 1;

    public bool HasActionPoints => ActionPoints > 0;

    /// <exception cref="InvalidOperationException">No action points left.</exception>
    public void SpendActionPoint()
    {
        if (!HasActionPoints)
            throw new InvalidOperationException("No action points left.");
        ActionPoints--;
    }

    /// <summary>
    /// Updates the game status; if the game goes on and AP has run out, the enemies act, the status is
    /// updated again and, if the game still goes on, the next turn starts.
    /// </summary>
    public void AfterAction()
    {
        if (state.Update() == GameStatus.Running && !HasActionPoints)
        {
            enemyTurn.Run();
            events.Publish(new TurnEnded(TurnNumber));
            if (state.Update() == GameStatus.Running)
                StartNextTurn();
        }
    }

    public void RestoreActionPoints() => ActionPoints = MaxActionPoints;

    /// <summary>The next turn starts with <paramref name="amount"/> more AP (once; bonuses add up).</summary>
    public void AddNextTurnActionPoints(int amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        NextTurnBonusActionPoints += amount;
    }

    /// <summary>Sets the turn, AP and AP bonuses as they were saved; for loading a snapshot.</summary>
    public void Restore(int turnNumber, int actionPoints, int bonus = 0, int nextTurnBonus = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(turnNumber);
        ArgumentOutOfRangeException.ThrowIfNegative(actionPoints);
        ArgumentOutOfRangeException.ThrowIfNegative(bonus);
        ArgumentOutOfRangeException.ThrowIfNegative(nextTurnBonus);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(actionPoints, PlayerActionPoints + bonus);
        TurnNumber = turnNumber;
        BonusActionPoints = bonus;
        NextTurnBonusActionPoints = nextTurnBonus;
        ActionPoints = actionPoints;
    }

    /// <summary>Drops the remaining AP (wait); the next <see cref="AfterAction"/> ends the turn.</summary>
    public void DiscardActionPoints() => ActionPoints = 0;

    private void StartNextTurn()
    {
        TurnNumber++;
        BonusActionPoints = NextTurnBonusActionPoints;
        NextTurnBonusActionPoints = 0;
        RestoreActionPoints();
        events.Publish(new TurnStarted(TurnNumber));
    }
}
