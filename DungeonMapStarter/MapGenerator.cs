namespace DungeonMapStarter;

public sealed class MapGenerator
{
    /// <summary>The healing potions a map gets when the caller does not say: one in the first room, one in the last.</summary>
    public const int DefaultHealingPotions = 2;

    /// <param name="healingPotions">
    /// How many healing potions a map with the given number of rooms gets (a game's difficulty decides);
    /// <see cref="DefaultHealingPotions"/> if not given. More are placed last, in random rooms with a free tile;
    /// fewer drop the last ones placed. Either way every other spawn keeps its position for a seed.
    /// </param>
    public Map Generate(int seed, int width = 24, int height = 14, Func<int, int>? healingPotions = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 16);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 10);

        var random = new Random(seed);
        var tiles = new Tile[height, width];
        var splitX = width / 2;
        var splitY = height / 2;

        // Separate regions leave room for narrow connecting corridors.
        Room[] rooms =
        [
            MakeRoom(random, 0, 0, splitX, splitY),
            MakeRoom(random, splitX + 1, 0, width - splitX - 1, splitY),
            MakeRoom(random, 0, splitY + 1, splitX, height - splitY - 1),
            MakeRoom(random, splitX + 1, splitY + 1,
                width - splitX - 1, height - splitY - 1)
        ];

        foreach (var room in rooms)
            foreach (var position in room.Positions())
                tiles[position.Y, position.X] = Tile.Floor;

        Connect(tiles, rooms[0].Center, rooms[1].Center, random);
        Connect(tiles, rooms[1].Center, rooms[3].Center, random);
        Connect(tiles, rooms[3].Center, rooms[2].Center, random);
        Connect(tiles, rooms[2].Center, rooms[0].Center, random);
        AddPits(tiles, rooms, random);

        var occupied = new HashSet<Position>();
        Position PlaceIn(Room room)
        {
            var available = room.Positions()
                .Where(p => tiles[p.Y, p.X] == Tile.Floor && !occupied.Contains(p))
                .ToArray();
            var position = available[random.Next(available.Length)];
            occupied.Add(position);
            return position;
        }

        var player = PlaceIn(rooms[0]);
        EnemySpawn[] enemies =
        [
            new(EnemyKind.Goblin, PlaceIn(rooms[0])),
            new(EnemyKind.Bat, PlaceIn(rooms[1])),
            new(EnemyKind.Golem, PlaceIn(rooms[2])),
            new(EnemyKind.Wisp, PlaceIn(rooms[3]))
        ];
        ItemSpawn[] items =
        [
            new(ItemKind.HealingPotion, PlaceIn(rooms[0])),
            new(ItemKind.IronSword, PlaceIn(rooms[random.Next(rooms.Length)])),
            new(ItemKind.FireScroll, PlaceIn(rooms[random.Next(rooms.Length)])),
            new(ItemKind.HealingPotion, PlaceIn(rooms[3]))
        ];
        // Assignment 2 enemies: placed after everything else, so the earlier spawns keep their positions
        // for a seed. One fixed room each: random rooms could overfill a 3x3 room.
        enemies =
        [
            .. enemies,
            new(EnemyKind.SkeletonArcher, PlaceIn(rooms[1])),
            new(EnemyKind.Slime, PlaceIn(rooms[2])),
            new(EnemyKind.Mimic, PlaceIn(rooms[3])),
            new(EnemyKind.SmallSlime, PlaceIn(rooms[0]))
        ];
        // Assignment 2 items: last, in a random room that still has a free tile.
        Position PlaceInFreeRoom()
        {
            var free = rooms
                .Where(room => room.Positions().Any(p => tiles[p.Y, p.X] == Tile.Floor && !occupied.Contains(p)))
                .ToArray();
            return PlaceIn(free[random.Next(free.Length)]);
        }

        items =
        [
            .. items,
            new(ItemKind.FrostScroll, PlaceInFreeRoom()),
            new(ItemKind.Bomb, PlaceInFreeRoom()),
            new(ItemKind.WoodenShield, PlaceInFreeRoom()),
            // A second frost scroll, so that the Cold Blood quest (freeze two enemies) can be done. Placed last:
            // everything else keeps its position for a seed.
            new(ItemKind.FrostScroll, PlaceInFreeRoom())
        ];

        // Difficulty: extra healing potions after everything else, or the last ones left out.
        var potions = Math.Max(0, healingPotions?.Invoke(rooms.Length) ?? DefaultHealingPotions);
        for (var extra = DefaultHealingPotions; extra < potions; extra++)
            items = [.. items, new(ItemKind.HealingPotion, PlaceInFreeRoom())];
        var leftOut = items.Select((item, index) => (item.Kind, index))
            .Where(spawn => spawn.Kind == ItemKind.HealingPotion)
            .Skip(potions)
            .Select(spawn => spawn.index)
            .ToHashSet();
        items = items.Where((_, index) => !leftOut.Contains(index)).ToArray();

        return new Map(tiles, seed, player, rooms, enemies, items);
    }

    private static Room MakeRoom(Random random, int x, int y, int width, int height)
    {
        var roomWidth = random.Next(3, width + 1);
        var roomHeight = random.Next(3, height + 1);
        return new Room(x + random.Next(width - roomWidth + 1),
            y + random.Next(height - roomHeight + 1), roomWidth, roomHeight);
    }

    private static void Connect(Tile[,] tiles, Position from, Position to, Random random)
    {
        var corner = random.Next(2) == 0
            ? new Position(to.X, from.Y)
            : new Position(from.X, to.Y);
        CarveLine(tiles, from, corner);
        CarveLine(tiles, corner, to);
    }

    private static void CarveLine(Tile[,] tiles, Position from, Position to)
    {
        var x = from.X;
        var y = from.Y;
        tiles[y, x] = Tile.Floor;
        while (x != to.X || y != to.Y)
        {
            x += Math.Sign(to.X - x);
            y += Math.Sign(to.Y - y);
            tiles[y, x] = Tile.Floor;
        }
    }

    private static void AddPits(Tile[,] tiles, Room[] rooms, Random random)
    {
        foreach (var room in rooms)
        {
            var candidates = room.Positions().Where(p =>
                p.X > room.X && p.X < room.X + room.Width - 1 &&
                p.Y > room.Y && p.Y < room.Y + room.Height - 1).ToArray();
            random.Shuffle(candidates);
            var remaining = Math.Max(1, room.Width * room.Height / 12);
            foreach (var position in candidates)
            {
                tiles[position.Y, position.X] = Tile.Pit;
                if (!FloorsAreConnected(tiles))
                    tiles[position.Y, position.X] = Tile.Floor;
                else if (--remaining == 0)
                    break;
            }
        }
    }

    // This checks generated terrain; students do not need enemy pathfinding.
    private static bool FloorsAreConnected(Tile[,] tiles)
    {
        var height = tiles.GetLength(0);
        var width = tiles.GetLength(1);
        var total = 0;
        var start = new Position();
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                if (tiles[y, x] == Tile.Floor)
                {
                    total++;
                    start = new Position(x, y);
                }

        var visited = new HashSet<Position> { start };
        var queue = new Queue<Position>();
        queue.Enqueue(start);
        while (queue.TryDequeue(out var position))
        {
            Position[] neighbors =
            [
                new(position.X - 1, position.Y), new(position.X + 1, position.Y),
                new(position.X, position.Y - 1), new(position.X, position.Y + 1)
            ];
            foreach (var next in neighbors)
                if (next.X >= 0 && next.X < width && next.Y >= 0 && next.Y < height &&
                    tiles[next.Y, next.X] == Tile.Floor && visited.Add(next))
                    queue.Enqueue(next);
        }
        return visited.Count == total;
    }
}
