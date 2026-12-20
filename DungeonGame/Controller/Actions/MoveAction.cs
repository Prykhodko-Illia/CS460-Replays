using DungeonGame.Game;
using DungeonGame.Game.Commands;

namespace DungeonGame.Controller.Actions;

/// <summary>W: one step forward.</summary>
public sealed class MoveAction(GameSession session) : IAction
{
    public ActionResult Execute() => ActionResult.Of(session.Execute(new StepCommand()));
}
