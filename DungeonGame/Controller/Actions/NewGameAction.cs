using DungeonGame.Game;

namespace DungeonGame.Controller.Actions;

/// <summary>1, 2, 3 on the difficulty screen: a new game at <paramref name="difficulty"/> replaces the one in memory.</summary>
public sealed class NewGameAction(NavigationHandler navigation, Difficulty difficulty) : IAction
{
    public ActionResult Execute() => navigation.NewGame(difficulty);
}
