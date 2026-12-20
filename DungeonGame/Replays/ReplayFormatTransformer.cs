using System.Text.Json.Nodes;

namespace DungeonGame.Replays;

/// <summary>
/// Brings a replay file of any version this game knows to the current one (<see cref="ReplayFile.CurrentVersion"/>),
/// as JSON, before it is read: version 1 (Assignment 2) gets no snapshots and Normal when it has no difficulty;
/// version 2 is already current. The file on disk is never rewritten. A new version means one more step here.
/// </summary>
public static class ReplayFormatTransformer
{
    /// <exception cref="InvalidDataException">The file has no version, or one this game does not know.</exception>
    public static JsonObject ToCurrent(JsonObject file, string source)
    {
        int version;
        try
        {
            version = file["version"]?.GetValue<int>() ?? throw new InvalidDataException($"Replay '{source}' has no version.");
        }
        catch (Exception e) when (e is InvalidOperationException or FormatException)
        {
            throw new InvalidDataException($"Replay '{source}' has a version that is not a number.", e);
        }
        return version switch
        {
            1 => FromVersion1(file),
            ReplayFile.CurrentVersion => file,
            _ => throw new InvalidDataException(
                $"Replay '{source}' has version {version}; this game reads versions 1 and {ReplayFile.CurrentVersion}."),
        };
    }

    /// <summary>Version 1 to 2: the same game; no snapshots; a replay recorded before difficulties is Normal.</summary>
    private static JsonObject FromVersion1(JsonObject version1)
    {
        var version2 = (JsonObject)version1.DeepClone();
        version2["version"] = 2;
        if (version2["difficulty"] is null)
            version2["difficulty"] = Game.Difficulty.Normal.Name;
        version2["snapshots"] = new JsonArray();
        return version2;
    }
}
