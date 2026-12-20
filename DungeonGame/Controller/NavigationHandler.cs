using DungeonGame.Controller.Actions;
using DungeonGame.Core;
using DungeonGame.Game;
using DungeonGame.Game.Events;
using DungeonGame.Game.Saves;
using DungeonGame.Messages;
using DungeonGame.Views.State;

namespace DungeonGame.Controller;

/// <summary>The screens of a game, built by the composition root (<see cref="GameApplication"/>).</summary>
public interface IGameScreens
{
    /// <summary>The main menu, at the bottom of the layer stack.</summary>
    ILayer Menu { get; }

    /// <summary>The map of <paramref name="session"/>, with its inventory and help behind it.</summary>
    ILayer Game(GameSession session);

    /// <summary>The result of the finished <paramref name="session"/>.</summary>
    ILayer Result(GameSession session);
}

/// <summary>
/// Where the application is and where it goes: the game in memory, new game, resume, save, load, the result
/// screen, opening and closing screens, quitting. Specific to this game, not part of the engine; the Model
/// knows nothing about it: the composition root subscribes <see cref="ShowResult"/> to <see cref="GameEnded"/>.
/// Every refusal comes back as an <see cref="ActionResult"/> with its message.
/// </summary>
public sealed class NavigationHandler(
    IApplication app,
    IGameScreens screens,
    Generator generator,
    GameSerializer saves,
    MessageLog menuMessages,
    int firstSeed)
{
    private int? firstSeed = firstSeed;
    private ILayer? game;

    /// <summary>The game in memory: kept when going back to the menu, replaced by a new or loaded one.</summary>
    public GameSession? Session { get; private set; }

    /// <summary>The seed given at start-up for the first new game, then a random one for every next game.</summary>
    public int NextSeed()
    {
        var seed = firstSeed ?? Random.Shared.Next();
        firstSeed = null;
        return seed;
    }

    /// <summary>From the difficulty screen: closes it and starts a new game at <paramref name="difficulty"/>.</summary>
    public ActionResult NewGame(Difficulty difficulty)
    {
        app.PopLayer();
        NewGame(NextSeed(), difficulty);
        return ActionResult.Ok();
    }

    /// <summary>A new game with <paramref name="seed"/> at <paramref name="difficulty"/> (e.g. a replay's).</summary>
    public void NewGame(int seed, Difficulty difficulty) => StartSession(generator.CreateSession(seed, difficulty));

    /// <summary>Makes <paramref name="session"/> the game in memory and shows it (e.g. a replay that was taken over).</summary>
    public void Continue(GameSession session) => StartSession(session);

    /// <summary>Back to the game in memory, if it is still going on.</summary>
    public ActionResult Resume()
    {
        if (Session is null)
            return ActionResult.Fail(new NoGameToResume());
        if (Session.State.IsOver)
            return ActionResult.Fail(new GameOverStartNew());
        ShowGame();
        return ActionResult.Ok();
    }

    /// <summary>Opens the save prompt, if there is a game that can be saved.</summary>
    public ActionResult OpenSavePrompt(ILayer prompt)
    {
        if (Session is null)
            return ActionResult.Fail(new NoGameToSave());
        if (Session.State.IsOver)
            return ActionResult.Fail(new GameOverNothingToSave());
        app.PushLayer(prompt);
        return ActionResult.Ok();
    }

    /// <summary>Writes the game in memory under <paramref name="name"/> and closes the prompt. The same name replaces the old save.</summary>
    public ActionResult Save(string name)
    {
        if (!GameSerializer.IsValidName(name))
            return ActionResult.Fail(new InvalidSaveName(GameSerializer.MaxNameLength));
        if (Session is not { } session)
            return ActionResult.Fail(new NoGameToSave());

        var replaced = saves.Exists(name);
        try
        {
            saves.Save(session, name);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return ActionResult.Fail(new SaveFailed(e.Message));
        }

        app.PopLayer();
        return ActionResult.Ok(new GameSaved(name, replaced));
    }

    /// <summary>Replaces the game in memory with the save <paramref name="name"/>, closes the prompt and shows the game.</summary>
    public ActionResult Load(string name)
    {
        if (!GameSerializer.IsValidName(name) || !saves.Exists(name))
            return ActionResult.Fail(new NoSuchSave(name));

        GameSession session;
        try
        {
            session = saves.Load(name);
        }
        catch (Exception e) when (e is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            return ActionResult.Fail(new LoadFailed(name, e.Message));
        }

        app.PopLayer();
        session.Messages.Add(new GameLoaded(name));
        StartSession(session);
        return ActionResult.Ok();
    }

    /// <summary>The saves to list under a prompt.</summary>
    public SaveListing ListSaves()
    {
        try
        {
            return new SaveListing(saves.ListSaves());
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new SaveListing([], e.Message);
        }
    }

    /// <summary>Closes every screen down to the menu and shows the result of the game in memory.</summary>
    public void ShowResult()
    {
        var session = Session ?? throw new InvalidOperationException("No game in memory.");
        while (app.GetLayer() != screens.Menu)
            app.PopLayer();
        app.PushLayer(screens.Result(session));
    }

    public ActionResult Open(ILayer layer)
    {
        app.PushLayer(layer);
        return ActionResult.Ok();
    }

    public ActionResult Close()
    {
        app.PopLayer();
        return ActionResult.Ok();
    }

    /// <summary>Ends the application. Nothing is saved.</summary>
    public ActionResult Quit()
    {
        app.Stop();
        return ActionResult.Ok();
    }

    private void StartSession(GameSession session)
    {
        Session = session;
        game = screens.Game(session);
        ShowGame();
    }

    private void ShowGame()
    {
        var layer = game ?? throw new InvalidOperationException("No game in memory.");
        menuMessages.Clear();
        app.PushLayer(layer);
    }
}
