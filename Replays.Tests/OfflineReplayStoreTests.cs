using System.Diagnostics;
using DungeonGame.Game.Commands;
using DungeonGame.Game.Replays;
using DungeonGame.Logging;
using DungeonGame.Replays;

namespace Replays.Tests;

/// <summary>
/// <see cref="OfflineReplayStore"/> around a "server" that can be switched off, slowed down or made to refuse:
/// a file store with the server's numbering rules.
/// </summary>
public sealed class OfflineReplayStoreTests : IDisposable
{
    private static readonly TimeSpan Fast = TimeSpan.FromMilliseconds(50);

    private readonly string directory = Path.Combine(Path.GetTempPath(), "offline-" + Guid.NewGuid().ToString("N"));
    private readonly Server server;
    private readonly Log log = new(new NoLog(), LogLevel.Error);

    public OfflineReplayStoreTests() => server = new Server(new FileReplayStore(Path.Combine(directory, "server")));

    public void Dispose()
    {
        if (Directory.Exists(directory))
            Directory.Delete(directory, recursive: true);
    }

    private string QueueFile => Path.Combine(directory, "replay-queue.jsonl");

    private string RefusedFile => Path.Combine(directory, "replay-queue.refused.jsonl");

    /// <summary>A new run of the game: the queue and the ids are read from disk again.</summary>
    private OfflineReplayStore Start() => new(server,
        new ReplayQueue(QueueFile, RefusedFile, log),
        new FileReplayIdMappingStore(Path.Combine(directory, "replay-ids.json")), log, Fast);

    private static CommandBatch Batch(int fromSeq, GameCommand command) => new(fromSeq, [ReplayCommands.ToReplay(fromSeq, command)]);

    private static ReplayCompletion Completion => new(2, "{\"turnNumber\":1}", "hash");

    private static async Task Until(Func<bool> condition)
    {
        var clock = Stopwatch.StartNew();
        while (!condition())
        {
            Assert.True(clock.Elapsed < TimeSpan.FromSeconds(10), "timed out");
            await Task.Delay(20);
        }
    }

    [Fact]
    public async Task With_the_server_down_everything_is_accepted_and_kept_on_disk()
    {
        server.Down = true;
        ReplayId id;
        using (var store = Start())
        {
            id = (await store.CreateAsync(new ReplayMetadata(42, "Normal", "g1"))).Value!;
            Assert.StartsWith(OfflineReplayStore.LocalPrefix, id.Value);
            Assert.Equal((true, 1), ((await store.AppendAsync(id, Batch(1, new StepCommand()))) is var a ? (a.Ok, a.LastSeq) : default));
            Assert.True((await store.AppendAsync(id, Batch(2, new WaitCommand()))).Ok);
            Assert.True((await store.CompleteAsync(id, Completion)).Ok);
            Assert.Equal(ReplayErrorCode.Unavailable, (await store.GetAsync(id)).Error!.Code);
        }
        Assert.Equal(4, File.ReadAllLines(QueueFile).Length);
        Assert.Empty(server.Received);
    }

    [Fact]
    public async Task After_a_restart_the_queue_is_sent_in_order()
    {
        server.Down = true;
        ReplayId id;
        using (var store = Start())
        {
            id = (await store.CreateAsync(new ReplayMetadata(42, "Normal", "g1"))).Value!;
            await store.AppendAsync(id, Batch(1, new StepCommand()));
            await store.AppendAsync(id, Batch(2, new WaitCommand()));
            await store.CompleteAsync(id, Completion);
        }

        server.Down = false;
        using (var store = Start())
        {
            await Until(() => File.ReadAllLines(QueueFile).Length == 0);
            Assert.Equal(["Create", "Append 1", "Append 2", "Complete"], server.Received);
            var document = (await store.GetAsync(id)).Value!;
            Assert.Equal((2, 2), (document.LastSeq, document.Completion!.FinalSeq));
        }
    }

    [Fact]
    public async Task A_server_that_does_not_answer_does_not_hold_the_game()
    {
        server.Hang = true;
        using var store = Start();
        var id = (await store.CreateAsync(new ReplayMetadata(42, "Normal", "g1"))).Value!;
        var clock = Stopwatch.StartNew();
        for (var seq = 1; seq <= 20; seq++)
            Assert.True((await store.AppendAsync(id, Batch(seq, new StepCommand()))).Ok);
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(1), $"20 appends took {clock.Elapsed}");
        server.Release();
    }

    [Fact]
    public async Task A_refused_entry_moves_with_the_rest_of_its_replay_and_others_go_on()
    {
        server.RefuseFromSeq = 2;
        using var store = Start();
        var refused = (await store.CreateAsync(new ReplayMetadata(1, "Normal", "g1"))).Value!;
        await store.AppendAsync(refused, Batch(1, new StepCommand()));
        await store.AppendAsync(refused, Batch(2, new StepCommand()));
        await Until(() => File.Exists(RefusedFile));
        await store.AppendAsync(refused, Batch(3, new StepCommand()));
        await store.CompleteAsync(refused, Completion with { FinalSeq = 3 });

        var other = (await store.CreateAsync(new ReplayMetadata(2, "Normal", "g2"))).Value!;
        await store.AppendAsync(other, Batch(1, new StepCommand()));
        await Until(() => server.Received.Count(call => call == "Append 1") == 2);
        await Until(() => File.ReadAllLines(QueueFile).Length == 0);

        var lines = File.ReadAllLines(RefusedFile);
        Assert.Equal(3, lines.Length); // append 2, append 3, complete
        Assert.Contains("Mismatch", lines[0]);
        Assert.Equal(1, (await store.GetAsync(other)).Value!.LastSeq);
    }

    private sealed class NoLog : ILogTarget
    {
        public void WriteLine(string line) { }
    }

    /// <summary>The "server": answers through <paramref name="inner"/>, notes what reached it.</summary>
    private sealed class Server(IReplayStore inner) : IReplayStore
    {
        private readonly TaskCompletionSource released = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly List<string> received = [];

        public bool Down { get; set; }

        public bool Hang { get; set; }

        public int? RefuseFromSeq { get; set; }

        public IReadOnlyList<string> Received
        {
            get
            {
                lock (received)
                    return received.ToList();
            }
        }

        public void Release() => released.TrySetResult();

        public async Task<StoreResult<ReplayId>> CreateAsync(ReplayMetadata metadata) =>
            await Answer() is { } down ? new StoreResult<ReplayId>(false, null, down) : Note("Create", await inner.CreateAsync(metadata));

        public async Task<AppendResult> AppendAsync(ReplayId id, CommandBatch batch)
        {
            if (await Answer() is { } down)
                return new AppendResult(false, false, 0, down);
            if (batch.FromSeq == RefuseFromSeq)
                return new AppendResult(false, false, 1, new ReplayError(ReplayErrorCode.Conflict, "another command", ConflictSeq: 2, Conflict: ConflictType.Mismatch));
            return Note($"Append {batch.FromSeq}", await inner.AppendAsync(id, batch));
        }

        public async Task<CompleteResult> CompleteAsync(ReplayId id, ReplayCompletion completion) =>
            await Answer() is { } down ? new CompleteResult(false, 0, down) : Note("Complete", await inner.CompleteAsync(id, completion));

        public Task<StoreResult<ReplayDocument>> GetAsync(ReplayId id) => inner.GetAsync(id);

        private async Task<ReplayError?> Answer()
        {
            if (Hang)
                await released.Task;
            return Down ? new ReplayError(ReplayErrorCode.Unavailable, "down") : null;
        }

        private T Note<T>(string call, T result)
        {
            lock (received)
                received.Add(call);
            return result;
        }
    }
}
