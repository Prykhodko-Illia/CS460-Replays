using System.Text.Json;
using DungeonGame.Game.Commands;
using DungeonGame.Game.Saves;

namespace DungeonGame.Replays;

/// <summary>
/// One recorded game, as written to <c>replays/</c>: the seed and difficulty (none in older replays: Normal),
/// every command in order, and the state the game
/// had after the last one (<paramref name="Final"/>, a save snapshot), so a playback can check that it reached
/// the same state. The comparison is <see cref="ReplayCommands.Differences"/>.
/// </summary>
/// <remarks>A fork (R5) also has <paramref name="ParentId"/> and <paramref name="ForkAt"/>; they are left out of the file otherwise.</remarks>
public sealed record ReplayFile(
    int Version,
    string GameId,
    int Seed,
    IReadOnlyList<GameCommand> Commands,
    GameSnapshot Final,
    string? Difficulty = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] string? ParentId = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] int? ForkAt = null)
{
    public const int CurrentVersion = 1;

    /// <exception cref="InvalidDataException">The file is not a replay this version can read.</exception>
    public static ReplayFile Read(string path)
    {
        ReplayFile? replay;
        try
        {
            replay = JsonSerializer.Deserialize<ReplayFile>(File.ReadAllText(path), GameSerializer.JsonOptions);
        }
        catch (JsonException e)
        {
            throw new InvalidDataException($"Replay '{path}' is damaged: {e.Message}", e);
        }
        if (replay is not { Commands: not null, Final: not null } || replay.Commands.Any(command => command is null))
            throw new InvalidDataException($"Replay '{path}' is incomplete.");
        if (replay.Version != CurrentVersion)
            throw new InvalidDataException($"Replay version {replay.Version} is not supported.");
        _ = Game.Difficulty.FromName(replay.Difficulty); // an unknown difficulty: InvalidDataException
        return replay;
    }

    /// <summary>Writes the replay; an earlier version of the same file is replaced only once the new one is written.</summary>
    public void Write(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(this, GameSerializer.JsonOptions));
        File.Move(temporary, path, overwrite: true);
    }
}
