using DungeonGame.Views.State;

namespace DungeonGame.Controller.Actions;

/// <summary>Enter on the save prompt: saves the game in memory under the typed name.</summary>
public sealed class SaveGameAction(NavigationHandler navigation, TextInput input) : IAction
{
    public ActionResult Execute() => navigation.Save(input.Text.Trim());
}
