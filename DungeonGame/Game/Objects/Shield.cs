using DungeonMapStarter;

namespace DungeonGame.Game.Objects;

/// <summary>Equipped in its own slot next to the sword; the player starts without one.</summary>
public sealed class Shield(Position position, string fullName, int reduction) : Item(position, fullName, 'd')
{
    /// <summary>How much less physical damage the player takes (see <see cref="Player"/>).</summary>
    public int Reduction { get; } = reduction;
}
