using DungeonGame.Game.Events;
using DungeonGame.Game.Objects;
using DungeonGame.Messages;

namespace DungeonGame.Game.Behaviors;

/// <summary>
/// The mimic never moves. While hidden it does nothing, unless the player is next to it at the start of
/// its turn: then it is revealed and acts at once. Revealed, it attacks an adjacent player with each AP.
/// </summary>
public sealed class MimicBehavior : IEnemyBehavior
{
    public void TakeTurn(Enemy enemy, Map map, Player player, MessageLog messages, GameEvents events)
    {
        if (enemy.IsHidden)
        {
            if (!WalkBehavior.IsAdjacent(enemy.Position, player.Position))
                return;
            enemy.Reveal();
            messages.Add(new MimicRevealed());
            events.Publish(new MimicExposed(enemy, Exposure.PlayerAdjacent));
        }

        WalkBehavior.RunTurn(enemy, player, messages, () =>
            WalkBehavior.IsAdjacent(enemy.Position, player.Position) ? WalkBehavior.Attack(enemy, player, events) : null);
    }
}
