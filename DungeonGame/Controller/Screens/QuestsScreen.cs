using DungeonGame.Controller.Actions;
using DungeonGame.Core;
using DungeonGame.Messages;
using DungeonGame.Quests;
using DungeonGame.Views;
using DungeonGame.Views.State;

namespace DungeonGame.Controller.Screens;

/// <summary>The quests of the game being played, opened from the map with J; Esc goes back to the map.</summary>
public sealed class QuestsScreen(IScreens views, NavigationHandler navigation, HelpScreen help, IActionObserver actions, QuestTracker quests)
{
    /// <summary>For the window's quest panel: the quests of the game being played, read on every render.</summary>
    public Func<IReadOnlyList<QuestInfo>> Statuses => quests.Statuses;

    public ILayer Create()
    {
        var keys = help.AddTo(new KeyBindings("Quests", actions).Bind(Key.Escape, new CloseLayerAction(navigation), "Back"));
        return new ScreenLayer(new DialogController(keys, new MessageSlot(), new UnknownKey()), views.Quests(quests.Statuses, keys.Hints));
    }
}
