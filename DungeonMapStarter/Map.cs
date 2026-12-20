namespace DungeonMapStarter;

// You're free to refactor this code if needed

public enum Tile { Wall, Floor, Pit }
public enum EnemyKind { Goblin, Bat, Golem, Wisp, SkeletonArcher, Slime, SmallSlime, Mimic }
public enum ItemKind { HealingPotion, IronSword, FireScroll, FrostScroll, Bomb, WoodenShield }

public readonly record struct Position(int X, int Y);
public sealed record EnemySpawn(EnemyKind Kind, Position Position);
public sealed record ItemSpawn(ItemKind Kind, Position Position);

public sealed record Room(int X, int Y, int Width, int Height)
{
    public Position Center => new(X + Width / 2, Y + Height / 2);

    public IEnumerable<Position> Positions()
    {
        for (var y = Y; y < Y + Height; y++)
            for (var x = X; x < X + Width; x++)
                yield return new Position(x, y);
    }
}

// Generated terrain and starting positions, not live game state.
public sealed class Map
{
    private readonly Tile[,] tiles;

    public int Width => tiles.GetLength(1);
    public int Height => tiles.GetLength(0);
    public int Seed { get; }
    public Position PlayerStart { get; }
    public IReadOnlyList<Room> Rooms { get; }
    public IReadOnlyList<EnemySpawn> Enemies { get; }
    public IReadOnlyList<ItemSpawn> Items { get; }

    public Tile this[int x, int y] => tiles[y, x];

    internal Map(Tile[,] tiles, int seed, Position playerStart,
        Room[] rooms, EnemySpawn[] enemies, ItemSpawn[] items)
    {
        this.tiles = tiles;
        Seed = seed;
        PlayerStart = playerStart;
        Rooms = Array.AsReadOnly(rooms);
        Enemies = Array.AsReadOnly(enemies);
        Items = Array.AsReadOnly(items);
    }

    public bool Contains(Position position) =>
        position.X >= 0 && position.X < Width &&
        position.Y >= 0 && position.Y < Height;
}
