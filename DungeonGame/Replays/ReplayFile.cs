using System.Text.Json;
using System.Text.Json.Nodes;
using DungeonGame.Game.Commands;
using DungeonGame.Game.Saves;

namespace DungeonGame.Replays;

/// <summary>
/// One recorded game, as written to <c>replays/</c>: the seed and difficulty (none in older replays: Normal),
/// every command in order, and the state the game
/// had after the last one (<paramref name="Final"/>, a save snapshot), so a playback can check that it reached
/// the same state.
/// </summary>
public sealed record ReplayFile(int Version, string GameId, int Seed, IReadOnlyList<GameCommand> Commands, GameSnapshot Final, string? Difficulty = null)
{
    public const int CurrentVersion = 1;

    /// <summary>
    /// Fields of the snapshot that are not compared: the game id (a replay is a new game), the messages
    /// (their words depend on the profile, e.g. an achievement is announced only the first time) and the
    /// commands (they are what is replayed).
    /// </summary>
    private static readonly string[] NotCompared = ["gameId", "log", "messages", "commands"];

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

    /// <summary>
    /// The fields of <paramref name="actual"/> that differ from <see cref="Final"/> (e.g. <c>mapObjects</c>,
    /// <c>turnNumber</c>); empty when the playback reached the recorded state.
    /// </summary>
    public IReadOnlyList<string> Differences(GameSnapshot actual)
    {
        // A snapshot written before difficulties has none: it is Normal, as the playback's game.
        var expected = ToJson(Final with { Difficulty = Game.Difficulty.FromName(Final.Difficulty).Name });
        var reached = ToJson(actual);
        return expected.Select(field => field.Key)
            .Union(reached.Select(field => field.Key))
            .Where(field => !NotCompared.Contains(field) && !JsonNode.DeepEquals(expected[field], reached[field]))
            .ToList();
    }

    private static JsonObject ToJson(GameSnapshot snapshot) =>
        JsonSerializer.SerializeToNode(snapshot, GameSerializer.JsonOptions)!.AsObject();
}
