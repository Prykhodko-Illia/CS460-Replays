using DungeonGame.Game;
using DungeonGame.Game.Events;
using DungeonGame.Game.Objects;
using DungeonMapStarter;

namespace DungeonGame.Quests.Builtin;

public sealed class PitMaster : Quest
{
    private const int Target = 2;

    public override string Name => "Pit Master";

    public override string Goal => $"Defeat {Target} flying enemies while they are above pits";

    public override Reward Reward { get; } = new ActionPointsReward(1);

    protected override string Progress => $"{Math.Min(Count("defeated"), Target)}/{Target} flying enemies defeated above pits";

    /// <summary>Fewer flying enemies left than still needed, or no pit on the map.</summary>
    protected override bool IsImpossible =>
        Count("defeated") + Game.Map.Objects.OfType<Enemy>().Count(enemy => enemy.CanFly) < Target || !HasPit;

    private bool HasPit =>
        Enumerable.Range(0, Game.Map.Height).Any(y =>
            Enumerable.Range(0, Game.Map.Width).Any(x => Game.Map.TileAt(new Position(x, y)) == Tile.Pit));

    protected override void Subscribe(QuestEvents events) =>
        events.Subscribe<EnemyDefeated>(e =>
        {
            if (e.AbovePit && e.Enemy.CanFly && Increment("defeated") >= Target)
                Complete();
        });
}
