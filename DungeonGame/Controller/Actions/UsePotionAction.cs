using DungeonGame.Game;
using DungeonGame.Game.Commands;

namespace DungeonGame.Controller.Actions;

/// <summary>P: drink the active potion.</summary>
public sealed class UsePotionAction(GameSession session) : IAction
{
    public ActionResult Execute() => ActionResult.Of(session.Execute(new DrinkPotionCommand()));
}
