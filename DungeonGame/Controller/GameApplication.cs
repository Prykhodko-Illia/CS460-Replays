using DungeonGame.Achievements;
using DungeonGame.Analytics;
using DungeonGame.Controller.Screens;
using DungeonGame.Core;
using DungeonGame.Game;
using DungeonGame.Game.Events;
using DungeonGame.Game.Replays;
using DungeonGame.Game.Saves;
using DungeonGame.Logging;
using DungeonGame.Messages;
using DungeonGame.Profile;
using DungeonGame.Quests;
using DungeonGame.Replays;
using DungeonGame.Statistics;
using DungeonGame.Views;

namespace DungeonGame.Controller;

/// <summary>
/// The dungeon game and its composition root: every object the application needs is created and connected
/// here, by hand, the same way for both interfaces (<see cref="IScreens"/> is the only difference): the
/// Model's services, the navigation, the screens, and every subscription to the game's events
/// (<see cref="Subscribe"/>). Each screen is built by its own class in <c>Controller/Screens</c>; where the
/// application goes is <see cref="Navigation"/>'s job. Stack: <c>menu → map → inventory</c>, or <c>menu → game over</c> once the
/// game has ended; help can go over any of them, a save or load prompt over the menu or the map.
/// </summary>
public sealed class GameApplication : Application, IGameScreens
{
    private const int MenuMessageLines = 3;
    private const string SavesDirectory = "saves";
    private const string ProfileFile = "profile.json";
    private const string ModsDirectory = "mods";

    private readonly MapScreen map;
    private readonly InventoryScreen inventory;
    private readonly ResultScreen result;
    private readonly AchievementTracker achievements;
    private readonly QuestTracker quests;
    private readonly GameLogger gameLog;
    private readonly ScorecardKeeper scorecards = new();
    private readonly AnalyticsReporter analyticsReporter;
    private readonly ReplayRecorder replays;
    private readonly bool replaying;
    private readonly Log log;
    private readonly GameEvents events;
    private readonly Generator generator;
    private readonly GameSerializer saves;
    private readonly ReplayOverlayScreen replayScreen;
    private readonly int snapshotInterval;

    /// <param name="platform">Runs the main loop: the console or a window.</param>
    /// <param name="views">The views of the same interface.</param>
    /// <param name="seed">Seed of the first new game; later new games get a random one.</param>
    /// <param name="log">The application's log, made from the start-up options.</param>
    /// <param name="analytics">Where usage events go, made from the start-up options.</param>
    /// <param name="replayStore">Where games are recorded, chosen from the start-up options.</param>
    /// <param name="replaying">
    /// The application plays back a replay (<see cref="Play"/>): achievements are read-only and no replay is
    /// recorded, so watching a recording unlocks nothing and leaves the replay store as it is.
    /// </param>
    /// <param name="developer">Developer mode (<c>--dev</c>): T on the map opens the developer prompt.</param>
    /// <param name="snapshotInterval">
    /// Every how many commands a snapshot is taken (<c>--snapshot-interval</c>): by the recorder for the replay file,
    /// and by a watched replay where its file has none.
    /// </param>
    public GameApplication(IPlatform platform, IScreens views, int seed, Log log, GameAnalytics analytics, IReplayStore replayStore, bool replaying = false, bool developer = false, int snapshotInterval = 10) : base(platform)
    {
        ArgumentNullException.ThrowIfNull(views);
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(analytics);
        ArgumentNullException.ThrowIfNull(replayStore);
        var menuMessages = new MessageLog(MenuMessageLines);

        // Model services: one event bus for the application; every game, new or loaded, publishes on it.
        events = new GameEvents();
        generator = new Generator(events);
        saves = new GameSerializer(SavesDirectory, generator, events);
        this.snapshotInterval = snapshotInterval;

        // The player's profile and the achievements: one profile for every game; each achievement class
        // found in the game or in a mod is created, with constructor services from the published list.
        // A class that cannot be created is a warning in the log, and skipped.
        this.log = log;
        var profile = PlayerProfile.Load(ProfileFile);
        if (profile.Problem is { } problem)
            log.Warning($"profile: {problem}");
        var services = new Dictionary<Type, object>
        {
            [typeof(GameEvents)] = events,
            [typeof(PlayerProfile)] = profile,
            [typeof(Log)] = log,
            [typeof(ScorecardKeeper)] = scorecards,
            [typeof(GameAnalytics)] = analytics,
        };
        Action<string> skipped = reason => log.Warning($"skipped: {reason}");

        // Mods: every DLL in mods/ next to the game; the game never references them.
        var mods = ModFolder.Load(Path.Combine(AppContext.BaseDirectory, ModsDirectory), reason => log.Warning($"mod skipped: {reason}"));
        foreach (var mod in mods)
            log.Info($"mod loaded: {mod.GetName().Name} ({Path.GetFileName(mod.Location)})");
        IReadOnlyList<System.Reflection.Assembly> assemblies = [typeof(GameApplication).Assembly, .. mods];

        var found = new ClassFactory<Achievement>(services, a => a.Name).CreateAll(assemblies, skipped);
        achievements = new AchievementTracker(profile, found);

        // The quests: every quest class found, created the same way; each game offers some of them.
        var questPool = new ClassFactory<Quest>(services, q => q.Name).CreateAll(assemblies, skipped);
        quests = new QuestTracker(questPool);
        log.Info($"{found.Count} achievements, {questPool.Count} quests");

        // The log of the games: every game event, from whichever game is being played.
        gameLog = new GameLogger(log);
        analyticsReporter = new AnalyticsReporter(analytics);

        // Every game is recorded in the replay store; a run that plays a replay back records only once it is taken over.
        replays = new ReplayRecorder(replayStore, log, snapshotInterval);
        this.replaying = replaying;

        // Controller: where the application goes.
        Navigation = new NavigationHandler(this, this, generator, saves, menuMessages, seed);

        // Screens: each built by its own class; help and the prompts are shared by several screens.
        // Every screen's keys report the actions they run to the log.
        var actions = new ActionLogger(log);
        var help = new HelpScreen(views, Navigation, actions);
        var prompts = new PromptScreen(views, Navigation, actions);
        if (developer)
            log.Info("developer mode: T on the map opens the developer prompt");
        map = new MapScreen(views, Navigation, help, actions, prompts, new QuestsScreen(views, Navigation, help, actions, quests),
            developer ? new DeveloperCommandParser() : null);
        inventory = new InventoryScreen(views, Navigation, help, actions);
        result = new ResultScreen(views, Navigation, help, actions);
        var achievementsScreen = new AchievementsScreen(views, Navigation, help, actions, achievements);
        NewGame = new DifficultyScreen(views, Navigation, help, actions).Create();
        replayScreen = new ReplayOverlayScreen(views, Navigation, help, actions, quests.Statuses);
        Menu = new MenuScreen(views, Navigation, help, actions, prompts, achievementsScreen, NewGame).Create(menuMessages);

        Subscribe(events);
        PushLayer(Menu);
    }

    public NavigationHandler Navigation { get; }

    public ILayer Menu { get; }

    /// <summary>The difficulty screen of a new game; the window opens it at start-up.</summary>
    public ILayer NewGame { get; }

    /// <summary>The map of a new or loaded game, with its inventory behind I.</summary>
    public ILayer Game(GameSession session) => map.Create(session, inventory.Create(session));

    public ILayer Result(GameSession session) => result.Create(session);

    /// <summary>The replay being watched (<see cref="Play"/>); <c>null</c> when none is.</summary>
    public ReplayNavigator? Replay { get; private set; }

    /// <summary>
    /// <c>--replay</c>: plays <paramref name="replay"/> through at once on a new game with its seed (keeping
    /// snapshots on the way), compares the state with the recorded one, and opens the replay screen at the last step.
    /// </summary>
    public void Play(ReplayDocument replay)
    {
        achievements.ReadOnly = true;
        Replay = new ReplayNavigator(replay, generator, saves, events, new SnapshotCache(snapshotInterval), log);
        Replay.Seek(Replay.LastStep);
        PushLayer(replayScreen.Create(Replay, TakeOver));
    }

    /// <summary>
    /// R on the replay screen (R5): the game at the step becomes an ordinary game. Achievements count again, the
    /// recorder starts and records it as a fork of the replay, the replay screen closes and the map opens.
    /// </summary>
    private void TakeOver(TakeOverResult taken)
    {
        var session = taken.Session ?? throw new InvalidOperationException("Nothing was taken over.");
        achievements.ReadOnly = false;
        replays.Subscribe(events); // the last subscriber, as in Subscribe
        replays.StartForkAsync(session, taken.ParentId, taken.ForkAt).GetAwaiter().GetResult();
        Replay = null;
        Navigation.Close();
        Navigation.Continue(session);
    }

    /// <summary>
    /// Everything that listens to the game, in one place, in the order it hears an event. The log first, so it
    /// writes an event before anyone reacts to it; then the scorecard, so everyone after it reads it up to date.
    /// Quests and achievements announce on ActionFinished, after the action, so their messages also reach the
    /// result screen opened on GameEnded; quests first, so an achievement sees a quest's reward. Analytics
    /// only reports, so its place does not matter. The replay recorder records after them all, so the state it
    /// records already holds quest rewards.
    /// </summary>
    private void Subscribe(GameEvents events)
    {
        gameLog.Subscribe(events);
        scorecards.Subscribe(events);
        quests.Subscribe(events);
        achievements.Subscribe(events);
        analyticsReporter.Subscribe(events);
        if (!replaying)
            replays.Subscribe(events);
        // While a replay is watched, the end of its game shows no result screen: the replay screen stays.
        events.Subscribe<GameEnded>(_ =>
        {
            if (Replay is null)
                Navigation.ShowResult();
        });
    }
}
