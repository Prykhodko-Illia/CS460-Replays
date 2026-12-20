using DungeonGame.Controller.Actions;
using DungeonGame.Core;
using DungeonGame.Messages;
using DungeonGame.Views;

namespace DungeonGame.Controller.Screens;

/// <summary>The main menu, at the bottom of the layer stack: new game, resume, save, load, achievements, quit.</summary>
/// <param name="newGame">The difficulty screen, opened by N.</param>
public sealed class MenuScreen(IScreens views, NavigationHandler navigation, HelpScreen help, IActionObserver actions, PromptScreen prompts, AchievementsScreen achievements, ILayer newGame)
{
    /// <param name="messages">The menu's own messages, e.g. "No game to resume."</param>
    public ILayer Create(MessageLog messages)
    {
        var keys = help.AddTo(new KeyBindings("Main menu", actions)
            .Bind(Key.N, new OpenLayerAction(navigation, newGame), "New game")
            .Bind(Key.R, new ResumeAction(navigation), "Resume")
            .Bind(Key.S, new OpenSaveAction(navigation, prompts.Save(messages)), "Save")
            .Bind(Key.L, new OpenLayerAction(navigation, prompts.Load(messages)), "Load")
            .Bind(Key.A, new OpenLayerAction(navigation, achievements.Create()), "Achievements")
            .Bind(Key.Q, new QuitAction(navigation), "Quit"));
        return new ScreenLayer(new MenuController(keys, messages), views.MainMenu(messages, keys.Hints));
    }
}
