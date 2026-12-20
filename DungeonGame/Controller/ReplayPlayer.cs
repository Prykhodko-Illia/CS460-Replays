using DungeonGame.Game;
using DungeonGame.Game.Replays;
using DungeonGame.Game.Saves;
using DungeonGame.Logging;
using DungeonGame.Messages;
using DungeonGame.Replays;

namespace DungeonGame.Controller;

/// <summary>
/// <c>--replay</c>: starts a new game with the recorded seed, plays every recorded command on it at
/// once, the same way the keys do (<see cref="Game.GameSession.Execute"/>), and then compares the state reached
/// with the recorded one; a replay that was not finished has none, so it is only played. The result goes to the
/// log and to the game's messages; the player then sees the final screen (the map, or the result if the game
/// ended) and may go on playing.
/// </summary>
public sealed class ReplayPlayer(NavigationHandler navigation, Log log)
{
    public void Play(ReplayDocument replay)
    {
        ArgumentNullException.ThrowIfNull(replay);
        navigation.NewGame(replay.Metadata.Seed, Difficulty.FromName(replay.Metadata.Difficulty));
        var session = navigation.Session ?? throw new InvalidOperationException("The replay's game was not started.");
        log.Info($"replay {replay.Id} of game {replay.Metadata.GameId}: seed {replay.Metadata.Seed}, {session.Difficulty.Name}, " +
                 $"{replay.Commands.Count} commands{(replay.Completion is null ? ", not finished" : "")}");

        for (var i = 0; i < replay.Commands.Count; i++)
        {
            try
            {
                session.Execute(ReplayCommands.ToGame(replay.Commands[i]));
            }
            catch (Exception e) when (e is ArgumentException or InvalidOperationException or InvalidDataException)
            {
                log.Error($"replay stopped at command {i + 1} ({replay.Commands[i].Type}): {e.Message}");
                session.Messages.Add(new ReplayBroken(i + 1, e.Message));
                return;
            }
        }

        if (replay.Completion is not { } completion)
        {
            log.Info($"replay: not finished, so there is no final state to compare ({replay.Commands.Count} commands)");
            session.Messages.Add(new ReplayUnfinished(replay.Commands.Count));
            return;
        }

        GameSnapshot expected;
        try
        {
            expected = ReplayCommands.FinalState(completion);
        }
        catch (InvalidDataException e)
        {
            log.Error($"replay: {e.Message}");
            session.Messages.Add(new ReplayBroken(replay.Commands.Count, e.Message));
            return;
        }
        var differences = ReplayCommands.Differences(expected, GameSerializer.Capture(session));
        if (differences.Count == 0)
        {
            log.Info($"replay: the same state as recorded ({replay.Commands.Count} commands)");
            session.Messages.Add(new ReplayMatched(replay.Commands.Count));
        }
        else
        {
            log.Warning($"replay: differs from the recording in {string.Join(", ", differences)}");
            session.Messages.Add(new ReplayDiffered(replay.Commands.Count, differences));
        }
    }
}
