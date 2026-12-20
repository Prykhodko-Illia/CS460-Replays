using DungeonGame.Game;
using DungeonGame.Game.Commands;

namespace DungeonGame.Controller.Actions;

/// <summary>A: the sword on the enemy in front.</summary>
public sealed class AttackAction(GameSession session) : IAction
{
    public ActionResult Execute() => ActionResult.Of(session.Execute(new AttackCommand()));
}
