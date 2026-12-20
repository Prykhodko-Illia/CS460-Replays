using DungeonGame.Game;
using DungeonGame.Game.Commands;

namespace DungeonGame.Controller.Actions;

/// <summary>B: the active bomb explodes around the player.</summary>
public sealed class BombAction(GameSession session) : IAction
{
    public ActionResult Execute() => ActionResult.Of(session.Execute(new UseBombCommand()));
}
