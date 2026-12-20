namespace DungeonGame.Controller.Actions;

/// <summary>Menu R: back to the game in memory.</summary>
public sealed class ResumeAction(NavigationHandler navigation) : IAction
{
    public ActionResult Execute() => navigation.Resume();
}
