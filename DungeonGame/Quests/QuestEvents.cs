using DungeonGame.Game.Events;

namespace DungeonGame.Quests;

/// <summary>
/// The game's events as one quest sees them: a handler runs only while that quest is active in the game being
/// played, so a quest this game does not offer, or one already completed or failed, counts nothing.
/// </summary>
public sealed class QuestEvents
{
    private readonly GameEvents events;
    private readonly Func<bool> isActive;

    internal QuestEvents(GameEvents events, Func<bool> isActive)
    {
        this.events = events;
        this.isActive = isActive;
    }

    /// <summary>Like <see cref="GameEvents.Subscribe{TEvent}"/>, for the time the quest is active.</summary>
    public IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : GameEvent
    {
        ArgumentNullException.ThrowIfNull(handler);
        return events.Subscribe<TEvent>(e =>
        {
            if (isActive())
                handler(e);
        });
    }
}
