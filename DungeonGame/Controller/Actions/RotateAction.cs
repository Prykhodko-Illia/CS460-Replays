using DungeonGame.Game;
using DungeonGame.Game.Commands;

namespace DungeonGame.Controller.Actions;

/// <summary>Q / E: turn left or right.</summary>
public sealed class RotateAction(GameSession session, Rotation rotation) : IAction
{
    public ActionResult Execute() => ActionResult.Of(session.Execute(new RotateCommand(rotation)));
}
