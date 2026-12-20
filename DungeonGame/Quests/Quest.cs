using DungeonGame.Game;
using DungeonGame.Game.Events;

namespace DungeonGame.Quests;

/// <summary>
/// One quest. Like an achievement, adding one means writing a class that derives from this one (found and
/// created by <see cref="Core.ClassFactory{T}"/>; a constructor may ask for game services), and it reacts to
/// the game's events, which it subscribes to in <see cref="Subscribe"/>. Unlike an achievement, everything about
/// it belongs to the game: whether the game offers it, its progress (<see cref="Count"/> / <see cref="Ids"/>),
/// whether it is completed or failed, and its reward. All of that is in the game's <see cref="QuestBook"/> and
/// is saved and loaded with it. A quest calls <see cref="Complete"/> when its goal is reached (the reward is
/// given at once) and <see cref="Fail"/> when it cannot be reached any more; it is also failed as soon as
/// <see cref="IsImpossible"/> holds after an action, and not offered in a game where it holds from the start.
/// </summary>
public abstract class Quest
{
    private QuestTracker? tracker;

    /// <summary>The name shown to the player; also the key in saves, so it must not change.</summary>
    public abstract string Name { get; }

    /// <summary>What the player has to do.</summary>
    public abstract string Goal { get; }

    /// <summary>What the player gets on completing it; one of the Model's <see cref="DungeonGame.Game.Reward"/> kinds.</summary>
    public abstract Reward Reward { get; }

    /// <summary>How far the game being played has got, e.g. <c>2/3 enemies defeated</c>.</summary>
    protected abstract string Progress { get; }

    /// <summary>Whether the goal can no longer be reached in the game being played. Never, by default.</summary>
    protected virtual bool IsImpossible => false;

    /// <summary>Called once at start-up: subscribe to the events this quest watches.</summary>
    protected abstract void Subscribe(QuestEvents events);

    /// <summary>The game being played.</summary>
    protected GameSession Game => Tracker.Session ?? throw new InvalidOperationException("No game is being played.");

    private QuestTracker Tracker => tracker ?? throw new InvalidOperationException($"{Name} is not connected.");

    /// <summary>A counter of this quest in the current game.</summary>
    protected int Count(string key) => Game.Quests.Progress.Count(Key(key));

    protected void SetCount(string key, int value) => Game.Quests.Progress.SetCount(Key(key), value);

    /// <returns>The new value.</returns>
    protected int Increment(string key)
    {
        var value = Count(key) + 1;
        SetCount(key, value);
        return value;
    }

    /// <summary>A set of enemy ids of this quest in the current game, to change.</summary>
    protected ISet<int> Ids(string key) => Game.Quests.Progress.Ids(Key(key));

    /// <summary>The same set, only to read (e.g. in <see cref="Progress"/>): reading never adds it to the game.</summary>
    protected IReadOnlySet<int> ReadIds(string key) => Game.Quests.Progress.ReadIds(Key(key));

    /// <summary>The goal is reached: the quest is completed and its reward given at once (once).</summary>
    protected void Complete() => Tracker.End(this, QuestStatus.Completed);

    /// <summary>The goal can no longer be reached: the quest fails (once).</summary>
    protected void Fail() => Tracker.End(this, QuestStatus.Failed);

    internal string CurrentProgress() => Progress;

    internal bool CannotBeDone() => IsImpossible;

    internal void Connect(QuestTracker owner, GameEvents events)
    {
        tracker = owner;
        Subscribe(new QuestEvents(events, () => owner.IsActive(this)));
    }

    private string Key(string key) => $"{Name}/{key}";
}
