using DungeonGame.Game.Objects;
using DungeonMapStarter;

namespace DungeonGame.Game;

/// <summary>
/// The playing field: its structure (floor, pits and walls from the generated layout) and the
/// objects placed on it. Answers "what is at this position" and "can this entity go there";
/// <see cref="GameHandler"/> decides what to do with the answers. How it looks is up to the views.
/// </summary>
public sealed class Map(DungeonMapStarter.Map layout)
{
    // Insertion order matters: on a shared tile with equal ZLayer, the object added last is on top.
    private readonly List<MapObject> objects = new();
    private int lastEnemyId;

    public int Width => layout.Width;

    public int Height => layout.Height;

    public IReadOnlyList<MapObject> Objects => objects;

    /// <summary>Terrain at <paramref name="position"/>; everything outside the map counts as wall.</summary>
    public Tile TileAt(Position position) => layout.Contains(position) ? layout[position.X, position.Y] : Tile.Wall;

    public void AddObject(MapObject mapObject)
    {
        ArgumentNullException.ThrowIfNull(mapObject);
        if (objects.Contains(mapObject))
            throw new InvalidOperationException($"{mapObject.FullName} is already on the map.");
        objects.Add(mapObject);
    }

    public void RemoveObject(MapObject mapObject)
    {
        ArgumentNullException.ThrowIfNull(mapObject);
        if (!objects.Remove(mapObject))
            throw new InvalidOperationException($"{mapObject.FullName} is not on the map.");
    }

    /// <summary>All objects at <paramref name="position"/>, the visible one first.</summary>
    public IReadOnlyList<MapObject> ObjectsAt(Position position) =>
        objects
            .Select((mapObject, index) => (mapObject, index))
            .Where(entry => entry.mapObject.Position == position)
            .OrderByDescending(entry => entry.mapObject.ZLayer)
            .ThenByDescending(entry => entry.index)
            .Select(entry => entry.mapObject)
            .ToList();

    /// <summary>The entity standing at <paramref name="position"/>, if any.</summary>
    public Entity? EntityAt(Position position) =>
        objects.OfType<Entity>().FirstOrDefault(entity => entity.Position == position);

    /// <summary>
    /// Whether <paramref name="entity"/> may step onto <paramref name="position"/>: it must be floor,
    /// or a pit for a flyer (walls always block), and hold no other hard object.
    /// </summary>
    public bool CanMoveTo(Entity entity, Position position) =>
        IsWalkable(position, entity.CanFly) &&
        !objects.Any(other => other != entity && other.Position == position && other.Rigidity == Rigidity.Hard);

    /// <summary>Whether a new entity could be put on <paramref name="position"/>: walkable for it and no character there.</summary>
    public bool CanPlace(Position position, bool canFly) =>
        IsWalkable(position, canFly) &&
        !objects.Any(other => other.Position == position && other.Rigidity == Rigidity.Hard);

    /// <summary>The id for the next enemy of this game: a counter, so the same game gives the same ids.</summary>
    public int NewEnemyId() => ++lastEnemyId;

    /// <summary>The last id given; saved with the game so the counter continues after a load.</summary>
    public int LastEnemyId => lastEnemyId;

    /// <summary>Continues the id counter of a loaded game.</summary>
    public void RestoreLastEnemyId(int id)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(id, lastEnemyId);
        lastEnemyId = id;
    }

    private bool IsWalkable(Position position, bool canFly) =>
        TileAt(position) == Tile.Floor || (TileAt(position) == Tile.Pit && canFly);
}
