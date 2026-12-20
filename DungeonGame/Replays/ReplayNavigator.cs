using System.Text.Json;
using DungeonGame.Game;
using DungeonGame.Game.Commands;
using DungeonGame.Game.Events;
using DungeonGame.Game.Replays;
using DungeonGame.Game.Saves;
using DungeonGame.Logging;
using DungeonGame.Messages;

namespace DungeonGame.Replays;

/// <summary>
/// Moves through a watched replay: one step back or forward, to any step <c>k</c>, or hands the game at the current
/// step to the player (<see cref="TakeOver"/>). Step <c>k</c> is the state after the first <c>k</c> commands.
/// Snapshots are kept in the <see cref="SnapshotCache"/> while the replay is played through: step 0 and every
/// N-th step. Forward, when no kept snapshot lies between the current step and <c>k</c>, the commands are played on
/// from the current state; otherwise the nearest kept snapshot at or before <c>k</c> is restored and the commands
/// after it are played. After a restore the navigator brings the game up to date: its recording holds the commands
/// up to that step, and <see cref="GameRestored"/> tells everyone who follows the game (quests, achievements,
/// statistics) that this is the game now. A command that cannot be played marks the replay as broken there: the
/// steps after it cannot be reached. The snapshots a replay file brings (R6) are ready restore points from the start;
/// the missing ones are kept on the way, at the navigator's own interval.
/// </summary>
public sealed class ReplayNavigator
{
    private readonly Generator generator;
    private readonly GameSerializer serializer;
    private readonly GameEvents events;
    private readonly SnapshotCache snapshots;
    private readonly Log log;
    private readonly List<GameCommand> commands = new();
    private bool takenOver;

    public ReplayNavigator(ReplayDocument replay, Generator generator, GameSerializer serializer, GameEvents events, SnapshotCache snapshots, Log log)
    {
        Replay = replay;
        this.generator = generator;
        this.serializer = serializer;
        this.events = events;
        this.snapshots = snapshots;
        this.log = log;

        foreach (var command in replay.Commands)
        {
            try
            {
                commands.Add(ReplayCommands.ToGame(command));
            }
            catch (InvalidDataException e)
            {
                Break(commands.Count + 1, e.Message);
                break;
            }
        }
        LastStep = commands.Count;
        Session = generator.CreateSession(replay.Metadata.Seed, Difficulty.FromName(replay.Metadata.Difficulty));
        snapshots.Add(0, GameSerializer.Capture(Session));
        foreach (var ready in replay.Snapshots ?? [])
            Preload(ready);
        log.Info($"replay {replay.Id} of game {replay.Metadata.GameId}: seed {replay.Metadata.Seed}, {Session.Difficulty.Name}, " +
                 $"{replay.Commands.Count} commands{(replay.Completion is null ? ", not finished" : "")}, a snapshot every {snapshots.Interval}");
    }

    public ReplayDocument Replay { get; }

    /// <summary>The game at <see cref="Step"/>; another object after a restore.</summary>
    public GameSession Session { get; private set; }

    public int Step { get; private set; }

    /// <summary>The last step that can be reached: the number of commands, or fewer when one is broken.</summary>
    public int LastStep { get; private set; }

    /// <summary>How the replay ended, once it was played to <see cref="LastStep"/>; <c>null</c> before.</summary>
    public Message? Verdict { get; private set; }

    public ReplayPosition Position => new(Replay.Id, Step, Replay.Commands.Count, LastStep, Verdict);

    /// <summary>How many snapshots are kept now: step 0 and every N-th step reached so far, never every step.</summary>
    public int Snapshots => snapshots.Count;

    /// <summary>One step back; at step 0 nothing happens.</summary>
    public NavigatorResult StepBackward() => Step == 0 ? Stay() : Seek(Step - 1);

    /// <summary>One step forward; at the last step nothing happens.</summary>
    public NavigatorResult StepForward() => Step == LastStep ? Stay() : Seek(Step + 1);

    /// <summary>To step <paramref name="k"/>: <see cref="NavigatorStatus.OutOfRange"/> unless 0 ≤ k ≤ <see cref="LastStep"/>.</summary>
    public NavigatorResult Seek(int k)
    {
        if (takenOver)
            return new NavigatorResult(false, NavigatorStatus.TakenOver, Step, LastStep);
        if (k < 0 || k > LastStep)
            return new NavigatorResult(false, NavigatorStatus.OutOfRange, Step, LastStep);

        var (kept, snapshot) = snapshots.Nearest(k);
        if (k < Step || kept > Step)
            Restore(kept, snapshot);
        PlayTo(k);
        return Step == k
            ? new NavigatorResult(true, NavigatorStatus.Ok, Step, LastStep)
            : new NavigatorResult(false, NavigatorStatus.OutOfRange, Step, LastStep); // a command on the way was broken
    }

    /// <summary>
    /// Hands the game at the current step to the player; the navigator does not move after that. A game that is over
    /// cannot be taken over.
    /// </summary>
    public TakeOverResult TakeOver()
    {
        if (takenOver)
            return new TakeOverResult(false, NavigatorStatus.TakenOver, null, Replay.Id, Step);
        if (Session.State.IsOver)
            return new TakeOverResult(false, NavigatorStatus.GameOver, null, Replay.Id, Step);
        takenOver = true;
        log.Info($"replay {Replay.Id} taken over at step {Step}");
        return new TakeOverResult(true, NavigatorStatus.Ok, Session, Replay.Id, Step);
    }

    /// <summary>A snapshot from the replay file, if it is one of this replay's steps and can be restored.</summary>
    private void Preload(ReplaySnapshot ready)
    {
        if (ready.Step <= 0 || ready.Step > LastStep)
            return; // step 0 is the navigator's own; a step after a broken command cannot be reached
        try
        {
            var state = JsonSerializer.Deserialize<GameSnapshot>(ready.StateJson, GameSerializer.JsonOptions)
                        ?? throw new InvalidDataException("empty");
            _ = serializer.Restore(state); // a snapshot that cannot be restored is not kept
            snapshots.Preload(ready.Step, state);
        }
        catch (Exception e) when (e is JsonException or InvalidDataException)
        {
            log.Warning($"replay {Replay.Id}: the snapshot at step {ready.Step} cannot be used ({e.Message}); skipped");
        }
    }

    private NavigatorResult Stay() =>
        new(!takenOver, takenOver ? NavigatorStatus.TakenOver : NavigatorStatus.Ok, Step, LastStep);

    private void Restore(int step, GameSnapshot snapshot)
    {
        Session = serializer.Restore(snapshot);
        Session.Recording.Restore(commands.Take(step));
        Step = step;
        events.Publish(new GameRestored(Session));
    }

    /// <summary>Plays the commands from <see cref="Step"/> to <paramref name="k"/>, keeping snapshots on the way.</summary>
    private void PlayTo(int k)
    {
        while (Step < k)
        {
            try
            {
                Session.Execute(commands[Step]);
            }
            catch (Exception e) when (e is ArgumentException or InvalidOperationException)
            {
                // The game may be half changed by the command: go back to the last good step.
                var good = Step;
                Break(good + 1, e.Message);
                LastStep = good;
                var (kept, snapshot) = snapshots.Nearest(good);
                Restore(kept, snapshot);
                PlayTo(good);
                return;
            }
            Step++;
            if (snapshots.Keeps(Step) && !snapshots.Has(Step))
                snapshots.Add(Step, GameSerializer.Capture(Session));
        }
        if (Step == LastStep && Verdict is null)
            Judge();
    }

    private void Break(int command, string reason)
    {
        log.Error($"replay stopped at command {command}: {reason}");
        Verdict = new ReplayBroken(command, reason);
    }

    /// <summary>At the last step: compares the state with the recorded final state, if the replay was finished.</summary>
    private void Judge()
    {
        if (Replay.Completion is not { } completion)
        {
            log.Info($"replay: not finished, so there is no final state to compare ({LastStep} commands)");
            Verdict = new ReplayUnfinished(LastStep);
            return;
        }
        try
        {
            var differences = ReplayCommands.Differences(ReplayCommands.FinalState(completion), GameSerializer.Capture(Session));
            if (differences.Count == 0)
            {
                log.Info($"replay: the same state as recorded ({LastStep} commands)");
                Verdict = new ReplayMatched(LastStep);
            }
            else
            {
                log.Warning($"replay: differs from the recording in {string.Join(", ", differences)}");
                Verdict = new ReplayDiffered(LastStep, differences);
            }
        }
        catch (InvalidDataException e)
        {
            Break(LastStep, e.Message);
        }
    }
}
