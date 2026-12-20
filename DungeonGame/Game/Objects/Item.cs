using DungeonMapStarter;

namespace DungeonGame.Game.Objects;

/// <summary>Something that can lie on the map and be carried in the inventory.</summary>
public abstract class Item(Position position, string fullName, char displaySymbol)
    : MapObject(position, fullName, displaySymbol)
{
    public override int ZLayer => 1;

    public override Rigidity Rigidity => Rigidity.Soft;
}
