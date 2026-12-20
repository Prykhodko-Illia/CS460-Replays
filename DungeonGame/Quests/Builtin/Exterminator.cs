using DungeonGame.Game;
using DungeonGame.Game.Events;
using DungeonGame.Game.Objects;
using DungeonMapStarter;

namespace DungeonGame.Quests.Builtin;

public sealed class Exterminator : Quest
{
    private const int Target = 3;

    public override string Name => "Exterminator";

    public override string Goal => $"Defeat {Target} enemies";

    public override Reward Reward { get; } = new ItemReward(ItemKind.IronSword);

    protected override string Progress => $"{Math.Min(Count("defeated"), Target)}/{Target} enemies defeated";

    /// <summary>Fewer enemies left than still needed; a slime counts as three (it splits into two).</summary>
    protected override bool IsImpossible =>
        Count("defeated") + Game.Map.Objects.OfType<Enemy>().Sum(enemy => enemy.Type == EnemyType.Slime ? 3 : 1) < Target;

    protected override void Subscribe(QuestEvents events) =>
        events.Subscribe<EnemyDefeated>(_ =>
        {
            if (Increment("defeated") >= Target)
                Complete();
        });
}
