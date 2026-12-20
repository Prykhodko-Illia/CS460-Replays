using DungeonGame.Analytics;
using DungeonGame.Controller;
using DungeonGame.Core;
using DungeonGame.Game.Replays;
using DungeonGame.Game.Saves;
using DungeonGame.Logging;
using DungeonGame.Messages;
using DungeonGame.Replays;
using DungeonGame.Views;

namespace Replays.Tests;

/// <summary>
/// R4 and R5 on the real game, with the replays of Assignment 2. The game runs in a folder of its own (its
/// profile and saves are relative to the working folder), so these tests run one after another.
/// </summary>
[Collection(GameFolder.Name)]
public sealed class ReplaySeekTests
{
    private static readonly IReplayStore Submitted = new FileReplayStore(Path.Combine(Repository.Root, "replays"));

    private static async Task<ReplayDocument> Read(string name) => (await Submitted.GetAsync(new ReplayId(name))).Value!;

    private static GameApplication Game(IReplayStore store, int snapshotInterval, bool replaying = true)
    {
        var window = new Window(TextReader.Null, TextWriter.Null);
        return new GameApplication(window, new ConsoleScreens(window), 1, new Log(new NoLog(), LogLevel.Error),
            new GameAnalytics(null, "", "console"), store, replaying: replaying, snapshotInterval: snapshotInterval);
    }

    private static ReplayNavigator Watch(ReplayDocument replay, int snapshotInterval, IReplayStore? store = null)
    {
        var game = Game(store ?? Submitted, snapshotInterval);
        game.Play(replay);
        return game.Replay!;
    }

    /// <summary>The state after playing the first <paramref name="k"/> commands from the start: no snapshot but step 0.</summary>
    private static GameSnapshot PlayedFromStart(ReplayDocument replay, int k)
    {
        var start = replay with { Commands = replay.Commands.Take(k).ToList(), LastSeq = k, Completion = null };
        var navigator = Watch(start, int.MaxValue);
        Assert.Equal(k, navigator.Step);
        return GameSerializer.Capture(navigator.Session);
    }

    /// <summary>Every step three times: from the last down to 0, up again, and in a shuffled order.</summary>
    private static IEnumerable<int> EveryStepInThreeOrders(int last)
    {
        var steps = Enumerable.Range(0, last + 1).ToList();
        return Enumerable.Reverse(steps).Concat(steps).Concat(steps.OrderBy(_ => Random.Shared.Next()));
    }

    [Theory]
    [InlineData("defeat")]
    [InlineData("quest")]
    [InlineData("victory")]
    public async Task Jumping_to_every_step_gives_the_state_of_playing_from_the_start_to_it(string name)
    {
        var replay = await Read(name);
        var expected = Enumerable.Range(0, replay.Commands.Count + 1).Select(k => PlayedFromStart(replay, k)).ToList();
        var navigator = Watch(replay, snapshotInterval: 7);

        foreach (var k in EveryStepInThreeOrders(replay.Commands.Count))
        {
            Assert.True(navigator.Seek(k).Ok, $"step {k}");
            var differences = ReplayCommands.Differences(expected[k], GameSerializer.Capture(navigator.Session));
            Assert.True(differences.Count == 0, $"step {k} differs in {string.Join(", ", differences)}");
        }
        Assert.Equal(replay.Commands.Count / 7 + 1, navigator.Snapshots); // step 0 and every 7th, not every step
    }

    [Fact]
    public async Task Steps_at_the_ends_do_nothing_and_a_step_outside_is_out_of_range()
    {
        var replay = await Read("defeat");
        var navigator = Watch(replay, 10);
        Assert.Equal((true, 36), (navigator.StepForward() is var forward ? (forward.Ok, forward.Step) : default));
        navigator.Seek(0);
        Assert.Equal((true, 0), (navigator.StepBackward() is var back ? (back.Ok, back.Step) : default));
        Assert.Equal(NavigatorStatus.OutOfRange, navigator.Seek(-1).Status);
        Assert.Equal(NavigatorStatus.OutOfRange, navigator.Seek(37).Status);
        Assert.Equal(0, navigator.Step);
        Assert.Equal((true, 1), (navigator.StepForward() is var one ? (one.Ok, one.Step) : default));
    }

    [Fact]
    public async Task A_broken_command_limits_the_steps_to_the_ones_before_it()
    {
        var replay = await Read("defeat");
        const string notACommand = "{\"kind\":\"NoSuchCommand\"}";
        var commands = replay.Commands.ToList();
        commands[4] = commands[4] with { JsonPayload = notACommand, Hash = ReplayCommands.Sha256(notACommand) };
        var navigator = Watch(replay with { Commands = commands }, 10);

        Assert.Equal((4, 4), (navigator.LastStep, navigator.Step));
        Assert.IsType<ReplayBroken>(navigator.Verdict);
        Assert.Equal(NavigatorStatus.OutOfRange, navigator.Seek(5).Status);
        Assert.True(navigator.Seek(2).Ok);
    }

    [Fact]
    public async Task Taking_over_records_a_fork_with_a_copy_of_the_commands_and_leaves_the_parent()
    {
        var replay = await Read("defeat");
        var forks = Path.Combine(Path.GetTempPath(), "forks-" + Guid.NewGuid().ToString("N"));
        var store = new FileReplayStore(forks);
        var game = Game(store, 10);
        game.Play(replay);
        game.Replay!.Seek(10);

        game.RaiseEvent(new KeyEvent(Key.R, 'r')); // take over
        Assert.Null(game.Replay);
        game.RaiseEvent(new KeyEvent(Key.W, 'w')); // a step of the player's own, on the map

        var draft = Assert.Single(Directory.GetFiles(forks, "*.draft.json"));
        var fork = (await store.GetAsync(new ReplayId(draft))).Value!;
        Assert.Equal(("defeat", 10), (fork.Metadata.ParentId, fork.Metadata.ForkAt!.Value));
        Assert.Equal(11, fork.LastSeq);
        Assert.Equal(replay.Commands.Take(10).Select(command => command.Hash), fork.Commands.Take(10).Select(command => command.Hash));
        Assert.Equal(36, (await Read("defeat")).LastSeq); // the parent did not change
        Directory.Delete(forks, recursive: true);
    }

    [Fact]
    public async Task H_opens_the_help_of_the_replay_screen_and_Esc_comes_back()
    {
        var game = Game(Submitted, 10);
        game.Play(await Read("defeat"));
        var replayScreen = game.GetLayer();

        game.RaiseEvent(new KeyEvent(Key.H, 'h'));
        Assert.NotSame(replayScreen, game.GetLayer());
        game.RaiseEvent(new KeyEvent(Key.Escape, (char)27));
        Assert.Same(replayScreen, game.GetLayer());

        game.RaiseEvent(new KeyEvent(Key.ArrowLeft, '\0')); // the arrows work as keys too
        Assert.Equal(35, game.Replay!.Step);
        game.RaiseEvent(new KeyEvent(Key.ArrowRight, '\0'));
        Assert.Equal(36, game.Replay!.Step);
    }

    [Fact]
    public async Task A_finished_game_cannot_be_taken_over()
    {
        var navigator = Watch(await Read("defeat"), 10);
        Assert.Equal(NavigatorStatus.GameOver, navigator.TakeOver().Status);
        Assert.True(navigator.Seek(35).Ok); // before the defeat it can
        Assert.Equal(NavigatorStatus.Ok, navigator.TakeOver().Status);
        Assert.Equal(NavigatorStatus.TakenOver, navigator.Seek(10).Status);
    }

    [Theory]
    [InlineData("defeat")]
    [InlineData("quest")]
    [InlineData("victory")]
    public void A_version_1_file_is_read_as_version_2_without_snapshots_and_is_not_rewritten(string name)
    {
        var path = Path.Combine(Repository.Root, "replays", name + ".json");
        var before = File.ReadAllText(path);
        var file = ReplayFile.Read(path);
        Assert.Equal((2, 0), (file.Version, file.Snapshots!.Count));
        Assert.NotEmpty(file.Commands);
        Assert.Equal(before, File.ReadAllText(path));
        Assert.Contains("\"version\": 1", before);
    }

    [Fact]
    public async Task A_version_1_file_without_a_difficulty_is_Normal_and_an_unknown_version_is_a_clear_error()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        var json = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(Repository.Root, "replays", "defeat.json")))!.AsObject();
        json.Remove("difficulty");
        File.WriteAllText(Path.Combine(folder, "old.json"), json.ToJsonString());
        Assert.Equal("Normal", ReplayFile.Read(Path.Combine(folder, "old.json")).Difficulty);

        json["version"] = 3;
        File.WriteAllText(Path.Combine(folder, "future.json"), json.ToJsonString());
        var error = Assert.Throws<InvalidDataException>(() => ReplayFile.Read(Path.Combine(folder, "future.json")));
        Assert.Contains("version 3", error.Message);
        var read = await new FileReplayStore(folder).GetAsync(new ReplayId("future"));
        Assert.False(read.Ok);
        Assert.Contains("version 3", read.Error!.Message);
        Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public async Task A_version_2_file_keeps_its_parent_and_snapshots_and_every_step_has_the_same_state()
    {
        var replay = await Read("defeat");
        var recorded = ReplayFile.Read(Path.Combine(Repository.Root, "replays", "defeat.json"));
        var expected = Enumerable.Range(0, replay.Commands.Count + 1).Select(k => PlayedFromStart(replay, k)).ToList();
        var everySix = Enumerable.Range(1, replay.Commands.Count / 6).Select(i => new ReplayFileSnapshot(i * 6, expected[i * 6] with { Commands = null })).ToList();

        var folder = Directory.CreateTempSubdirectory().FullName;
        (recorded with { ParentId = "defeat", ForkAt = 0, Snapshots = everySix }).Write(Path.Combine(folder, "fork.json"));
        var written = File.ReadAllText(Path.Combine(folder, "fork.json"));
        Assert.Contains("\"version\": 2", written);
        Assert.Contains("\"snapshots\"", written);

        var document = (await new FileReplayStore(folder).GetAsync(new ReplayId("fork"))).Value!;
        Assert.Equal(("defeat", 0, 6), (document.Metadata.ParentId, document.Metadata.ForkAt!.Value, document.Snapshots!.Count));

        // Written every 6 steps, watched every 7: the file's snapshots are ready at once (the last one takes it to
        // step 36 without playing), the navigator's own are added on the way.
        var navigator = Watch(document, snapshotInterval: 7);
        Assert.Equal(1 + 6, navigator.Snapshots);
        foreach (var k in EveryStepInThreeOrders(replay.Commands.Count))
        {
            Assert.True(navigator.Seek(k).Ok, $"step {k}");
            var differences = ReplayCommands.Differences(expected[k], GameSerializer.Capture(navigator.Session));
            Assert.True(differences.Count == 0, $"step {k} differs in {string.Join(", ", differences)}");
        }
        Assert.Equal(1 + 6 + 5, navigator.Snapshots); // and 7, 14, 21, 28, 35 of its own
        Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public async Task A_game_played_to_its_end_is_written_as_version_2_with_the_recorders_snapshots()
    {
        var replay = await Read("defeat");
        var folder = Directory.CreateTempSubdirectory().FullName;
        var store = new FileReplayStore(folder);

        // Played as a player would: a new game, the recorder listening, a snapshot every 10 commands.
        var game = Game(store, 10, replaying: false);
        game.Navigation.NewGame(replay.Metadata.Seed, DungeonGame.Game.Difficulty.FromName(replay.Metadata.Difficulty));
        foreach (var command in replay.Commands)
            game.Navigation.Session!.Execute(ReplayCommands.ToGame(command));
        Assert.True(game.Navigation.Session!.State.IsOver);

        var path = Assert.Single(Directory.GetFiles(folder, "*.json"));
        Assert.DoesNotContain(".draft", path);
        var file = ReplayFile.Read(path);
        Assert.Equal((2, null), (file.Version, file.ParentId));
        Assert.Contains("\"version\": 2", File.ReadAllText(path));
        Assert.Equal([10, 20, 30], file.Snapshots!.Select(snapshot => snapshot.Step));

        var document = (await store.GetAsync(new ReplayId(path))).Value!;
        var navigator = Watch(document, snapshotInterval: 7);
        // Step 0, the file's three, and the navigator's own at 35: opening it went from the file's 30 to 36.
        Assert.Equal(1 + 3 + 1, navigator.Snapshots);
        foreach (var k in EveryStepInThreeOrders(replay.Commands.Count))
        {
            Assert.True(navigator.Seek(k).Ok, $"step {k}");
            var differences = ReplayCommands.Differences(PlayedFromStart(replay, k), GameSerializer.Capture(navigator.Session));
            Assert.True(differences.Count == 0, $"step {k} differs in {string.Join(", ", differences)}");
        }
        Directory.Delete(folder, recursive: true);
    }

    private sealed class NoLog : ILogTarget
    {
        public void WriteLine(string line) { }
    }
}

/// <summary>Tests that start the game share one working folder of their own and run one after another.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class GameFolder : ICollectionFixture<GameFolder.Folder>
{
    public const string Name = "the game's working folder";

    public sealed class Folder
    {
        public Folder()
        {
            var path = Path.Combine(Path.GetTempPath(), "dungeon-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            Directory.SetCurrentDirectory(path);
        }
    }
}
