using DungeonMapStarter;

namespace DungeonGame.Game.Objects;

/// <summary>
/// Anything placed on the map. Holds only its own data and basic operations on itself;
/// game rules that combine several objects live in <see cref="DungeonGame.Game.GameHandler"/>.
/// </summary>
public abstract class MapObject(Position position, string fullName, char displaySymbol)
{
    public Position Position { get; private set; } = position;

    public virtual string FullName { get; } = fullName;

    public char DisplaySymbol { get; } = displaySymbol;

    /// <summary>Drawing order on a shared tile: the bigger value is visible above the others. Fixed per class.</summary>
    public abstract int ZLayer { get; }

    /// <summary>Whether the object can share its tile. Fixed per class.</summary>
    public abstract Rigidity Rigidity { get; }

    /// <summary>Sets the position. No checks: the action that moves the object is responsible for them.</summary>
    public void MoveTo(Position position) => Position = position;

    /// <summary>The symbol drawn for this object on its map tile.</summary>
    public virtual char Render() => DisplaySymbol;
}
