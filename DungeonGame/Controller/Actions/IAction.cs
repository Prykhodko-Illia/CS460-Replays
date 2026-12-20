namespace DungeonGame.Controller.Actions;

/// <summary>
/// What one key does (Command). Game actions hand one <see cref="Game.Commands.GameCommand"/> to the session, which
/// records it and runs it through <see cref="Game.GameHandler"/>; the rules
/// live there, not here. Navigation actions call <see cref="NavigationHandler"/>.
/// </summary>
public interface IAction
{
    ActionResult Execute();
}
