using System.Text;

namespace DungeonMapStarter;

public sealed class MapPrinter
{
    public string Render(Map map)
    {
        ArgumentNullException.ThrowIfNull(map);
        var rows = map.Height * 2 + 1;
        var columns = map.Width * 3 + 1;
        var edges = new int[rows, columns];
        var canvas = new char[rows, columns];
        for (var y = 0; y < rows; y++)
            for (var x = 0; x < columns; x++)
                canvas[y, x] = ' ';

        bool IsOpen(int x, int y) => map.Contains(new Position(x, y)) &&
            map[x, y] != Tile.Wall;

        for (var y = 0; y < map.Height; y++)
            for (var x = 0; x < map.Width; x++)
            {
                if (!IsOpen(x, y)) continue;
                var left = x * 3;
                var top = y * 2;
                canvas[top + 1, left + 1] = map[x, y] == Tile.Pit ? '~' : '·';
                if (!IsOpen(x, y - 1)) Horizontal(edges, top, left, left + 3);
                if (!IsOpen(x, y + 1)) Horizontal(edges, top + 2, left, left + 3);
                if (!IsOpen(x - 1, y)) Vertical(edges, left, top, top + 2);
                if (!IsOpen(x + 1, y)) Vertical(edges, left + 3, top, top + 2);
            }

        foreach (var item in map.Items)
            Put(canvas, item.Position, item.Kind switch
            {
                ItemKind.HealingPotion => '!', ItemKind.IronSword => 's',
                ItemKind.FireScroll => '?', _ => throw new ArgumentOutOfRangeException()
            });
        foreach (var enemy in map.Enemies)
            Put(canvas, enemy.Position, enemy.Kind switch
            {
                EnemyKind.Goblin => 'g', EnemyKind.Bat => 'b',
                EnemyKind.Golem => 'G', EnemyKind.Wisp => 'w',
                _ => throw new ArgumentOutOfRangeException()
            });
        Put(canvas, map.PlayerStart, '@');

        // Bits describe connected strokes: up=1, right=2, down=4, left=8.
        const string glyphs = " ╵╶└╷│┌├╴┘─┴┐┤┬┼";
        var lines = new List<string>();
        for (var y = 0; y < rows; y++)
        {
            var line = new char[columns];
            for (var x = 0; x < columns; x++)
                line[x] = edges[y, x] == 0 ? canvas[y, x] : glyphs[edges[y, x]];
            lines.Add(new string(line).TrimEnd());
        }

        // Empty terrain outside the rooms is not printed as perimeter cells.
        var first = lines.FindIndex(line => line.Length > 0);
        var last = lines.FindLastIndex(line => line.Length > 0);
        var result = new StringBuilder();
        for (var y = first; y <= last; y++)
            result.AppendLine(lines[y]);
        result.AppendLine();
        result.AppendLine("@ You    · Floor    ~ Pit");
        result.AppendLine("! Potion    s Sword    ? Scroll");
        result.AppendLine("g Goblin    b Bat    G Golem    w Wisp");
        result.AppendLine($"Seed: {map.Seed}    Size: {map.Width}×{map.Height}    Rooms: {map.Rooms.Count}");
        return result.ToString();
    }

    private static void Put(char[,] canvas, Position position, char symbol) =>
        canvas[position.Y * 2 + 1, position.X * 3 + 1] = symbol;

    private static void Horizontal(int[,] edges, int y, int from, int to)
    {
        for (var x = from; x < to; x++)
        {
            edges[y, x] |= 2;
            edges[y, x + 1] |= 8;
        }
    }

    private static void Vertical(int[,] edges, int x, int from, int to)
    {
        for (var y = from; y < to; y++)
        {
            edges[y, x] |= 4;
            edges[y + 1, x] |= 1;
        }
    }
}
