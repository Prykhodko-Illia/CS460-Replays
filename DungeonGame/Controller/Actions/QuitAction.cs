namespace DungeonGame.Controller.Actions;

/// <summary>Menu Q: ends the application. Nothing is saved.</summary>
public sealed class QuitAction(NavigationHandler navigation) : IAction
{
    public ActionResult Execute() => navigation.Quit();
}
