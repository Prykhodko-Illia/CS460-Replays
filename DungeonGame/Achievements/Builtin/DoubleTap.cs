using DungeonGame.Game.Events;

namespace DungeonGame.Achievements.Builtin;

/// <summary>Counts defeats per turn; the count restarts when the turn number changes.</summary>
public sealed class DoubleTap : Achievement
{
    public override string Name => "Double Tap";

    public override string Condition => "Defeat two enemies in the same turn";

    protected override void Subscribe(GameEvents events) => events.Subscribe<EnemyDefeated>(_ =>
    {
        var turn = Game.Turns.TurnNumber;
        if (Count("turn") != turn)
        {
            SetCount("turn", turn);
            SetCount("defeated", 0);
        }
        if (Increment("defeated") >= 2)
            Unlock();
    });
}
