using DungeonGame.Game.Events;
using DungeonGame.Game.Objects;
using DungeonGame.Messages;
using DungeonMapStarter;

namespace DungeonGame.Game.Behaviors;

/// <summary>
/// For each AP the enemy attacks the player if adjacent; otherwise it steps toward the player
/// horizontally, or vertically if that is blocked or they are aligned; if both are blocked its turn
/// ends. Writes one message if the enemy did something.
/// Other behaviours wrap it and reuse <see cref="TakeStep"/> and the static helpers.
/// </summary>
public sealed class WalkBehavior : IEnemyBehavior
{
    public void TakeTurn(Enemy enemy, Map map, Player player, MessageLog messages, GameEvents events) =>
        RunTurn(enemy, player, messages, () => TakeStep(enemy, map, player, events));

    /// <summary>One AP: attacks an adjacent player, otherwise steps toward the player.</summary>
    /// <returns>What the enemy did; <c>null</c> if it is blocked.</returns>
    public EnemyStep? TakeStep(Enemy enemy, Map map, Player player, GameEvents events)
    {
        if (IsAdjacent(enemy.Position, player.Position))
            return Attack(enemy, player, events);
        return TryStepTowardPlayer(enemy, map, player) ? new EnemyStep(EnemyStepKind.Move) : null;
    }

    /// <summary>
    /// Runs <paramref name="step"/> once per AP until it returns <c>null</c> or the player is dead, then writes
    /// one <see cref="EnemyActed"/> message (e.g. "Goblin moves, hits you for 5. Health: 95/100.").
    /// </summary>
    public static void RunTurn(Enemy enemy, Player player, MessageLog messages, Func<EnemyStep?> step)
    {
        var done = new List<EnemyStep>();
        var healthBefore = player.Health;
        for (var ap = 0; ap < TurnManager.EnemyActionPoints && !player.IsDead; ap++)
        {
            if (step() is not { } action)
                break;
            done.Add(action);
        }

        if (done.Count > 0)
            messages.Add(new EnemyActed(enemy.FullName, done,
                player.Health != healthBefore ? player.Health : null, player.MaxHealth));
    }

    /// <summary>A physical hit on the player for the enemy's attack.</summary>
    public static EnemyStep Attack(Enemy enemy, Player player, GameEvents events) =>
        new(EnemyStepKind.Hit, Hurt(enemy, player, events));

    /// <summary>A physical hit on the player for the enemy's attack, published as <see cref="PlayerDamaged"/>.</summary>
    /// <returns>The damage the player took.</returns>
    public static int Hurt(Enemy enemy, Player player, GameEvents events)
    {
        var damage = player.ConsumeDamage(enemy.AttackDamage, DamageType.Physical);
        events.Publish(new PlayerDamaged(enemy, damage, DamageType.Physical));
        return damage;
    }

    // Only up/down/left/right count: never diagonally.
    public static bool IsAdjacent(Position a, Position b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y) == 1;

    private static bool TryStepTowardPlayer(Enemy enemy, Map map, Player player)
    {
        var dx = player.Position.X - enemy.Position.X;
        var dy = player.Position.Y - enemy.Position.Y;
        if (dx != 0 && TryStep(enemy, map, dx > 0 ? Direction.Right : Direction.Left))
            return true;
        return dy != 0 && TryStep(enemy, map, dy > 0 ? Direction.Down : Direction.Up);
    }

    private static bool TryStep(Enemy enemy, Map map, Direction direction)
    {
        var target = enemy.Position.Step(direction);
        if (!map.CanMoveTo(enemy, target))
            return false;
        enemy.MoveTo(target);
        return true;
    }
}
