using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using DungeonGame.Game.Commands;
using DungeonGame.Game.Saves;

namespace DungeonGame.Replays;

/// <summary>A state kept in a replay file: after the first <paramref name="Step"/> commands, without the commands.</summary>
public sealed record ReplayFileSnapshot(int Step, GameSnapshot State);

/// <summary>
/// One finished replay, as written to <c>replays/</c> (version 2): the seed and difficulty, every command in order,
/// the state the game had after the last one (<paramref name="Final"/>, a save snapshot), so a playback can check
/// that it reached the same state (<see cref="ReplayCommands.Differences"/>), and <paramref name="Snapshots"/>, states
/// every N commands, which a playback restores from instead of playing from the start. A fork (R5) also has
/// <paramref name="ParentId"/> and <paramref name="ForkAt"/>; they are left out of the file otherwise. Older files
/// (version 1) are read through <see cref="ReplayFormatTransformer"/>.
/// </summary>
public sealed record ReplayFile(
    int Version,
    string GameId,
    int Seed,
    IReadOnlyList<GameCommand> Commands,
    GameSnapshot Final,
    string? Difficulty = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ParentId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? ForkAt = null,
    IReadOnlyList<ReplayFileSnapshot>? Snapshots = null)
{
    public const int CurrentVersion = 2;

    /// <summary>Reads a replay file of version 1 or 2, as version 2. The file itself is not changed.</summary>
    /// <exception cref="InvalidDataException">The file is not a replay this version can read.</exception>
    public static ReplayFile Read(string path)
    {
        ReplayFile? replay;
        try
        {
            if (JsonNode.Parse(File.ReadAllText(path)) is not JsonObject file)
                throw new InvalidDataException($"Replay '{path}' is not a JSON object.");
            replay = ReplayFormatTransformer.ToCurrent(file, path).Deserialize<ReplayFile>(GameSerializer.JsonOptions);
        }
        catch (JsonException e)
        {
            throw new InvalidDataException($"Replay '{path}' is damaged: {e.Message}", e);
        }
        if (replay is not { Commands: not null, Final: not null, Difficulty: not null, Snapshots: not null }
            || replay.Commands.Any(command => command is null)
            || replay.Snapshots.Any(snapshot => snapshot?.State is null))
            throw new InvalidDataException($"Replay '{path}' is incomplete.");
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
