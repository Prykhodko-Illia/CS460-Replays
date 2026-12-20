using DungeonGame;
using DungeonGame.Analytics;
using DungeonGame.Controller;
using DungeonGame.Core;
using DungeonGame.Game.Replays;
using DungeonGame.Gui;
using DungeonGame.Logging;
using DungeonGame.Replays;
using DungeonGame.Views;

// dotnet run --project DungeonGame [-- [--ui console|gui] [--log <file>] [--log-level debug|info|warning|error]
//                                     [--no-analytics] [--analytics-file <file>] [--seed <n>] [--replay <file or id>]
//                                     [--replay-store file|http] [--replay-url <url>] [--dev] [seed]]
// The console is the default. A seed (--seed 42, or just 42) makes the first map reproducible.
// --dev adds the developer commands (T on the map).
// --replay plays a recorded game back and checks that it reaches the recorded state: a file or an id with the file
// store (replays/<id>.json), an id with the replay server.
// --replay-store chooses where games are recorded: file (default, replays/) or http (the replay server at
// --replay-url, default http://localhost:5080).
// The log goes to a file in the console (--log, default dungeon.log), to the terminal in the window (or to
// --log if given); the default level is info. Analytics go to Amplitude when AMPLITUDE_API_KEY is set.
const string DefaultLogFile = "dungeon.log";
const string DeviceIdFile = "device-id.txt";
const string ReplaysDirectory = "replays";
var replayTimeout = TimeSpan.FromSeconds(3);

if (StartupOptions.Parse(args, out var error) is not { } options)
{
    Console.Error.WriteLine(error);
    return 1;
}

// Where games are recorded and replays are read from: the one place that knows files or HTTP.
using var replayHttp = options.IsHttpReplayStore
    ? new HttpClient { BaseAddress = new Uri(options.ReplayUrl.TrimEnd('/') + "/"), Timeout = replayTimeout }
    : null;
IReplayStore replayStore = replayHttp is null ? new FileReplayStore(ReplaysDirectory) : new HttpReplayStore(replayHttp);

// Waited for here, not awaited: the window must be created on the main thread.
ReplayDocument? replay = null;
if (options.ReplayFile is { } replaySource)
{
    var found = replayStore.GetAsync(new ReplayId(replaySource)).GetAwaiter().GetResult();
    if (found is not { Ok: true, Value: { } document })
    {
        Console.Error.WriteLine($"Can't play the replay: {found.Error?.Message}");
        return 1;
    }
    replay = document;
}

ILogTarget target = options.LogFile is null && options.IsGui ? new TerminalLogTarget() : new FileLogTarget(options.LogFile ?? DefaultLogFile);
var log = new Log(target, options.LogLevel);
var firstSeed = replay?.Metadata.Seed ?? options.Seed ?? Random.Shared.Next();
log.Info($"application started (ui {options.Ui}, first seed {firstSeed})");
log.Info(options.IsHttpReplayStore ? $"replays: the replay server at {options.ReplayUrl}" : $"replays: files in {ReplaysDirectory}/");
try
{
    // Disposed at exit: what has not been sent yet is tried once more, for at most two seconds.
    using var analytics = GameAnalytics.Create(options, DeviceIdFile, log);
    if (options.IsGui)
    {
        using var window = new RaylibWindow("Dungeon");
        using var sprites = new Sprites(Path.Combine(AppContext.BaseDirectory, "assets"));
        var app = new GameApplication(window, new GuiScreens(sprites, new GuiTextScreen()), firstSeed, log, analytics, replayStore, replay is not null, options.Developer);
        if (replay is not null)
            app.Play(replay);
        else
            app.PushLayer(app.NewGame); // the window starts on a new game: its difficulty first
        app.Run();
    }
    else
    {
        var console = new Window();
        var app = new GameApplication(console, new ConsoleScreens(console), firstSeed, log, analytics, replayStore, replay is not null, options.Developer);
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
