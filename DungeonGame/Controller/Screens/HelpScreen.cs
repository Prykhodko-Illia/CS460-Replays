using DungeonGame.Controller.Actions;
using DungeonGame.Core;
using DungeonGame.Messages;
using DungeonGame.Views;
using DungeonGame.Views.State;

namespace DungeonGame.Controller.Screens;

/// <summary>Help for any screen: H opens a screen listing that screen's keys; Esc goes back.</summary>
public sealed class HelpScreen(IScreens views, NavigationHandler navigation, IActionObserver actions)
{
    /// <summary>Binds H on <paramref name="screen"/> to a help screen that lists the screen's keys, H included.</summary>
    public KeyBindings AddTo(KeyBindings screen)
    {
        var keys = new KeyBindings($"Help: {screen.Screen}", actions).Bind(Key.Escape, new CloseLayerAction(navigation), "Back");
        var error = new MessageSlot();
        var help = new ScreenLayer(
            new DialogController(keys, error, new UnknownKeyInHelp()),
            views.Help(screen.Screen, screen.Hints, keys.Hints, error));
        return screen.Bind(Key.H, new OpenLayerAction(navigation, help), "Help");
    }
}
