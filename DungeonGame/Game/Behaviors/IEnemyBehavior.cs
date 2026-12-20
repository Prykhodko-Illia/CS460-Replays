using DungeonGame.Game.Events;
using DungeonGame.Game.Objects;
using DungeonGame.Messages;

namespace DungeonGame.Game.Behaviors;

/// <summary>
/// What an enemy of one kind does: its whole turn and what happens when it is defeated.
/// Stateless: one instance is shared by every enemy of its <see cref="EnemyType"/>.
/// </summary>
public interface IEnemyBehavior
{
    /// <summary>
    /// Spends the enemy's AP for this turn; writes what it did to <paramref name="messages"/> and publishes
    /// what happened on <paramref name="events"/>.
    /// </summary>
    void TakeTurn(Enemy enemy, Map map, Player player, MessageLog messages, GameEvents events);

    /// <summary>Called once the enemy is defeated and removed from the map. Does nothing by default.</summary>
    void OnDefeated(Enemy enemy, Map map, MessageLog messages, GameEvents events) { }
}
