using System.Text.Json;
using DungeonGame.Game.Replays;

namespace DungeonGame.Replays;

/// <summary>
/// The id tables in one JSON file, <c>{ "servers": { local id: server id }, "games": { game id: local id } }</c>,
/// read when it is made and written after every change (next to it first). A file that cannot be read starts
/// empty.
/// </summary>
public sealed class FileReplayIdMappingStore : IReplayIdMappingStore
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    private readonly string path;
    private readonly Lock gate = new();
    private readonly Tables tables;

    private sealed record Tables(Dictionary<string, string> Servers, Dictionary<string, string> Games);

    public FileReplayIdMappingStore(string path)
    {
        this.path = path;
        tables = Load(path);
    }

    public Task<ReplayId?> FindServerIdAsync(ReplayId localId)
    {
        lock (gate)
            return Task.FromResult(tables.Servers.TryGetValue(localId.Value, out var id) ? new ReplayId(id) : null);
    }

    public Task SetServerIdAsync(ReplayId localId, ReplayId serverId)
    {
        lock (gate)
        {
            tables.Servers[localId.Value] = serverId.Value;
            Save();
        }
        return Task.CompletedTask;
    }

    public Task<ReplayId?> FindLocalIdAsync(string gameId)
    {
        lock (gate)
            return Task.FromResult(tables.Games.TryGetValue(gameId, out var id) ? new ReplayId(id) : null);
    }

    public Task SetLocalIdAsync(string gameId, ReplayId localId)
    {
        lock (gate)
        {
            tables.Games[gameId] = localId.Value;
            Save();
        }
        return Task.CompletedTask;
    }

    /// <exception cref="IOException">The file cannot be written.</exception>
    private void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(tables, Json));
        File.Move(temporary, path, overwrite: true);
    }

    private static Tables Load(string path)
    {
        try
        {
            if (File.Exists(path) && JsonSerializer.Deserialize<Tables>(File.ReadAllText(path), Json) is { Servers: not null, Games: not null } read)
                return read;
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            // An unreadable file: start empty; the next change writes a new one.
        }
        return new Tables(new Dictionary<string, string>(), new Dictionary<string, string>());
    }
}
