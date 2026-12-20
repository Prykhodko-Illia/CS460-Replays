using DungeonGame.Game;
using DungeonGame.Game.Commands;
using DungeonGame.Messages;
using DungeonGame.Views.State;

namespace DungeonGame.Controller.Actions;

/// <summary>X in the inventory: drop the item under the cursor.</summary>
public sealed class DropAction(InventoryCursor cursor, GameSession session) : IAction
{
    public ActionResult Execute() =>
        cursor.Selected is { } item ? ActionResult.Of(session.Execute(new DropCommand(session.Inventory.PositionOf(item)))) : ActionResult.Fail(new NothingSelected());
}
