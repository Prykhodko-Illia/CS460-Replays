namespace DungeonGame.Game.Commands;

/// <summary>
/// Every command played in one game, in order. With the game's seed it is the whole game: running the same
/// commands on a new game with that seed reaches the same state. Saved and loaded with the game, so a game
/// played over several saves and loads is still recorded from its first move. The Model only keeps it;
/// whoever writes replays reads it.
/// </summary>
public sealed class GameRecording
{
    private readonly List<GameCommand> commands = new();

    public IReadOnlyList<GameCommand> Commands => commands;

    /// <summary>
    /// Whether <see cref="Commands"/> starts at the game's first move. <c>false</c> for a game loaded from a
    /// save written before games were recorded: its earlier moves are unknown, so it cannot be replayed.
    /// </summary>
    public bool FromStart { get; private set; } = true;

    public void Add(GameCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        commands.Add(command);
    }

    /// <summary>Continues a loaded game's recording; <c>null</c>: the save has none.</summary>
    public void Restore(IEnumerable<GameCommand>? saved)
    {
        commands.Clear();
        if (saved is null)
        {
            FromStart = false;
            return;
        }
        foreach (var command in saved)
            Add(command ?? throw new ArgumentException("A recorded command is missing.", nameof(saved)));
        FromStart = true;
    }
}
