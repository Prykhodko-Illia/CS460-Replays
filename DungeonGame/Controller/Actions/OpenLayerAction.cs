using DungeonGame.Core;

namespace DungeonGame.Controller.Actions;

/// <summary>Opens a screen on top of the current one. Switching screens: free.</summary>
public sealed class OpenLayerAction(NavigationHandler navigation, ILayer layer) : IAction
{
    public ActionResult Execute() => navigation.Open(layer);
}
