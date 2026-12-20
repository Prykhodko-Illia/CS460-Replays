using DungeonGame.Game;
using DungeonGame.Game.Commands;
using DungeonGame.Game.Events;
using DungeonGame.Game.Replays;
using DungeonGame.Game.Saves;
using DungeonGame.Logging;
using DungeonGame.Replays;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Replays.Tests;

/// <summary>
/// Both implementations of <see cref="IReplayStore"/> answer the same way: the file store, and the HTTP store
/// talking to the replay server started in memory. Each test runs on both.
/// </summary>
public abstract class StoreTests : IDisposable
{
    protected abstract IReplayStore Store { get; }

    /// <summary>Whether the store keeps the recorder's snapshots (the file does; HTTP does not send them).</summary>
    protected abstract bool KeepsSnapshots { get; }

    public abstract void Dispose();

    private static ReplayMetadata Metadata => new(42, "Normal", "g1");

    private static CommandBatch Batch(int fromSeq, params GameCommand[] commands) =>
        new(fromSeq, commands.Select((command, i) => ReplayCommands.ToReplay(fromSeq + i, command)).ToList());

    private async Task<ReplayId> Create() => (await Store.CreateAsync(Metadata)).Value!;

    [Fact]
    public async Task The_numbering_rules_are_the_same()
    {
        var id = await Create();
        Assert.True((await Store.AppendAsync(id, Batch(1, new StepCommand(), new WaitCommand()))).Ok);
        Assert.True((await Store.AppendAsync(id, Batch(1, new StepCommand(), new WaitCommand()))).IsDuplicate);

        var gap = (await Store.AppendAsync(id, Batch(4, new StepCommand()))).Error!;
        Assert.Equal((ReplayErrorCode.Conflict, ConflictType.Gap, 3), (gap.Code, gap.Conflict!.Value, gap.ExpectedFromSeq!.Value));

        var overlap = await Store.AppendAsync(id, Batch(2, new WaitCommand(), new AttackCommand()));
        Assert.Equal((true, 3), (overlap.Ok, overlap.LastSeq));

        var mismatch = (await Store.AppendAsync(id, Batch(3, new StepCommand()))).Error!;
        Assert.Equal((ReplayErrorCode.Conflict, ConflictType.Mismatch), (mismatch.Code, mismatch.Conflict!.Value));

        var wrongHash = new CommandBatch(4, [ReplayCommands.ToReplay(4, new StepCommand()) with { Hash = "abc" }]);
        Assert.Equal(ReplayErrorCode.InvalidBatch, (await Store.AppendAsync(id, wrongHash)).Error!.Code);
    }

    [Fact]
    public async Task A_completed_replay_reads_back_and_takes_no_more_commands()
    {
        var id = await Create();
        await Store.AppendAsync(id, Batch(1, new StepCommand(), new WaitCommand()));
        var completion = ReplayCommands.Completion(2, GameSerializer.Capture(new Generator(new GameEvents()).CreateSession(42, Difficulty.FromName("Normal"))));

        Assert.True((await Store.CompleteAsync(id, completion)).Ok);
        Assert.True((await Store.CompleteAsync(id, completion)).Ok); // the same again
        Assert.Equal(ReplayErrorCode.Conflict, (await Store.AppendAsync(id, Batch(3, new StepCommand()))).Error!.Code);

        var document = (await Store.GetAsync(id)).Value!;
        Assert.Equal(2, document.LastSeq);
        Assert.Equal(["StepCommand", "WaitCommand"], document.Commands.Select(command => ReplayCommands.ToGame(command).GetType().Name));
        Assert.Equal(completion.FinalStateHash, document.Completion!.FinalStateHash);
        Assert.Equal((42, "g1"), (document.Metadata.Seed, document.Metadata.GameId));
    }

    [Fact]
    public async Task An_unfinished_replay_reads_back_without_completion()
    {
        var id = await Create();
        await Store.AppendAsync(id, Batch(1, new StepCommand()));
        var document = (await Store.GetAsync(id)).Value!;
        Assert.Null(document.Completion);
        Assert.Single(document.Commands);
    }

    [Fact]
    public async Task An_unknown_replay_is_not_found()
    {
        var unknown = new ReplayId("nosuchreplay");
        Assert.Equal(ReplayErrorCode.NotFound, (await Store.GetAsync(unknown)).Error!.Code);
        Assert.Equal(ReplayErrorCode.NotFound, (await Store.AppendAsync(unknown, Batch(1, new StepCommand()))).Error!.Code);
    }

    /// <summary>
    /// <see cref="ReplayRecorder"/> records a whole game (replays/defeat.json, which ends in a defeat): the store
    /// gets every command and the final state, and the state matches the game's.
    /// </summary>
    [Fact]
    public async Task The_recorder_records_a_whole_game()
    {
        var recorded = ReplayFile.Read(Path.Combine(Repository.Root, "replays", "defeat.json"));
        var store = new CreatedIds(Store);
        var events = new GameEvents();
        new ReplayRecorder(store, new Log(new NoLog(), LogLevel.Error)).Subscribe(events);

        var session = new Generator(events).CreateSession(recorded.Seed, Difficulty.FromName(recorded.Difficulty));
        foreach (var command in recorded.Commands)
            session.Execute(command);

        Assert.True(session.State.IsOver);
        var document = (await Store.GetAsync(store.Ids.Single())).Value!;
        Assert.Equal(recorded.Commands.Count, document.LastSeq);
        Assert.Equal(recorded.Commands.Count, document.Completion!.FinalSeq);
        Assert.Equal(recorded.Commands, document.Commands.Select(ReplayCommands.ToGame));
        Assert.Empty(ReplayCommands.Differences(ReplayCommands.FinalState(document.Completion), GameSerializer.Capture(session)));
        Assert.Equal(KeepsSnapshots ? [10, 20, 30] : [], (document.Snapshots ?? []).Select(snapshot => snapshot.Step));
    }

    private sealed class NoLog : ILogTarget
    {
        public void WriteLine(string line) { }
    }

    /// <summary>The store, noting the id of every replay created through it.</summary>
    private sealed class CreatedIds(IReplayStore inner) : IReplayStore
    {
        public List<ReplayId> Ids { get; } = [];

        public async Task<StoreResult<ReplayId>> CreateAsync(ReplayMetadata metadata)
        {
            var result = await inner.CreateAsync(metadata);
            if (result.Value is { } id)
                Ids.Add(id);
            return result;
        }

        public Task<AppendResult> AppendAsync(ReplayId id, CommandBatch batch) => inner.AppendAsync(id, batch);

        public Task<CompleteResult> CompleteAsync(ReplayId id, ReplayCompletion completion) => inner.CompleteAsync(id, completion);

        public Task<StoreResult<ReplayDocument>> GetAsync(ReplayId id) => inner.GetAsync(id);
    }
}

public sealed class FileStoreTests : StoreTests
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "replays-" + Guid.NewGuid().ToString("N"));

    public FileStoreTests() => Store = new FileReplayStore(directory);

    protected override IReplayStore Store { get; }

    protected override bool KeepsSnapshots => true;

    public override void Dispose()
    {
        if (Directory.Exists(directory))
            Directory.Delete(directory, recursive: true);
    }
}

public sealed class HttpStoreTests : StoreTests
{
    private readonly WebApplicationFactory<Program> server = new();
    private readonly HttpClient client;

    public HttpStoreTests()
    {
        client = server.CreateClient();
        Store = new HttpReplayStore(client);
    }

    protected override IReplayStore Store { get; }

    protected override bool KeepsSnapshots => false;

    public override void Dispose()
    {
        client.Dispose();
        server.Dispose();
    }
}

internal static class Repository
{
    /// <summary>The folder with <c>Assignment1.slnx</c>, found upwards from the test binaries.</summary>
    public static string Root { get; } = Find(AppContext.BaseDirectory);

    private static string Find(string from)
    {
        for (var directory = new DirectoryInfo(from); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "Assignment1.slnx")))
                return directory.FullName;
        throw new DirectoryNotFoundException("Assignment1.slnx not found above " + from);
    }
}
