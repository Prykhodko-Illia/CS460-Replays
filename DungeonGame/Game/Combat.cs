using DungeonGame.Game.Events;
using DungeonGame.Game.Objects;
using DungeonGame.Messages;
using DungeonMapStarter;

namespace DungeonGame.Game;

/// <summary>
/// The one place where enemies take damage: a hidden enemy is revealed first; then the damage is applied
/// and a defeat handled (the enemy is removed from the map, then its <see cref="EnemyType.Behavior"/> reacts).
/// Each step is published: <see cref="MimicExposed"/>, <see cref="EnemyDamaged"/>, <see cref="EnemyDefeated"/>.
/// </summary>
public sealed class Combat(Map map, MessageLog messages, GameEvents events)
{
    /// <returns>The damage actually taken.</returns>
    public int DamageEnemy(Enemy enemy, int amount, DamageType type)
    {
        if (enemy.IsHidden)
        {
            enemy.Reveal();
            messages.Add(new MimicRevealed());
            events.Publish(new MimicExposed(enemy, Exposure.Attacked));
        }

        var damage = enemy.ConsumeDamage(amount, type);
        events.Publish(new EnemyDamaged(enemy, damage, type));
        if (enemy.IsDead)
        {
            var abovePit = map.TileAt(enemy.Position) == Tile.Pit;
            map.RemoveObject(enemy);
            events.Publish(new EnemyDefeated(enemy, type, abovePit));
            enemy.Type.Behavior.OnDefeated(enemy, map, messages, events);
        }

        return damage;
    }
}
