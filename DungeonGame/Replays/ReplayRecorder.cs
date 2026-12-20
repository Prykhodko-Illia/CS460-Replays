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
/// recorded even if it never ends. Once the game is over it completes the replay with the final state. The Model
/// does not know it exists; it reads the game's <see cref="GameSession.Recording"/>. It is subscribed last, so the
/// final state already holds what other listeners did after the action (quest rewards).
/// A loaded save goes on in a new replay, from its first command. When the store asks for commands from an
/// earlier number (a gap), they are sent again; when the replay cannot be continued (another command under a
/// stored number, completed, unknown), the game is recorded in a new replay. Any other failure is a warning in
/// the log, the commands stay unsent until the next action, and the game goes on.
/// </summary>
public sealed class ReplayRecorder(IReplayStore store, Log log)
{
    /// <summary>How many times one action may send again after the store answered how to go on.</summary>
    private const int Attempts = 3;

    private GameSession? session;
    private ReplayId? replay;
    private int stored; // the number of the last command the store confirmed
    private bool completed;

    private enum Outcome { Sent, Again, Later }

    public void Subscribe(GameEvents events)
    {
        events.Subscribe<GameCreated>(e => Follow(e.Session));
        events.Subscribe<GameRestored>(e => Follow(e.Session));
        events.Subscribe<ActionFinished>(_ => Record());
    }

    private void Follow(GameSession game)
    {
        session = game;
        replay = null;
        stored = 0;
        completed = false;
        if (!game.Recording.FromStart)
            log.Info($"replay: game {game.Id} is not recorded (its save is older than replays)");
    }

    private void Record()
    {
        if (session is not { Recording.FromStart: true } game || completed)
            return;
        var outcome = Outcome.Again;
        for (var attempt = 0; attempt < Attempts && outcome == Outcome.Again; attempt++)
            outcome = replay is null && !Create(game) ? Outcome.Later : Send(game);
        if (outcome == Outcome.Sent && game.State.IsOver)
            Complete(game);
    }

    private bool Create(GameSession game)
    {
        var created = Wait(store.CreateAsync(new ReplayMetadata(game.Seed, game.Difficulty.Name, game.Id)));
        if (created is not { Ok: true, Value: { } id })
        {
            log.Warning($"replay: game {game.Id} not recorded now: {created.Error?.Message}");
            return false;
        }
        replay = id;
        stored = 0;
        log.Info($"replay: game {game.Id} is recorded as replay {id}");
        return true;
    }

    private Outcome Send(GameSession game)
    {
        var commands = game.Recording.Commands;
        if (commands.Count <= stored)
            return Outcome.Sent;
        var batch = new CommandBatch(stored + 1, commands.Skip(stored).Select((command, i) => ReplayCommands.ToReplay(stored + 1 + i, command)).ToList());
        var result = Wait(store.AppendAsync(replay!, batch));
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

    private void Complete(GameSession game)
    {
        var completion = ReplayCommands.Completion(stored, GameSerializer.Capture(game));
        var result = Wait(store.CompleteAsync(replay!, completion));
        if (result.Ok)
        {
            completed = true;
            log.Info($"replay: {replay} completed ({result.FinalSeq} commands)");
        }
        else
            log.Warning($"replay: {replay} not completed: {result.Error?.Message}");
    }

    /// <summary>The game waits for the store's answer: the store reports every failure in it and never throws.</summary>
    private static T Wait<T>(Task<T> answer) => answer.GetAwaiter().GetResult();
}
