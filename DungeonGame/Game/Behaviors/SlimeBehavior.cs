using DungeonGame.Game.Events;
using DungeonGame.Game.Objects;
using DungeonGame.Messages;

namespace DungeonGame.Game.Behaviors;

/// <summary>
/// The slime: walks like <paramref name="walk"/>; when defeated it splits into up to two small slimes on
/// the free tiles next to it (walkable floor, no character), tried up, right, down, left. They are added
/// at the end of the map's objects, so they act from the next enemy turn, after every earlier enemy.
/// </summary>
public sealed class SlimeBehavior(WalkBehavior walk) : IEnemyBehavior
{
    private const int SplitCount = 2;

    private static readonly Direction[] SplitOrder = [Direction.Up, Direction.Right, Direction.Down, Direction.Left];

    public void TakeTurn(Enemy enemy, Map map, Player player, MessageLog messages, GameEvents events) =>
        walk.TakeTurn(enemy, map, player, messages, events);

    public void OnDefeated(Enemy enemy, Map map, MessageLog messages, GameEvents events)
    {
        var children = new List<Enemy>();
        var split = 0;
        foreach (var direction in SplitOrder)
        {
            if (split == SplitCount)
                break;
            var position = enemy.Position.Step(direction);
            if (!map.CanPlace(position, EnemyType.SmallSlime.CanFly))
                continue;
            var small = new Enemy(map.NewEnemyId(), position, EnemyType.SmallSlime, enemy.Difficulty);
            map.AddObject(small);
            children.Add(small);
            split++;
        }

        if (split > 0)
            messages.Add(new SlimeSplit(enemy.FullName, split));
        events.Publish(new SlimeDivided(enemy, children));
    }
}
