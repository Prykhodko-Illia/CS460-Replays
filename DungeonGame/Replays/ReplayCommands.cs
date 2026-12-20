using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using DungeonGame.Game.Commands;
using DungeonGame.Game.Replays;
using DungeonGame.Game.Saves;

namespace DungeonGame.Replays;

/// <summary>
/// Turns the game's commands and states into what a replay store keeps (<see cref="ReplayCommand"/>,
/// <see cref="ReplayCompletion"/>) and back. Commands and states are JSON as in saves
/// (<see cref="GameSerializer.JsonOptions"/>); every hash is the SHA-256 of the UTF-8 text, in lower-case hex.
/// </summary>
public static class ReplayCommands
{
    /// <summary>
    /// Fields of the state that a playback does not compare, and that the final hash leaves out: the game id (a
    /// replay is a new game), the messages (their words depend on the profile, e.g. an achievement is announced
    /// only the first time) and the commands (they are what is replayed).
    /// </summary>
    private static readonly string[] NotCompared = ["gameId", "log", "messages", "commands"];

    public static string Sha256(string text) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    /// <summary>Command number <paramref name="seq"/> (from 1) of a replay.</summary>
    public static ReplayCommand ToReplay(int seq, GameCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        var json = JsonSerializer.Serialize(command, GameSerializer.JsonOptions);
        return new ReplayCommand(seq, command.GetType().Name, json, Sha256(json));
    }

    /// <exception cref="InvalidDataException">The payload is not a command of this game.</exception>
    public static GameCommand ToGame(ReplayCommand command)
    {
        try
        {
            return JsonSerializer.Deserialize<GameCommand>(command.JsonPayload, GameSerializer.JsonOptions)
                   ?? throw new InvalidDataException($"Command {command.Seq} is empty.");
        }
        catch (Exception e) when (e is JsonException or NotSupportedException)
        {
            throw new InvalidDataException($"Command {command.Seq} ({command.Type}) is not a command of this game: {e.Message}", e);
        }
    }

    /// <summary>
    /// A replay that ends after command <paramref name="finalSeq"/> in state <paramref name="final"/>, with the
    /// <paramref name="snapshots"/> taken while it was played, if any.
    /// </summary>
    public static ReplayCompletion Completion(int finalSeq, GameSnapshot final, IReadOnlyList<ReplaySnapshot>? snapshots = null)
    {
        ArgumentNullException.ThrowIfNull(final);
        var state = final with { Commands = null }; // the commands are kept next to it, once
        return new ReplayCompletion(finalSeq, JsonSerializer.Serialize(state, GameSerializer.JsonOptions), FinalHash(state), snapshots);
    }

    /// <summary>The state of <paramref name="state"/> after <paramref name="step"/> commands, as a replay keeps it (no commands).</summary>
    public static ReplaySnapshot Snapshot(int step, GameSnapshot state) =>
        new(step, JsonSerializer.Serialize(state with { Commands = null }, GameSerializer.JsonOptions));

    /// <exception cref="InvalidDataException">The JSON is not a state of this game.</exception>
    public static GameSnapshot FinalState(ReplayCompletion completion) => State(completion.FinalStateJson);

    /// <summary>A state of this game from its JSON (a final state or a snapshot).</summary>
    /// <exception cref="InvalidDataException">The JSON is not a state of this game.</exception>
    public static GameSnapshot State(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<GameSnapshot>(json, GameSerializer.JsonOptions)
                   ?? throw new InvalidDataException("The state is empty.");
        }
        catch (JsonException e)
        {
            throw new InvalidDataException($"The state is damaged: {e.Message}", e);
        }
    }

    /// <summary>The SHA-256 of the compared fields of <paramref name="state"/>, with object keys sorted.</summary>
    public static string FinalHash(GameSnapshot state) => Sha256(Sorted(Compared(state))!.ToJsonString());

    /// <summary>
    /// The compared fields of <paramref name="actual"/> that differ from <paramref name="expected"/> (e.g.
    /// <c>mapObjects</c>, <c>turnNumber</c>); empty when the playback reached the recorded state.
    /// </summary>
    public static IReadOnlyList<string> Differences(GameSnapshot expected, GameSnapshot actual)
    {
        var recorded = Compared(expected);
        var reached = Compared(actual);
        return recorded.Select(field => field.Key)
            .Union(reached.Select(field => field.Key))
            .Where(field => !JsonNode.DeepEquals(recorded[field], reached[field]))
            .ToList();
    }

    private static JsonObject Compared(GameSnapshot state)
    {
        // A state written before difficulties has none: it is Normal, as the playback's game.
        var normal = state with { Difficulty = Game.Difficulty.FromName(state.Difficulty).Name };
        var json = JsonSerializer.SerializeToNode(normal, GameSerializer.JsonOptions)!.AsObject();
        foreach (var field in NotCompared)
            json.Remove(field);
        return json;
    }

    private static JsonNode? Sorted(JsonNode? node) => node switch
    {
        JsonObject o => new JsonObject(o.OrderBy(field => field.Key, StringComparer.Ordinal)
            .Select(field => KeyValuePair.Create(field.Key, Sorted(field.Value)))),
        JsonArray a => new JsonArray(a.Select(Sorted).ToArray()),
        _ => node?.DeepClone(),
    };
}
