using DungeonGame.Game.Replays;
using DungeonGame.Logging;

namespace DungeonGame.Replays;

/// <summary>
/// A decorator around another replay store (the HTTP one): the game never waits for the server and never fails
/// because of it. Create, Append and Complete only add an entry to the <see cref="ReplayQueue"/> on disk and answer
/// at once: Create with a new local id (<c>local-…</c>), Append and Complete with success. A background dispatcher
/// sends the queue to <paramref name="inner"/> in order, right after start (so what a previous run left is sent),
/// when an entry is added, and on a timer. An entry is removed only once the server confirms it; while the server
/// is down or does not answer, it waits. An entry the server refuses (a conflict, an invalid batch) is moved to the
/// file of refused entries, and nothing more of that replay is sent. The local id is mapped to the server's when its
/// Create is confirmed (<see cref="IReplayIdMappingStore"/>); <see cref="GetAsync"/> takes either.
/// </summary>
public sealed class OfflineReplayStore : IReplayStore, IDisposable
{
    public const string LocalPrefix = "local-";

    private static readonly TimeSpan ExitBudget = TimeSpan.FromSeconds(2);

    private readonly IReplayStore inner;
    private readonly ReplayQueue queue;
    private readonly IReplayIdMappingStore ids;
    private readonly Log log;
    private readonly TimeSpan interval;
    private readonly SemaphoreSlim wake = new(0);
    private readonly CancellationTokenSource stopping = new();
    private readonly Task dispatcher;
    private volatile bool offline;
    private bool disposed;

    /// <param name="interval">How often the dispatcher tries again when nothing new was added.</param>
    public OfflineReplayStore(IReplayStore inner, ReplayQueue queue, IReplayIdMappingStore ids, Log log, TimeSpan? interval = null)
    {
        this.inner = inner;
        this.queue = queue;
        this.ids = ids;
        this.log = log;
        this.interval = interval ?? TimeSpan.FromSeconds(5);
        if (queue.Count > 0)
            log.Info($"replay queue: {queue.Count} entries from an earlier run wait for the server");
        dispatcher = Task.Run(DispatchAsync);
    }

    public static bool IsLocal(ReplayId id) => id.Value.StartsWith(LocalPrefix, StringComparison.Ordinal);

    public async Task<StoreResult<ReplayId>> CreateAsync(ReplayMetadata metadata)
    {
        var local = new ReplayId(LocalPrefix + Guid.NewGuid().ToString("N")[..12]);
        try
        {
            await queue.EnqueueAsync(id => new ReplayQueueEntry(id, ReplayOperation.Create, local.Value, Metadata: metadata));
            await ids.SetLocalIdAsync(metadata.GameId, local);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new StoreResult<ReplayId>(false, null, Unavailable(e));
        }
        Wake();
        return new StoreResult<ReplayId>(true, local, null);
    }

    public async Task<AppendResult> AppendAsync(ReplayId id, CommandBatch batch)
    {
        try
        {
            await queue.EnqueueAsync(entryId => new ReplayQueueEntry(entryId, ReplayOperation.Append, id.Value, Batch: batch));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new AppendResult(false, false, batch.FromSeq - 1, Unavailable(e));
        }
        Wake();
        return new AppendResult(true, false, batch.FromSeq + batch.Commands.Count - 1, null);
    }

    public async Task<CompleteResult> CompleteAsync(ReplayId id, ReplayCompletion completion)
    {
        try
        {
            await queue.EnqueueAsync(entryId => new ReplayQueueEntry(entryId, ReplayOperation.Complete, id.Value, Completion: completion));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new CompleteResult(false, 0, Unavailable(e));
        }
        Wake();
        return new CompleteResult(true, completion.FinalSeq, null);
    }

    /// <summary>A server id is read from the server; a local one through the mapping, once its Create is confirmed.</summary>
    public async Task<StoreResult<ReplayDocument>> GetAsync(ReplayId id)
    {
        if (!IsLocal(id))
            return await inner.GetAsync(id);
        if (await ids.FindServerIdAsync(id) is not { } server)
            return new StoreResult<ReplayDocument>(false, null, queue.IsRejected(id.Value)
                ? new ReplayError(ReplayErrorCode.Conflict, $"Replay {id} was refused by the server; see the file of refused entries.")
                : new ReplayError(ReplayErrorCode.Unavailable, $"Replay {id} has not reached the server yet; it waits in the replay queue."));
        return await inner.GetAsync(server);
    }

    /// <summary>
    /// Stops the dispatcher. While the server answers, it may send what still waits for at most two seconds in all
    /// (as analytics does at exit); what is left stays in the queue on disk for the next run.
    /// </summary>
    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        Wake();
        while (queue.Count > 0 && !offline && clock.Elapsed < ExitBudget && !dispatcher.IsCompleted)
            Thread.Sleep(20);
        stopping.Cancel();
        try
        {
            var left = ExitBudget - clock.Elapsed;
            dispatcher.Wait(left > TimeSpan.Zero ? left : TimeSpan.Zero);
        }
        catch (AggregateException)
        {
            // The dispatcher was cancelled.
        }
        if (queue.Count > 0)
            log.Info($"replay queue: {queue.Count} entries wait for the next run");
    }

    private void Wake()
    {
        if (wake.CurrentCount == 0)
            wake.Release();
    }

    private async Task DispatchAsync()
    {
        var token = stopping.Token;
        while (!token.IsCancellationRequested)
        {
            try
            {
                await SendAllAsync(token);
                await wake.WaitAsync(interval, token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception e)
            {
                log.Error($"replay queue: the dispatcher failed and goes on: {e}");
            }
        }
    }

    /// <summary>Sends the entries in order until the queue is empty or the server cannot take the next one.</summary>
    private async Task SendAllAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested && await queue.PeekAsync() is { } entry)
        {
            var error = await SendAsync(entry);
            if (error is { Code: ReplayErrorCode.Unavailable })
            {
                if (!offline)
                    log.Warning($"replay queue: the server cannot take entries now ({error.Message}); {queue.Count} wait");
                offline = true;
                return;
            }
            if (offline)
                log.Info("replay queue: the server answers again");
            offline = false;
            if (error is not null)
            {
                var reason = $"{error.Code}{(error.Conflict is { } conflict ? $" ({conflict})" : "")}: {error.Message}";
                if (!await queue.RejectAsync(entry, reason))
                    log.Warning("replay queue: the file of refused entries cannot be written");
                log.Warning($"replay queue: {entry.Operation} of {entry.LocalId} refused by the server ({reason}); " +
                            "it and the rest of this replay are moved to the refused entries and not sent");
            }
            else if (!await queue.RemoveAsync(entry.Id))
            {
                log.Warning("replay queue: the queue file cannot be written; a confirmed entry may be sent again");
            }
        }
    }

    /// <returns><c>null</c> when the server confirmed the entry, otherwise why not.</returns>
    private async Task<ReplayError?> SendAsync(ReplayQueueEntry entry)
    {
        var local = new ReplayId(entry.LocalId);
        if (entry.Operation == ReplayOperation.Create)
        {
            if (entry.Metadata is not { } metadata)
                return new ReplayError(ReplayErrorCode.InvalidBatch, "The queue entry has no metadata.");
            // A fork of a replay that was still local when it was taken over: its parent has the server's id by now.
            if (metadata.ParentId is { } parent && IsLocal(new ReplayId(parent)) && await ids.FindServerIdAsync(new ReplayId(parent)) is { } parentOnServer)
                metadata = metadata with { ParentId = parentOnServer.Value };
            var created = await inner.CreateAsync(metadata);
            if (created is not { Ok: true, Value: { } server })
                return created.Error ?? new ReplayError(ReplayErrorCode.Unavailable, "no answer");
            await ids.SetServerIdAsync(local, server);
            log.Info($"replay queue: {local} is replay {server} on the server");
            return null;
        }

        if (await ids.FindServerIdAsync(local) is not { } serverId)
            return new ReplayError(ReplayErrorCode.NotFound, $"The Create of {local} was never confirmed by the server.");
        return entry switch
        {
            { Operation: ReplayOperation.Append, Batch: { } batch } => (await inner.AppendAsync(serverId, batch)).Error,
            { Operation: ReplayOperation.Complete, Completion: { } completion } => (await inner.CompleteAsync(serverId, completion)).Error,
            _ => new ReplayError(ReplayErrorCode.InvalidBatch, $"The queue entry {entry.Id} has no {entry.Operation} data."),
        };
    }

    private static ReplayError Unavailable(Exception e) =>
        new(ReplayErrorCode.Unavailable, $"the replay queue cannot be written: {e.Message}");
}
