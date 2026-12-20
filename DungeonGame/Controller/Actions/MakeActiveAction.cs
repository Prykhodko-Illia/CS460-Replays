using DungeonGame.Game;
using DungeonGame.Game.Commands;
using DungeonGame.Messages;
using DungeonGame.Views.State;

namespace DungeonGame.Controller.Actions;

/// <summary>Enter in the inventory: equip, or make active, the item under the cursor.</summary>
public sealed class MakeActiveAction(InventoryCursor cursor, GameSession session) : IAction
{
    public ActionResult Execute() =>
        cursor.Selected is { } item ? ActionResult.Of(session.Execute(new MakeActiveCommand(session.Inventory.PositionOf(item)))) : ActionResult.Fail(new NothingSelected());
}
