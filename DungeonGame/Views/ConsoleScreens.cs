using DungeonGame.Achievements;
using DungeonGame.Core;
using DungeonGame.Game;
using DungeonGame.Messages;
using DungeonGame.Quests;
using DungeonGame.Views.State;
using DungeonGame.Replays;

namespace DungeonGame.Views;

/// <summary>The console interface: every screen is text written to <paramref name="screen"/>.</summary>
public sealed class ConsoleScreens(ITextScreen screen) : IScreens
{
    public IView MainMenu(MessageLog messages, IReadOnlyList<KeyHint> keys) => new MainMenuView(screen, messages, keys);

    /// <summary>The console shows quests on their own screen (J), not on the map.</summary>
    public IView Map(GameSession session, Func<IReadOnlyList<QuestInfo>> quests, IReadOnlyList<KeyHint> keys) =>
        new MapView(screen, session, keys);

    public IView Inventory(GameSession session, InventoryCursor cursor, IReadOnlyList<KeyHint> keys) =>
        new InventoryView(screen, session, cursor, keys);

    public IView Help(string screenName, IReadOnlyList<KeyHint> screenKeys, IReadOnlyList<KeyHint> keys, MessageSlot error) =>
        new HelpView(screen, screenName, screenKeys, keys, error);

    public IView GameOver(GameSession session, IReadOnlyList<KeyHint> keys, MessageSlot error) =>
        new GameOverView(screen, session, keys, error);

    public IView Achievements(Func<IReadOnlyList<AchievementStatus>> achievements, IReadOnlyList<KeyHint> keys) =>
        new AchievementsView(screen, achievements, keys);

    public IView Quests(Func<IReadOnlyList<QuestInfo>> quests, IReadOnlyList<KeyHint> keys) =>
        new QuestsView(screen, quests, keys);

    public IView Difficulty(IReadOnlyList<Difficulty> difficulties, IReadOnlyList<KeyHint> keys, MessageSlot error) =>
        new DifficultyView(screen, difficulties, keys, error);

    public IView TextInput(string prompt, Func<SaveListing> saves, TextInput input, IReadOnlyList<KeyHint> keys, MessageSlot error) =>
        new TextInputView(screen, prompt, saves, input, keys, error);

    public IView ReplayOverlay(Func<GameSession> session, Func<IReadOnlyList<QuestInfo>> quests, Func<ReplayPosition> position, IReadOnlyList<KeyHint> keys, MessageSlot error) =>
        new CurrentView(() => new MapView(screen, session(), keys, () => ReplayText.Lines(position(), error)));

    public IView StepPrompt(Func<ReplayPosition> position, TextInput input, IReadOnlyList<KeyHint> keys, MessageSlot error) =>
        new StepPromptView(screen, position, input, keys, error);

    public IView DeveloperPrompt(GameSession session, IReadOnlyList<string> usages, TextInput input, IReadOnlyList<KeyHint> keys, MessageSlot error) =>
        new DeveloperPromptView(screen, session, usages, input, keys, error);
}
