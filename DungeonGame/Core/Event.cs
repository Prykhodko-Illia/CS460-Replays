namespace DungeonGame.Core;

/// <summary>
/// Base type for everything passed through <see cref="IApplication.RaiseEvent"/>,
/// e.g. input from the keyboard (<see cref="KeyEvent"/>).
/// </summary>
public abstract class Event
{
    public abstract EventType GetEventType();

    /// <summary>Set by a layer that consumed the event; stops propagation to lower layers.</summary>
    public bool IsHandled { get; set; }
}
