using DungeonMapStarter;

namespace DungeonGame.Game.Objects;

public sealed class Potion(Position position, string fullName, int healAmount) : Item(position, fullName, 'p')
{
    /// <summary>Health restored when used.</summary>
    public int HealAmount { get; } = healAmount;
}
