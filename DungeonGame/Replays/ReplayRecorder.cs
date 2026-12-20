using DungeonGame.Game;
using DungeonGame.Game.Events;
using DungeonGame.Game.Saves;
using DungeonGame.Logging;

namespace DungeonGame.Replays;

/// <summary>
/// Writes every game to <c>&lt;directory&gt;/&lt;game id&gt;.json</c> as a <see cref="ReplayFile"/>. Like the log,
/// it is a listener: it follows the game being played (<see cref="GameCreated"/>, <see cref="GameRestored"/>)
/// and rewrites the game's file after every player action (<see cref="ActionFinished"/>), so a game is
/// recorded even if it never ends (quit, new game, closed window). It reads the game's
/// <see cref="GameSession.Recording"/>; the Model does not know it exists. It is subscribed last, so the
/// final state already holds what other listeners did after the action (quest rewards). A failure to write is
/// a warning in the log and never stops the game.
/// </summary>
public sealed class ReplayRecorder(string directory, Log log)
{
    private GameSession? session;

    public void Subscribe(GameEvents events)
    {
        events.Subscribe<GameCreated>(e => session = e.Session);
        events.Subscribe<GameRestored>(e => Follow(e.Session));
        events.Subscribe<ActionFinished>(_ => Write());
    }

    private void Follow(GameSession loaded)
    {
        session = loaded;
        if (!loaded.Recording.FromStart)
            log.Info($"replay: game {loaded.Id} is not recorded (its save is older than replays)");
    }

    private void Write()
    {
        if (session is not { Recording.FromStart: true } game)
            return;
        var path = Path.Combine(directory, game.Id + ".json");
        var final = GameSerializer.Capture(game) with { Commands = null }; // the commands are written once, next to it
        try
        {
            new ReplayFile(ReplayFile.CurrentVersion, game.Id, game.Seed, game.Recording.Commands.ToList(), final, game.Difficulty.Name).Write(path);
            log.Debug($"replay: {path} ({game.Recording.Commands.Count} commands)");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log.Warning($"replay: {path} not written: {e.Message}");
        }
    }
}
