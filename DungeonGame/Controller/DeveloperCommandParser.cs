using System.Text.RegularExpressions;
using DungeonGame.Game;
using DungeonGame.Game.Commands;
using DungeonGame.Messages;
using DungeonMapStarter;

namespace DungeonGame.Controller;

/// <summary>
/// Turns a typed developer command (<c>spawn goblin right</c>) into a <see cref="DeveloperCommand"/>. One line
/// per command in <see cref="commands"/>: its name, how it is typed, and how its arguments are read. Adding a
/// command means its record, its operation in <see cref="DeveloperHandler"/> and its line here; the gameplay
/// commands and keys do not change. Names of enemies and items are their kinds, case and spaces ignored
/// (<c>skeleton archer</c>, <c>frost scroll</c>).
/// </summary>
public sealed partial class DeveloperCommandParser
{
    /// <param name="Usage">How the command is typed.</param>
    /// <param name="Help">What the arguments may be, shown on the prompt; <c>null</c> if nothing to add.</param>
    private sealed record Entry(string Usage, string? Help, Func<IReadOnlyList<string>, DeveloperCommand?> Read);

    private readonly Dictionary<string, Entry> commands = new(StringComparer.OrdinalIgnoreCase)
    {
        ["spawn"] = new("spawn <enemy> <up|down|left|right>", $"enemies: {Names<EnemyKind>()}",
            args => args.Count >= 2 && TryName<EnemyKind>(args.SkipLast(1), out var enemy) && TryName<Direction>(args.TakeLast(1), out var direction)
                ? new SpawnCommand(enemy, direction)
                : null),
        ["give"] = new("give <item>", $"items: {Names<ItemKind>()}",
            args => args.Count >= 1 && TryName<ItemKind>(args, out var item) ? new GiveCommand(item) : null),
        ["heal"] = new("heal", null, args => args.Count == 0 ? new HealCommand() : null),
        ["reveal"] = new("reveal", null, args => args.Count == 0 ? new RevealCommand() : null),
        ["teleport"] = new("teleport <x> <y>", "x: the map column, y: the row, both from 0",
            args => args.Count == 2 && int.TryParse(args[0], out var x) && int.TryParse(args[1], out var y) ? new TeleportCommand(x, y) : null),
    };

    /// <summary>How every command is typed, for the prompt.</summary>
    public IReadOnlyList<string> Usages =>
        commands.Values.Select(entry => entry.Help is null ? entry.Usage : $"{entry.Usage}   ({entry.Help})").ToList();

    /// <returns>The command, or <c>null</c> with <paramref name="error"/> saying what is wrong.</returns>
    public DeveloperCommand? Parse(string text, out Message? error)
    {
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        error = null;
        if (words.Length == 0 || !commands.TryGetValue(words[0], out var entry))
        {
            error = new UnknownDeveloperCommand(words.FirstOrDefault() ?? "");
            return null;
        }
        if (entry.Read(words[1..]) is { } command)
            return command;
        error = new DeveloperCommandUsage(entry.Usage);
        return null;
    }

    /// <summary>A kind by its name, typed in one or more words: <c>small slime</c> is <c>SmallSlime</c>.</summary>
    private static bool TryName<T>(IEnumerable<string> words, out T value) where T : struct, Enum
    {
        var name = string.Concat(words).Replace("-", "").Replace("_", "");
        return Enum.TryParse(name, ignoreCase: true, out value) && Enum.IsDefined(value) && !int.TryParse(name, out _);
    }

    /// <summary>The names of every kind of <typeparamref name="T"/> as they are typed: <c>small slime</c>.</summary>
    private static string Names<T>() where T : struct, Enum =>
        string.Join(", ", Enum.GetNames<T>().Select(name => WordStart().Replace(name, " $1").Trim().ToLowerInvariant()));

    [GeneratedRegex("([A-Z])")]
    private static partial Regex WordStart();
}
