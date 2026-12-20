using DungeonGame.Views.State;

namespace DungeonGame.Controller.Actions;

/// <summary>Backspace on a text prompt: removes the last typed character.</summary>
public sealed class EraseAction(TextInput input) : IAction
{
    public ActionResult Execute()
    {
        input.Erase();
        return ActionResult.Ok();
    }
}
