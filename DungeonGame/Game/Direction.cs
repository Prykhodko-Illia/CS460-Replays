using DungeonMapStarter;

namespace DungeonGame.Game;

/// <summary>Where an entity faces. Listed clockwise.</summary>
public enum Direction
{
    Up,
    Right,
    Down,
    Left,
}

public static class DirectionExtensions
{
    public static Direction RotatedRight(this Direction direction) => (Direction)(((int)direction + 1) % 4);

    public static Direction RotatedLeft(this Direction direction) => (Direction)(((int)direction + 3) % 4);

    /// <summary>The neighbouring position one tile in <paramref name="direction"/>.</summary>
    public static Position Step(this Position position, Direction direction) => direction switch
    {
        Direction.Up => position with { Y = position.Y - 1 },
        Direction.Right => position with { X = position.X + 1 },
        Direction.Down => position with { Y = position.Y + 1 },
        Direction.Left => position with { X = position.X - 1 },
        _ => throw new ArgumentOutOfRangeException(nameof(direction)),
    };

    public static char Arrow(this Direction direction) => direction switch
    {
        Direction.Up => '↑',
        Direction.Right => '→',
        Direction.Down => '↓',
        Direction.Left => '←',
        _ => throw new ArgumentOutOfRangeException(nameof(direction)),
    };
}
