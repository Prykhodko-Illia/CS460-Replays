using DungeonGame.Game;
using DungeonGame.Game.Saves;
using DungeonGame.Logging;
using DungeonGame.Messages;
using DungeonGame.Replays;

namespace DungeonGame.Controller;

/// <summary>
/// <c>--replay &lt;file&gt;</c>: starts a new game with the recorded seed, plays every recorded command on it at
/// once, the same way the keys do (<see cref="Game.GameSession.Execute"/>), and then compares the state reached
/// with the recorded one. The result goes to the log and to the game's messages; the player then sees the
/// final screen (the map, or the result if the game ended) and may go on playing.
/// </summary>
public sealed class ReplayPlayer(NavigationHandler navigation, Log log)
{
    public void Play(ReplayFile replay)
    {
        ArgumentNullException.ThrowIfNull(replay);
        navigation.NewGame(replay.Seed, Difficulty.FromName(replay.Difficulty));
        var session = navigation.Session ?? throw new InvalidOperationException("The replay's game was not started.");
        log.Info($"replay of game {replay.GameId}: seed {replay.Seed}, {session.Difficulty.Name}, {replay.Commands.Count} commands");

        for (var i = 0; i < replay.Commands.Count; i++)
        {
            try
            {
                session.Execute(replay.Commands[i]);
            }
            catch (Exception e) when (e is ArgumentException or InvalidOperationException)
            {
                log.Error($"replay stopped at command {i + 1} ({replay.Commands[i]}): {e.Message}");
                session.Messages.Add(new ReplayBroken(i + 1, e.Message));
                return;
            }
        }

        var differences = replay.Differences(GameSerializer.Capture(session));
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
