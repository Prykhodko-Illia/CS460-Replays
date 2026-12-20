using DungeonGame.Game;
using DungeonGame.Game.Events;
using DungeonGame.Messages;

namespace DungeonGame.Quests;

/// <summary>A quest of the game being played, as the quest screen and panel show it.</summary>
public sealed record QuestInfo(string Name, string Goal, string Progress, Reward Reward, QuestStatus Status);

/// <summary>Published when a new game has been offered its quests (for the log and analytics).</summary>
public sealed record QuestsOffered(IReadOnlyList<string> Names) : GameEvent;

/// <summary>Published once a completed or failed quest has been announced (for the log and analytics).</summary>
public sealed record QuestEnded(string Name, QuestStatus Outcome) : GameEvent;

/// <summary>
/// Connects the quests to the game being played. A new game (<see cref="GameCreated"/>) is offered
/// <see cref="QuestsPerGame"/> different quests, drawn with the game's own <see cref="GameRandom"/> from those
/// that can be done in it, so the same seed offers the same quests (and a replay does too); a loaded game
/// (<see cref="GameRestored"/>) keeps the quests it was saved with. A quest that ends is recorded in the game at
/// once and, if completed, its reward is given at once; after every action (<see cref="ActionFinished"/>) the
/// quests that became impossible fail, and what ended is announced in the game's log after the action's own
/// messages.
/// </summary>
public sealed class QuestTracker(IReadOnlyList<Quest> quests)
{
    public const int QuestsPerGame = 3;

    private readonly List<Message> unannounced = new();
    private readonly List<QuestEnded> unpublished = new();

    /// <summary>The game being played; <c>null</c> before the first game.</summary>
    public GameSession? Session { get; private set; }

    /// <summary>The quests of the game being played, in the order they were offered. A quest of a loaded game that this application does not know (e.g. from a mod that is gone) is left out.</summary>
    public IReadOnlyList<QuestInfo> Statuses()
    {
        if (Session is not { } session)
            return [];
        return session.Quests.Offered
            .Select(name => quests.FirstOrDefault(quest => quest.Name == name))
            .OfType<Quest>()
            .Select(quest => new QuestInfo(quest.Name, quest.Goal, quest.CurrentProgress(), quest.Reward, session.Quests.StatusOf(quest.Name)!.Value))
            .ToList();
    }

    /// <summary>Subscribes the tracker and every quest to <paramref name="events"/>. Called once.</summary>
    public void Subscribe(GameEvents events)
    {
        events.Subscribe<GameCreated>(e =>
        {
            Follow(e.Session);
            Offer(e.Session, events);
        });
        events.Subscribe<GameRestored>(e => Follow(e.Session));
        foreach (var quest in quests)
            quest.Connect(this, events);
        // After the quests' own subscriptions, so a quest may still end on ActionFinished.
        events.Subscribe<ActionFinished>(_ =>
        {
            FailImpossible();
            Announce(events);
        });
    }

    internal bool IsActive(Quest quest) => Session is { } session && session.Quests.IsActive(quest.Name);

    internal void End(Quest quest, QuestStatus outcome)
    {
        if (Session is not { } session || !session.Quests.End(quest.Name, outcome))
            return;
        if (outcome == QuestStatus.Completed)
        {
            unannounced.Add(new QuestCompleted(quest.Name));
            unannounced.Add(session.Handler.Grant(quest.Reward));
        }
        else
        {
            unannounced.Add(new QuestFailed(quest.Name));
        }
        unpublished.Add(new QuestEnded(quest.Name, outcome));
    }

    private void Follow(GameSession session)
    {
        Session = session;
        unannounced.Clear();
        unpublished.Clear();
    }

    private void Offer(GameSession session, GameEvents events)
    {
        var possible = quests.Where(quest => !quest.CannotBeDone()).ToList();
        foreach (var quest in session.Random.PickDistinct(possible, Math.Min(QuestsPerGame, possible.Count)))
            session.Quests.Offer(quest.Name);
        events.Publish(new QuestsOffered(session.Quests.Offered.ToList()));
    }

    private void FailImpossible()
    {
        foreach (var quest in quests.Where(IsActive).Where(quest => quest.CannotBeDone()).ToList())
            End(quest, QuestStatus.Failed);
    }

    private void Announce(GameEvents events)
    {
        if (Session is not { } session)
            return;
        foreach (var message in unannounced)
            session.Messages.Add(message);
        unannounced.Clear();
        var ended = unpublished.ToList();
        unpublished.Clear();
        foreach (var e in ended)
            events.Publish(e);
    }
}
