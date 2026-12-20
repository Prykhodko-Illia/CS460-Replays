using DungeonGame;
using DungeonGame.Analytics;
using DungeonGame.Controller;
using DungeonGame.Core;
using DungeonGame.Gui;
using DungeonGame.Logging;
using DungeonGame.Replays;
using DungeonGame.Views;

// dotnet run --project DungeonGame [-- [--ui console|gui] [--log <file>] [--log-level debug|info|warning|error]
//                                     [--no-analytics] [--analytics-file <file>] [--seed <n>] [--replay <file>] [--dev] [seed]]
// The console is the default. A seed (--seed 42, or just 42) makes the first map reproducible.
// --dev adds the developer commands (T on the map).
// --replay plays a recorded game back (replays/<game id>.json) and checks that it reaches the recorded state.
// The log goes to a file in the console (--log, default dungeon.log), to the terminal in the window (or to
// --log if given); the default level is info. Analytics go to Amplitude when AMPLITUDE_API_KEY is set.
const string DefaultLogFile = "dungeon.log";
const string DeviceIdFile = "device-id.txt";

if (StartupOptions.Parse(args, out var error) is not { } options)
{
    Console.Error.WriteLine(error);
    return 1;
}

ReplayFile? replay = null;
if (options.ReplayFile is { } replayFile)
{
    try
    {
        replay = ReplayFile.Read(replayFile);
    }
    catch (Exception e) when (e is InvalidDataException or IOException or UnauthorizedAccessException)
    {
        Console.Error.WriteLine($"Can't play the replay: {e.Message}");
        return 1;
    }
}

ILogTarget target = options.LogFile is null && options.IsGui ? new TerminalLogTarget() : new FileLogTarget(options.LogFile ?? DefaultLogFile);
var log = new Log(target, options.LogLevel);
var firstSeed = replay?.Seed ?? options.Seed ?? Random.Shared.Next();
log.Info($"application started (ui {options.Ui}, first seed {firstSeed})");
try
{
    // Disposed at exit: what has not been sent yet is tried once more, for at most two seconds.
    using var analytics = GameAnalytics.Create(options, DeviceIdFile, log);
    if (options.IsGui)
    {
        using var window = new RaylibWindow("Dungeon");
        using var sprites = new Sprites(Path.Combine(AppContext.BaseDirectory, "assets"));
        var app = new GameApplication(window, new GuiScreens(sprites, new GuiTextScreen()), firstSeed, log, analytics, replay is not null, options.Developer);
        if (replay is not null)
            app.Play(replay);
        else
            app.PushLayer(app.NewGame); // the window starts on a new game: its difficulty first
        app.Run();
    }
    else
    {
        var console = new Window();
        var app = new GameApplication(console, new ConsoleScreens(console), firstSeed, log, analytics, replay is not null, options.Developer);
        if (replay is not null)
            app.Play(replay);
        app.Run();
    }
    log.Info("application closed");
    return 0;
}
catch (Exception e)
{
    log.Error($"application crashed: {e}");
    throw;
}
finally
{
    (target as IDisposable)?.Dispose();
}
