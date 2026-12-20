using DungeonGame.Controller.Actions;
using DungeonGame.Core;
using DungeonGame.Game;
using DungeonGame.Messages;
using DungeonGame.Views;
using DungeonGame.Views.State;

namespace DungeonGame.Controller.Screens;

/// <summary>The result of a finished game, over the menu; Esc goes back to the menu.</summary>
public sealed class ResultScreen(IScreens views, NavigationHandler navigation, HelpScreen help, IActionObserver actions)
{
    public ILayer Create(GameSession session)
    {
        var keys = help.AddTo(new KeyBindings("Game over", actions).Bind(Key.Escape, new CloseLayerAction(navigation), "Menu"));
        var error = new MessageSlot();
        return new ScreenLayer(new DialogController(keys, error, new UnknownKey()), views.GameOver(session, keys.Hints, error));
    }
}
