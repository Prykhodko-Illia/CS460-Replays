using DungeonMapStarter;

namespace DungeonGame.Game.Objects;

public sealed class Weapon(Position position, string fullName, int attack) : Item(position, fullName, 's')
{
    /// <summary>Damage dealt per attack.</summary>
    public int Attack { get; } = attack;
}
