using DungeonGame.Achievements;
using DungeonGame.Controller.Actions;
using DungeonGame.Core;
using DungeonGame.Messages;
using DungeonGame.Views;
using DungeonGame.Views.State;

namespace DungeonGame.Controller.Screens;

/// <summary>The achievements of the profile, opened from the main menu; Esc goes back.</summary>
public sealed class AchievementsScreen(IScreens views, NavigationHandler navigation, HelpScreen help, IActionObserver actions, AchievementTracker achievements)
{
    public ILayer Create()
    {
        var keys = help.AddTo(new KeyBindings("Achievements", actions).Bind(Key.Escape, new CloseLayerAction(navigation), "Back"));
        return new ScreenLayer(
            new DialogController(keys, new MessageSlot(), new UnknownKey()),
            views.Achievements(achievements.Statuses, keys.Hints));
    }
}
