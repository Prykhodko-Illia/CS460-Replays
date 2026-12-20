using DungeonGame.Game.Events;
using DungeonGame.Game.Objects;
using DungeonGame.Messages;
using DungeonMapStarter;

namespace DungeonGame.Game.Behaviors;

/// <summary>
/// The skeleton archer. For each AP: an adjacent player is attacked as usual; a player in the same row
/// or column up to <see cref="Range"/> tiles away, with no wall and no character in between (pits do not
/// block), is shot for the archer's attack (physical); otherwise it acts like <paramref name="walk"/>.
/// </summary>
public sealed class ArcherBehavior(WalkBehavior walk) : IEnemyBehavior
{
    public const int Range = 4;

    public void TakeTurn(Enemy enemy, Map map, Player player, MessageLog messages, GameEvents events) =>
        WalkBehavior.RunTurn(enemy, player, messages, () =>
            !WalkBehavior.IsAdjacent(enemy.Position, player.Position) && CanShoot(enemy.Position, player.Position, map)
                ? new EnemyStep(EnemyStepKind.Shoot, WalkBehavior.Hurt(enemy, player, events))
                : walk.TakeStep(enemy, map, player, events));

    private static bool CanShoot(Position from, Position to, Map map)
    {
        var dx = to.X - from.X;
        var dy = to.Y - from.Y;
        if ((dx != 0 && dy != 0) || Math.Abs(dx) + Math.Abs(dy) > Range)
            return false;

        var distance = Math.Abs(dx) + Math.Abs(dy);
        for (var i = 1; i < distance; i++)
        {
            var between = new Position(from.X + Math.Sign(dx) * i, from.Y + Math.Sign(dy) * i);
            if (map.TileAt(between) == Tile.Wall || map.EntityAt(between) is not null)
                return false;
        }

        return true;
    }
}
