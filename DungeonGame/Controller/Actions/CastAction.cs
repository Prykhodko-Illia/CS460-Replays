using DungeonGame.Game;
using DungeonGame.Game.Commands;

namespace DungeonGame.Controller.Actions;

/// <summary>F: a magic bolt at the enemy in front.</summary>
public sealed class CastAction(GameSession session) : IAction
{
    public ActionResult Execute() => ActionResult.Of(session.Execute(new CastBoltCommand()));
}
