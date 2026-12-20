using DungeonGame.Controller.Actions;
using DungeonGame.Core;
using DungeonGame.Game;
using DungeonGame.Views;

namespace DungeonGame.Controller.Screens;

/// <summary>The map of one game: the gameplay keys, each playing one <see cref="Game.Commands.GameCommand"/> on the session.</summary>
/// <param name="developer">The developer commands with <c>--dev</c>, else <c>null</c>: then T is not bound, so help does not list it and it is an unknown key.</param>
public sealed class MapScreen(IScreens views, NavigationHandler navigation, HelpScreen help, IActionObserver actions, PromptScreen prompts, QuestsScreen quests, DeveloperCommandParser? developer)
{
    /// <param name="inventory">The inventory screen of the same game, opened with I.</param>
    public ILayer Create(GameSession session, ILayer inventory)
    {
        var gameplay = new KeyBindings("Map", actions)
            .Bind(Key.Q, new RotateAction(session, Rotation.Left), "Rotate left")
            .Bind(Key.E, new RotateAction(session, Rotation.Right), "Rotate right")
            .Bind(Key.W, new MoveAction(session), "Step forward")
            .Bind(Key.A, new AttackAction(session), "Attack")
            .Bind(Key.F, new CastAction(session), "Cast magic bolt")
            .Bind(Key.C, new PickupAction(session), "Pick up")
            .Bind(Key.P, new UsePotionAction(session), "Use potion")
            .Bind(Key.S, new UseScrollAction(session), "Use scroll")
            .Bind(Key.B, new BombAction(session), "Use bomb")
            .Bind(Key.Space, new WaitAction(session), "Wait")
            .Bind(Key.V, new OpenSaveAction(navigation, prompts.Save(session.Messages)), "Save")
            .Bind(Key.I, new OpenLayerAction(navigation, inventory), "Inventory")
            .Bind(Key.J, new OpenLayerAction(navigation, quests.Create()), "Quests")
            .Bind(Key.Escape, new CloseLayerAction(navigation), "Menu"); // the game stays in memory: R resumes it
        if (developer is not null)
            gameplay.Bind(Key.T, new OpenLayerAction(navigation, prompts.Developer(session, developer)), "Developer command");
        var keys = help.AddTo(gameplay);
        return new ScreenLayer(new GameScreenController(keys, session), views.Map(session, quests.Statuses, keys.Hints));
    }
}
