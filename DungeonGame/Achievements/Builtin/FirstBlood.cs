using DungeonGame.Game.Events;

namespace DungeonGame.Achievements.Builtin;

public sealed class FirstBlood : Achievement
{
    public override string Name => "First Blood";

    public override string Condition => "Defeat an enemy";

    protected override void Subscribe(GameEvents events) => events.Subscribe<EnemyDefeated>(_ => Unlock());
}
