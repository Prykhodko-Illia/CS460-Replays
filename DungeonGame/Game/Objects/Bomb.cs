using DungeonMapStarter;

namespace DungeonGame.Game.Objects;

/// <summary>Explodes around the player when used; consumed.</summary>
public sealed class Bomb(Position position, string fullName, int damage) : Item(position, fullName, 'x')
{
    /// <summary>Physical damage to every enemy on the eight tiles around the player.</summary>
    public int Damage { get; } = damage;
}
