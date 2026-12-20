using DungeonGame.Game.Events;
using DungeonGame.Game.Objects;

namespace DungeonGame.Achievements.Builtin;

/// <summary>Remembers, per game, every golem that took physical damage; any other golem's defeat unlocks it.</summary>
public sealed class GolemBreaker : Achievement
{
    public override string Name => "Golem Breaker";

    public override string Condition => "Defeat a golem that received only magical damage (bolts or scrolls)";

    protected override void Subscribe(GameEvents events)
    {
        events.Subscribe<EnemyDamaged>(e =>
        {
            if (e.Enemy.Type == EnemyType.Golem && e.Type == DamageType.Physical)
                Ids("hit physically").Add(e.Enemy.Id);
        });
        events.Subscribe<EnemyDefeated>(e =>
        {
            if (e.Enemy.Type == EnemyType.Golem && !Ids("hit physically").Contains(e.Enemy.Id))
                Unlock();
        });
    }
}
