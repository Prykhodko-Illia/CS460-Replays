using DungeonGame.Game;
using DungeonGame.Game.Commands;

namespace DungeonGame.Controller.Actions;

/// <summary>Space: end the turn.</summary>
public sealed class WaitAction(GameSession session) : IAction
{
    public ActionResult Execute() => ActionResult.Of(session.Execute(new WaitCommand()));
}
