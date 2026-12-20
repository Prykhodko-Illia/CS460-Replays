using DungeonGame.Achievements;
using DungeonGame.Core;
using DungeonGame.Game;
using DungeonGame.Messages;
using DungeonGame.Quests;
using DungeonGame.Views.State;
using DungeonGame.Replays;

namespace DungeonGame.Views;

/// <summary>
/// The views of one interface (console or window). A view gets what it shows: the Model, its screen state
/// and the key hints, never an action or a controller.
/// </summary>
public interface IScreens
{
    IView MainMenu(MessageLog messages, IReadOnlyList<KeyHint> keys);

    /// <param name="quests">The game's quests, read on every render (the window shows them in a panel).</param>
    IView Map(GameSession session, Func<IReadOnlyList<QuestInfo>> quests, IReadOnlyList<KeyHint> keys);

    IView Inventory(GameSession session, InventoryCursor cursor, IReadOnlyList<KeyHint> keys);

    /// <param name="screenKeys">The keys of the screen the help is about.</param>
    IView Help(string screenName, IReadOnlyList<KeyHint> screenKeys, IReadOnlyList<KeyHint> keys, MessageSlot error);

    IView GameOver(GameSession session, IReadOnlyList<KeyHint> keys, MessageSlot error);

    /// <param name="saves">The existing saves, read on every render.</param>
    /// <param name="achievements">Every achievement and whether it is unlocked, read on every render.</param>
    IView Achievements(Func<IReadOnlyList<AchievementStatus>> achievements, IReadOnlyList<KeyHint> keys);

    /// <param name="quests">The quests of the game being played, read on every render.</param>
    IView Quests(Func<IReadOnlyList<QuestInfo>> quests, IReadOnlyList<KeyHint> keys);

    /// <param name="difficulties">The difficulties a new game can have, in the order of their keys.</param>
    IView Difficulty(IReadOnlyList<Difficulty> difficulties, IReadOnlyList<KeyHint> keys, MessageSlot error);

    IView TextInput(string prompt, Func<SaveListing> saves, TextInput input, IReadOnlyList<KeyHint> keys, MessageSlot error);

    /// <summary>
    /// A watched replay: the map of the game at the current step (<paramref name="session"/> is read on every render:
    /// the game is another object after a restore), with the step and the replay's state under the keys.
    /// </summary>
    IView ReplayOverlay(Func<GameSession> session, Func<IReadOnlyList<QuestInfo>> quests, Func<ReplayPosition> position, IReadOnlyList<KeyHint> keys, MessageSlot error);

    /// <summary>Typing the step of a watched replay to jump to.</summary>
    IView StepPrompt(Func<ReplayPosition> position, TextInput input, IReadOnlyList<KeyHint> keys, MessageSlot error);

    /// <param name="usages">How each developer command is typed.</param>
    IView DeveloperPrompt(GameSession session, IReadOnlyList<string> usages, TextInput input, IReadOnlyList<KeyHint> keys, MessageSlot error);
}
