namespace DungeonGame.Game.Events;

/// <summary>
/// The Model's event bus: the Model publishes what happened in the game, anyone outside the rules subscribes
/// (the navigation now; achievements, quests, the log, analytics later). One bus for the whole application,
/// created in the composition root, where every subscription is made; every game publishes on it, and
/// <see cref="GameCreated"/> / <see cref="GameRestored"/> say which game is the current one.
/// The Model never subscribes to itself: rules call each other directly, so their order never depends on
/// who listens. Delivery is synchronous, in subscription order, before <see cref="Publish"/> returns.
/// Restoring a save publishes no gameplay events, only <see cref="GameRestored"/> at the end.
/// </summary>
public sealed class GameEvents
{
    private readonly List<Subscription> subscriptions = new();

    /// <summary>
    /// Calls <paramref name="handler"/> for every published <typeparamref name="TEvent"/>, including
    /// subtypes (<c>Subscribe&lt;GameEvent&gt;</c> receives everything). Dispose the result to stop.
    /// </summary>
    public IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : GameEvent
    {
        ArgumentNullException.ThrowIfNull(handler);
        var subscription = new Subscription(this, typeof(TEvent), e => handler((TEvent)e));
        subscriptions.Add(subscription);
        return subscription;
    }

    public void Publish(GameEvent e)
    {
        ArgumentNullException.ThrowIfNull(e);
        // A copy: a handler may subscribe or unsubscribe while the event is delivered.
        foreach (var subscription in subscriptions.ToArray())
            if (subscription.EventType.IsInstanceOfType(e))
                subscription.Deliver(e);
    }

    private sealed class Subscription(GameEvents bus, Type eventType, Action<GameEvent> deliver) : IDisposable
    {
        public Type EventType { get; } = eventType;

        public void Deliver(GameEvent e) => deliver(e);

        public void Dispose() => bus.subscriptions.Remove(this);
    }
}
