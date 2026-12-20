using DungeonGame.Game;
using DungeonGame.Game.Commands;

namespace DungeonGame.Controller.Actions;

/// <summary>C: pick up what lies on the player's tile (or reveal a mimic in front).</summary>
public sealed class PickupAction(GameSession session) : IAction
{
    public ActionResult Execute() => ActionResult.Of(session.Execute(new PickUpCommand()));
}
