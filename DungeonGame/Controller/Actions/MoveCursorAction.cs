using DungeonGame.Views.State;

namespace DungeonGame.Controller.Actions;

/// <summary>W A S D in the inventory: move the cursor. Browsing: free.</summary>
public sealed class MoveCursorAction(InventoryCursor cursor, int columns, int rows) : IAction
{
    public ActionResult Execute()
    {
        cursor.Move(columns, rows);
        return ActionResult.Ok();
    }
}
