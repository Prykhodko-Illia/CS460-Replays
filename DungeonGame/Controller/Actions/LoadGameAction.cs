using DungeonGame.Views.State;

namespace DungeonGame.Controller.Actions;

/// <summary>Enter on the load prompt: loads the save with the typed name.</summary>
public sealed class LoadGameAction(NavigationHandler navigation, TextInput input) : IAction
{
    public ActionResult Execute() => navigation.Load(input.Text.Trim());
}
