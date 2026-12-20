using DungeonGame.Game.Objects;
using DungeonMapStarter;
using GameMap = DungeonGame.Game.Map;

namespace DungeonGame.Views;

/// <summary>The map as console text; the window draws the same map with sprites.</summary>
public static class MapText
{
    /// <summary>
    /// The map as text lines: room outlines, then on every open tile the symbol of its visible
    /// object, or the terrain (<c>·</c> floor, <c>~</c> pit). Adapted from the starter's MapPrinter.
    /// </summary>
    public static IReadOnlyList<string> Lines(GameMap map)
    {
        var rows = map.Height * 2 + 1;
        var columns = map.Width * 3 + 1;
        var edges = new int[rows, columns];
        var canvas = new char[rows, columns];
        for (var y = 0; y < rows; y++)
            for (var x = 0; x < columns; x++)
                canvas[y, x] = ' ';

        bool IsOpen(int x, int y) => map.TileAt(new Position(x, y)) != Tile.Wall;

        for (var y = 0; y < map.Height; y++)
            for (var x = 0; x < map.Width; x++)
            {
                if (!IsOpen(x, y)) continue;
                var position = new Position(x, y);
                var left = x * 3;
                var top = y * 2;
                var visible = map.ObjectsAt(position).FirstOrDefault();
                canvas[top + 1, left + 1] = visible?.Render() ?? (map.TileAt(position) == Tile.Pit ? '~' : '·');
                if (!IsOpen(x, y - 1)) Horizontal(edges, top, left, left + 3);
                if (!IsOpen(x, y + 1)) Horizontal(edges, top + 2, left, left + 3);
                if (!IsOpen(x - 1, y)) Vertical(edges, left, top, top + 2);
                if (!IsOpen(x + 1, y)) Vertical(edges, left + 3, top, top + 2);
            }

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

        // Empty terrain outside the rooms is not printed.
        var first = lines.FindIndex(line => line.Length > 0);
        var last = lines.FindLastIndex(line => line.Length > 0);
        return lines.GetRange(first, last - first + 1);
    }

    /// <summary>
    /// One line per tile where the visible object covers others, e.g. <c>Under Player (3,2): Iron sword</c>,
    /// and per flyer that covers a pit, e.g. <c>Above pit (9,3): Bat</c>.
    /// </summary>
    public static IReadOnlyList<string> Hidden(GameMap map)
    {
        var stacks = map.Objects
            .Select(mapObject => mapObject.Position)
            .Distinct()
            .Select(map.ObjectsAt)
            .ToList();
        var under = stacks
            .Where(stack => stack.Count > 1)
            .Select(stack =>
                $"Under {stack[0].FullName} ({stack[0].Position.X},{stack[0].Position.Y}): " +
                string.Join(", ", stack.Skip(1).Select(hidden => hidden.FullName)));
        var abovePit = stacks
            .Where(stack => map.TileAt(stack[0].Position) == Tile.Pit)
            .Select(stack => $"Above pit ({stack[0].Position.X},{stack[0].Position.Y}): {stack[0].FullName}");
        return under.Concat(abovePit).ToList();
    }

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
