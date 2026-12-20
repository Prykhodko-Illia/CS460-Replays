namespace DungeonGame.Core;

/// <summary>
/// Routes one event to a handler only if the event is of the requested type.
/// Typical use inside <see cref="ILayer.OnEvent"/>:
/// <code>
/// var dispatcher = new EventDispatcher(e);
/// dispatcher.Dispatch&lt;CommandEvent&gt;(OnCommand);
/// </code>
/// </summary>
public sealed class EventDispatcher
{
    private readonly Event e;

    public EventDispatcher(Event e)
    {
        ArgumentNullException.ThrowIfNull(e);
        this.e = e;
    }

    /// <summary>
    /// Calls <paramref name="handler"/> if the event is a <typeparamref name="TEvent"/>.
    /// The handler returns whether it handled the event; that is OR-ed into
    /// <see cref="Event.IsHandled"/>, so an earlier "handled" is never undone.
    /// </summary>
    /// <returns><c>true</c> if the event matched <typeparamref name="TEvent"/> and the handler ran.</returns>
    public bool Dispatch<TEvent>(Func<TEvent, bool> handler) where TEvent : Event
    {
        ArgumentNullException.ThrowIfNull(handler);
        if (e is not TEvent typed)
            return false;

        e.IsHandled |= handler(typed);
        return true;
    }
}
