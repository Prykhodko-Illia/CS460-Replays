namespace DungeonGame.Controller.Actions;

/// <summary>Closes the current screen and returns to the one below. Switching screens: free.</summary>
public sealed class CloseLayerAction(NavigationHandler navigation) : IAction
{
    public ActionResult Execute() => navigation.Close();
}
