using DungeonGame.Controller.Actions;
using DungeonGame.Core;
using DungeonGame.Game;
using DungeonGame.Views;
using DungeonGame.Views.State;

namespace DungeonGame.Controller.Screens;

/// <summary>The inventory of one game: a cursor over the columns; equip, inspect, drop.</summary>
public sealed class InventoryScreen(IScreens views, NavigationHandler navigation, HelpScreen help, IActionObserver actions)
{
    public ILayer Create(GameSession session)
    {
        var cursor = new InventoryCursor(session.Inventory);
        var keys = help.AddTo(new KeyBindings("Inventory", actions)
            .Bind(Key.W, new MoveCursorAction(cursor, 0, -1), "Up")
            .Bind(Key.S, new MoveCursorAction(cursor, 0, 1), "Down")
            .Bind(Key.A, new MoveCursorAction(cursor, -1, 0), "Left")
            .Bind(Key.D, new MoveCursorAction(cursor, 1, 0), "Right")
            .Bind(Key.Enter, new MakeActiveAction(cursor, session), "Equip / make active")
            .Bind(Key.E, new InspectAction(cursor), "Inspect")
            .Bind(Key.X, new DropAction(cursor, session), "Drop")
            .Bind(Key.Escape, new CloseLayerAction(navigation), "Back"));
        return new ScreenLayer(new GameScreenController(keys, session), views.Inventory(session, cursor, keys.Hints));
    }
}
