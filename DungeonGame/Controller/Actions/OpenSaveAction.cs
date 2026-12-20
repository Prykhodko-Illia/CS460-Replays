using DungeonGame.Core;

namespace DungeonGame.Controller.Actions;

/// <summary>Menu S / map V: opens the save prompt, if there is a game to save.</summary>
public sealed class OpenSaveAction(NavigationHandler navigation, ILayer prompt) : IAction
{
    public ActionResult Execute() => navigation.OpenSavePrompt(prompt);
}
