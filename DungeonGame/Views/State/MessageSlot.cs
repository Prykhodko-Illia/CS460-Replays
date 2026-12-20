using DungeonGame.Messages;

namespace DungeonGame.Views.State;

/// <summary>
/// One message a screen shows about its own input, e.g. "Unknown key" on the help screen or a refused
/// save name on the save prompt. The screen's controller sets and clears it; its view reads it.
/// </summary>
public sealed class MessageSlot
{
    public Message? Current { get; private set; }

    public void Set(Message? message) => Current = message;

    public void Clear() => Current = null;
}
