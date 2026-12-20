using DungeonGame.Game;
using DungeonGame.Game.Commands;

namespace DungeonGame.Controller.Actions;

/// <summary>S: the active scroll on the enemy in front.</summary>
public sealed class UseScrollAction(GameSession session) : IAction
{
    public ActionResult Execute() => ActionResult.Of(session.Execute(new ReadScrollCommand()));
}
