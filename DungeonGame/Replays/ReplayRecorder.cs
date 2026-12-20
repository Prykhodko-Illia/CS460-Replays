using DungeonGame.Game;
using DungeonGame.Game.Events;
using DungeonGame.Game.Replays;
using DungeonGame.Game.Saves;
using DungeonGame.Logging;

namespace DungeonGame.Replays;

/// <summary>
/// Records every game through an <see cref="IReplayStore"/>. Like the log, it is a listener: it follows the game
/// being played (<see cref="GameCreated"/>, <see cref="GameRestored"/>) and, after every player action
/// (<see cref="ActionFinished"/>), appends the commands the store does not have yet as one batch, so a game is
/// recorded even if it never ends. Every N commands it takes a snapshot of the game (R6); once the game is over it
/// completes the replay with the final state and those snapshots. The Model
/// does not know it exists; it reads the game's <see cref="GameSession.Recording"/>. It is subscribed last, so the
/// final state already holds what other listeners did after the action (quest rewards).
/// A loaded save goes on in a new replay, from its first command. A replay taken over at step k
/// (<see cref="StartForkAsync"/>) goes on in a new replay too, with its parent and k, and a copy of the commands up
/// to k, so it plays without its parent. When the store asks for commands from an earlier number (a gap), they are
/// sent again; when the replay cannot be continued (another command under a stored number, completed, unknown), the
/// game is recorded in a new replay. Any other failure is a warning in the log, the commands stay unsent until the
/// next action, and the game goes on.
/// </summary>
/// <param name="snapshotInterval">Every how many commands a snapshot is taken (<c>--snapshot-interval</c>).</param>
public sealed class ReplayRecorder(IReplayStore store, Log log, int snapshotInterval = 10)
{
    /// <summary>How many times one action may send again after the store answered how to go on.</summary>
    private const int Attempts = 3;

    private GameSession? session;
    private ReplayId? replay;
    private int stored; // the number of the last command the store confirmed
    private bool completed;
    private (ReplayId Parent, int At)? fork;
    private readonly SortedDictionary<int, ReplaySnapshot> snapshots = new(); // the steps this game was played through

    private enum Outcome { Sent, Again, Later }

    /// <summary>Follows every game from now on. Called once (with <c>--replay</c>, only when the replay is taken over).</summary>
    public void Subscribe(GameEvents events)
    {
        events.Subscribe<GameCreated>(e => Follow(e.Session));
        events.Subscribe<GameRestored>(e => Follow(e.Session));
        // The game waits for the store's answer: the store reports every failure in it and never throws.
        events.Subscribe<ActionFinished>(_ =>
        {
            TakeSnapshot();
            RecordAsync().GetAwaiter().GetResult();
        });
    }

    /// <summary>
    /// <paramref name="game"/> was taken over at step <paramref name="forkAt"/> of replay <paramref name="parentId"/>:
    /// it is recorded from now on as a new replay, a fork, that starts with a copy of its commands. The parent replay
    /// does not change.
    /// </summary>
    public async Task StartForkAsync(GameSession game, ReplayId parentId, int forkAt)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(parentId);
        Follow(game);
        fork = (parentId, forkAt);
        log.Info($"replay: game {game.Id} goes on as a fork of replay {parentId} at step {forkAt}");
        await RecordAsync();
    }

    private void Follow(GameSession game)
    {
        session = game;
        replay = null;
        stored = 0;
        completed = false;
        fork = null;
        snapshots.Clear();
        if (!game.Recording.FromStart)
            log.Info($"replay: game {game.Id} is not recorded (its save is older than replays)");
    }

    /// <summary>
    /// After an action that brought the game to a step that is a multiple of N: the game's state at that step. Steps
    /// this game was not played through (before a load, or the copied commands of a fork) have none.
    /// </summary>
    private void TakeSnapshot()
    {
        if (session is not { Recording.FromStart: true } game || completed)
            return;
        var step = game.Recording.Commands.Count;
        if (step > 0 && step % snapshotInterval == 0 && !snapshots.ContainsKey(step))
            snapshots[step] = ReplayCommands.Snapshot(step, GameSerializer.Capture(game));
    }

    private async Task RecordAsync()
    {
        if (session is not { Recording.FromStart: true } game || completed)
            return;
        var outcome = Outcome.Again;
        for (var attempt = 0; attempt < Attempts && outcome == Outcome.Again; attempt++)
            outcome = replay is null && !await CreateAsync(game) ? Outcome.Later : await SendAsync(game);
        if (outcome == Outcome.Sent && game.State.IsOver)
            await CompleteAsync(game);
    }

    private async Task<bool> CreateAsync(GameSession game)
    {
        var metadata = new ReplayMetadata(game.Seed, game.Difficulty.Name, game.Id, fork?.Parent.Value, fork?.At);
        var created = await store.CreateAsync(metadata);
        if (created is not { Ok: true, Value: { } id })
        {
            log.Warning($"replay: game {game.Id} not recorded now: {created.Error?.Message}");
            return false;
        }
        replay = id;
        stored = 0;
        log.Info($"replay: game {game.Id} is recorded as replay {id}" + (fork is { } f ? $" (a fork of {f.Parent} at step {f.At})" : ""));
        return true;
    }

    private async Task<Outcome> SendAsync(GameSession game)
    {
        var commands = game.Recording.Commands;
        if (commands.Count <= stored)
            return Outcome.Sent;
        var batch = new CommandBatch(stored + 1, commands.Skip(stored).Select((command, i) => ReplayCommands.ToReplay(stored + 1 + i, command)).ToList());
        var result = await store.AppendAsync(replay!, batch);
        if (result.Ok)
        {
            stored = result.LastSeq;
            log.Debug($"replay: {replay} has {stored} commands{(result.IsDuplicate ? " (a repeat)" : "")}");
            return Outcome.Sent;
        }

        switch (result.Error)
        {
            case { Code: ReplayErrorCode.Conflict, Conflict: ConflictType.Gap, ExpectedFromSeq: { } expected }:
                log.Info($"replay: {replay} expects commands from {expected}; sent again");
                stored = expected - 1;
                return Outcome.Again;
            case { Code: ReplayErrorCode.Conflict or ReplayErrorCode.NotFound } error:
                log.Info($"replay: {replay} cannot be continued ({error.Message}); the game goes on in a new replay");
                replay = null;
                return Outcome.Again;
            default:
                log.Warning($"replay: {replay}: commands {batch.FromSeq}–{commands.Count} not sent now: {result.Error?.Message}");
                return Outcome.Later;
        }
    }

    private async Task CompleteAsync(GameSession game)
    {
        var completion = ReplayCommands.Completion(stored, GameSerializer.Capture(game), snapshots.Values.Where(snapshot => snapshot.Step <= stored).ToList());
        var result = await store.CompleteAsync(replay!, completion);
        if (result.Ok)
        {
            completed = true;
            log.Info($"replay: {replay} completed ({result.FinalSeq} commands, {completion.Snapshots!.Count} snapshots)");
        }
        else
            log.Warning($"replay: {replay} not completed: {result.Error?.Message}");
    }
}
