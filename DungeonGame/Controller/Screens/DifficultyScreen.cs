using DungeonGame.Controller.Actions;
using DungeonGame.Core;
using DungeonGame.Game;
using DungeonGame.Messages;
using DungeonGame.Views;
using DungeonGame.Views.State;

namespace DungeonGame.Controller.Screens;

/// <summary>
/// Choosing the difficulty of a new game, opened by N in the main menu (and first thing in the window):
/// 1, 2, 3 start a new game at <see cref="Difficulty.Easy"/>, <see cref="Difficulty.Normal"/> or
/// <see cref="Difficulty.Hard"/>, in the order of <see cref="Difficulty.All"/>; Esc goes back.
/// </summary>
public sealed class DifficultyScreen(IScreens views, NavigationHandler navigation, HelpScreen help, IActionObserver actions)
{
    public ILayer Create()
    {
        var keys = new KeyBindings("New game", actions);
        for (var i = 0; i < Difficulty.All.Count; i++)
            keys.Bind(Key.D1 + i, new NewGameAction(navigation, Difficulty.All[i]), Difficulty.All[i].Name);
        keys.Bind(Key.Escape, new CloseLayerAction(navigation), "Back");
        help.AddTo(keys);
        var error = new MessageSlot();
        return new ScreenLayer(new DialogController(keys, error, new UnknownKey()), views.Difficulty(Difficulty.All, keys.Hints, error));
    }
}
