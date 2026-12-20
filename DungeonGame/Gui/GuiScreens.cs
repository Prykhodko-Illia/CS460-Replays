using DungeonGame.Achievements;
using DungeonGame.Core;
using DungeonGame.Game;
using DungeonGame.Messages;
using DungeonGame.Quests;
using DungeonGame.Views;
using DungeonGame.Views.State;
using DungeonGame.Replays;

namespace DungeonGame.Gui;

/// <summary>
/// The window interface. The map is drawn with sprites (<see cref="GuiMapView"/>); the other screens are, for
/// now, the console views drawn as text in the window.
/// </summary>
public sealed class GuiScreens(Sprites sprites, ITextScreen text) : IScreens
{
    public IView MainMenu(MessageLog messages, IReadOnlyList<KeyHint> keys) => new MainMenuView(text, messages, keys);

    public IView Map(GameSession session, Func<IReadOnlyList<QuestInfo>> quests, IReadOnlyList<KeyHint> keys) =>
        new GuiMapView(session, quests, keys, sprites);

    public IView Inventory(GameSession session, InventoryCursor cursor, IReadOnlyList<KeyHint> keys) =>
        new InventoryView(text, session, cursor, keys);

    public IView Help(string screenName, IReadOnlyList<KeyHint> screenKeys, IReadOnlyList<KeyHint> keys, MessageSlot error) =>
        new HelpView(text, screenName, screenKeys, keys, error);

    public IView GameOver(GameSession session, IReadOnlyList<KeyHint> keys, MessageSlot error) =>
        new GameOverView(text, session, keys, error);

    public IView Achievements(Func<IReadOnlyList<AchievementStatus>> achievements, IReadOnlyList<KeyHint> keys) =>
        new AchievementsView(text, achievements, keys);

    public IView Quests(Func<IReadOnlyList<QuestInfo>> quests, IReadOnlyList<KeyHint> keys) =>
        new QuestsView(text, quests, keys);

    public IView Difficulty(IReadOnlyList<Difficulty> difficulties, IReadOnlyList<KeyHint> keys, MessageSlot error) =>
        new DifficultyView(text, difficulties, keys, error);

    public IView TextInput(string prompt, Func<SaveListing> saves, TextInput input, IReadOnlyList<KeyHint> keys, MessageSlot error) =>
        new TextInputView(text, prompt, saves, input, keys, error);

    /// <summary>Drawn as console text in the window, like the save prompt.</summary>
    public IView ReplayOverlay(Func<GameSession> session, Func<IReadOnlyList<QuestInfo>> quests, Func<ReplayPosition> position, IReadOnlyList<KeyHint> keys, MessageSlot error) =>
        new CurrentView(() => new GuiMapView(session(), quests, keys, sprites, () => ReplayText.Lines(position(), error)));

    public IView StepPrompt(Func<ReplayPosition> position, TextInput input, IReadOnlyList<KeyHint> keys, MessageSlot error) =>
        new StepPromptView(text, position, input, keys, error);

    public IView DeveloperPrompt(GameSession session, IReadOnlyList<string> usages, TextInput input, IReadOnlyList<KeyHint> keys, MessageSlot error) =>
        new DeveloperPromptView(text, session, usages, input, keys, error);
}
