using DungeonGame.Game.Events;
using DungeonGame.Game.Objects;
using DungeonGame.Messages;

namespace DungeonGame.Game;

/// <summary>
/// The enemies' part of a turn, a game rule: every surviving enemy, in map order, takes its turn as its
/// <see cref="EnemyType.Behavior"/> says. A frozen enemy skips this turn and thaws. Stops once the player is
/// dead. Enemies added during the turn (small slimes) act from the next one.
/// </summary>
public sealed class EnemyTurn(Map map, Player player, MessageLog messages, GameEvents events)
{
    public void Run()
    {
        // A copy: the order is fixed for the whole turn.
        foreach (var enemy in map.Objects.OfType<Enemy>().ToList())
        {
            if (player.IsDead)
                break;
            if (enemy.IsFrozen)
            {
                enemy.Unfreeze();
                messages.Add(new EnemyFrozen(enemy.FullName));
                continue;
            }
            enemy.Type.Behavior.TakeTurn(enemy, map, player, messages, events);
        }
    }
}
