using System.Text.Json;
using System.Text.Json.Serialization;
using DungeonGame.Logging;

namespace DungeonGame.Analytics;

/// <summary>
/// One usage event, in the shape of Amplitude's HTTP API (fields in snake_case). No names or other personal
/// data: the device is a random id stored on this computer.
/// </summary>
/// <param name="Time">Milliseconds since 1970 (UTC).</param>
/// <param name="SessionId">When the application started, in the same milliseconds: one session per run.</param>
/// <param name="InsertId">Unique per event: Amplitude ignores a second copy, so resending after a failure is safe.</param>
public sealed record AnalyticsEvent(
    string EventType,
    string DeviceId,
    long SessionId,
    long Time,
    string InsertId,
    string Platform,
    IReadOnlyDictionary<string, object> EventProperties)
{
    public static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };
}

/// <summary>Where events go: Amplitude, a file, or nowhere. Never blocks the caller on the network.</summary>
public interface IAnalyticsSender : IDisposable
{
    /// <summary>Takes the event; sending (if any) happens later, away from the game.</summary>
    void Enqueue(AnalyticsEvent e);
}

/// <summary>
/// The game's analytics: <see cref="Track"/> an event by name with a few properties. Made once in
/// <c>Program</c> from the start-up options (<see cref="Create"/>); disposing it sends what is left, for at
/// most two seconds. Without a key, with <c>--no-analytics</c> or when anything about it fails, the game works
/// as before: tracking is then a no-op or the failure is written to the log.
/// </summary>
public sealed class GameAnalytics : IDisposable
{
    public const string ApiKeyVariable = "AMPLITUDE_API_KEY";

    private readonly IAnalyticsSender? sender;
    private readonly string deviceId;
    private readonly string platform;
    private readonly TimeProvider time;
    private readonly long sessionId;

    public GameAnalytics(IAnalyticsSender? sender, string deviceId, string platform, TimeProvider? clock = null)
    {
        this.sender = sender;
        this.deviceId = deviceId;
        this.platform = platform;
        time = clock ?? TimeProvider.System;
        sessionId = time.GetUtcNow().ToUnixTimeMilliseconds();
    }

    /// <summary>Whether events go anywhere.</summary>
    public bool IsOn => sender is not null;

    /// <summary>Records <paramref name="eventType"/> (e.g. <c>enemy_defeated</c>) with its properties.</summary>
    public void Track(string eventType, params (string Name, object Value)[] properties)
    {
        if (sender is null)
            return;
        sender.Enqueue(new AnalyticsEvent(
            eventType, deviceId, sessionId, time.GetUtcNow().ToUnixTimeMilliseconds(), Guid.NewGuid().ToString("N"), platform,
            properties.ToDictionary(p => p.Name, p => p.Value)));
    }

    public void Dispose() => sender?.Dispose();

    /// <summary>
    /// Analytics as the options ask: none with <c>--no-analytics</c>; JSON lines to <c>--analytics-file</c>;
    /// otherwise Amplitude if <see cref="ApiKeyVariable"/> is set, else none.
    /// </summary>
    /// <param name="deviceIdFile">Where the device's random id is kept.</param>
    public static GameAnalytics Create(StartupOptions options, string deviceIdFile, Log log)
    {
        var platform = options.IsGui ? "window" : "console";
        if (options.ReplayFile is not null)
        {
            log.Info("analytics: off (replay)");
            return new GameAnalytics(null, "", platform);
        }
        if (options.NoAnalytics)
        {
            log.Info("analytics: off (--no-analytics)");
            return new GameAnalytics(null, "", platform);
        }
        if (options.AnalyticsFile is { } file)
        {
            log.Info($"analytics: written to {file}");
            return new GameAnalytics(new JsonLinesSender(file, log), DeviceId.Load(deviceIdFile, log), platform);
        }
        if (Environment.GetEnvironmentVariable(ApiKeyVariable) is { Length: > 0 } key)
        {
            log.Info("analytics: sent to Amplitude");
            return new GameAnalytics(new AmplitudeSender(key, log), DeviceId.Load(deviceIdFile, log), platform);
        }
        log.Info($"analytics: off ({ApiKeyVariable} is not set)");
        return new GameAnalytics(null, "", platform);
    }
}

/// <summary>The device's id: random, made on first use and kept in a file, so the same computer keeps it.</summary>
public static class DeviceId
{
    public static string Load(string file, Log log)
    {
        try
        {
            if (File.Exists(file) && File.ReadAllText(file).Trim() is { Length: >= 5 } saved)
                return saved;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log.Warning($"analytics: can't read the device id: {e.Message}");
        }

        var id = Guid.NewGuid().ToString();
        try
        {
            File.WriteAllText(file, id);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log.Warning($"analytics: can't keep the device id, this run uses a new one: {e.Message}");
        }
        return id;
    }
}

/// <summary><c>--analytics-file</c>: every event as one JSON line, appended at once. A failed write is logged and the event lost.</summary>
public sealed class JsonLinesSender(string path, Log log) : IAnalyticsSender
{
    private StreamWriter? writer;

    public void Enqueue(AnalyticsEvent e)
    {
        try
        {
            writer ??= new StreamWriter(new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.Read)) { AutoFlush = true };
            writer.WriteLine(JsonSerializer.Serialize(e, AnalyticsEvent.Json));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            log.Warning($"analytics: can't write {path}: {ex.Message}");
        }
    }

    public void Dispose() => writer?.Dispose();
}
