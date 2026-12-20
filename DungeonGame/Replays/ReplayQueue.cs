using System.Text.Json;
using System.Text.Json.Serialization;
using DungeonGame.Logging;

namespace DungeonGame.Replays;

/// <summary>
/// The one ordered queue of <see cref="OfflineReplayStore"/>: every Create, Append and Complete waiting for the
/// server, one JSON line each, in <paramref name="path"/>. It is read once when it is made, so what a previous run
/// left is sent too; every change is written back at once. An entry the server refused is moved to
/// <paramref name="rejectedPath"/> with the reason, and so is every later entry of the same replay: nothing more
/// of that replay is sent. One semaphore guards it, so the game adding entries and the dispatcher taking them
/// never change it at the same time.
/// </summary>
public sealed class ReplayQueue
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly string path;
    private readonly string rejectedPath;
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly List<ReplayQueueEntry> entries = new();
    private readonly HashSet<string> rejected = new();
    private long lastId;

    /// <exception cref="IOException">The queue cannot be read.</exception>
    public ReplayQueue(string path, string rejectedPath, Log log)
    {
        this.path = path;
        this.rejectedPath = rejectedPath;
        foreach (var entry in Read(rejectedPath, log))
            rejected.Add(entry.LocalId);
        entries.AddRange(Read(path, log));
        lastId = entries.Select(entry => entry.Id).DefaultIfEmpty(0).Max();
    }

    /// <summary>How many entries wait.</summary>
    public int Count => entries.Count;

    /// <summary>
    /// Adds an entry for <paramref name="localId"/> at the end; it gets the next number. An entry of a refused
    /// replay goes straight to the refused ones.
    /// </summary>
    /// <exception cref="IOException">The queue cannot be written; nothing was added.</exception>
    public async Task<ReplayQueueEntry> EnqueueAsync(Func<long, ReplayQueueEntry> entryWithId)
    {
        await gate.WaitAsync();
        try
        {
            var entry = entryWithId(lastId + 1);
            if (rejected.Contains(entry.LocalId))
            {
                Append(rejectedPath, [entry with { Reason = "an earlier entry of this replay was refused" }]);
            }
            else
            {
                entries.Add(entry);
                if (!Save())
                {
                    entries.RemoveAt(entries.Count - 1);
                    throw new IOException($"The replay queue '{path}' cannot be written.");
                }
            }
            lastId = entry.Id;
            return entry;
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>The first entry, or <c>null</c> when nothing waits.</summary>
    public async Task<ReplayQueueEntry?> PeekAsync()
    {
        await gate.WaitAsync();
        try
        {
            return entries.FirstOrDefault();
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>Removes the entry the server confirmed.</summary>
    /// <returns>Whether the queue on disk is up to date.</returns>
    public async Task<bool> RemoveAsync(long id)
    {
        await gate.WaitAsync();
        try
        {
            entries.RemoveAll(entry => entry.Id == id);
            return Save();
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>
    /// Moves <paramref name="refused"/> and every later entry of its replay to the refused ones, with
    /// <paramref name="reason"/>; later entries of that replay go there too.
    /// </summary>
    /// <returns>Whether both files are up to date.</returns>
    public async Task<bool> RejectAsync(ReplayQueueEntry refused, string reason)
    {
        await gate.WaitAsync();
        try
        {
            rejected.Add(refused.LocalId);
            var moved = entries.Where(entry => entry.LocalId == refused.LocalId).ToList();
            var written = Append(rejectedPath, moved.Select(entry => entry with
            {
                Reason = entry.Id == refused.Id ? reason : "an earlier entry of this replay was refused",
            }));
            entries.RemoveAll(entry => entry.LocalId == refused.LocalId);
            return Save() && written;
        }
        finally
        {
            gate.Release();
        }
    }

    public bool IsRejected(string localId)
    {
        gate.Wait();
        try
        {
            return rejected.Contains(localId);
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>Writes the whole queue next to it first, so a failed write never leaves half a queue behind.</summary>
    private bool Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            var temporary = path + ".tmp";
            File.WriteAllLines(temporary, entries.Select(entry => JsonSerializer.Serialize(entry, Json)));
            File.Move(temporary, path, overwrite: true);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static bool Append(string file, IEnumerable<ReplayQueueEntry> moved)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file))!);
            File.AppendAllLines(file, moved.Select(entry => JsonSerializer.Serialize(entry, Json)));
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>The entries of <paramref name="file"/>; a line that cannot be read is skipped, with a warning.</summary>
    private static List<ReplayQueueEntry> Read(string file, Log log)
    {
        var read = new List<ReplayQueueEntry>();
        if (!File.Exists(file))
            return read;
        var number = 0;
        foreach (var line in File.ReadLines(file))
        {
            number++;
            if (string.IsNullOrWhiteSpace(line))
                continue;
            try
            {
                if (JsonSerializer.Deserialize<ReplayQueueEntry>(line, Json) is { LocalId: not null } entry)
                    read.Add(entry);
                else
                    log.Warning($"replay queue: line {number} of {file} is incomplete; skipped");
            }
            catch (JsonException e)
            {
                log.Warning($"replay queue: line {number} of {file} is damaged ({e.Message}); skipped");
            }
        }
        return read;
    }
}
