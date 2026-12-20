namespace DungeonGame.Core;

/// <summary>
/// One key pressed on the keyboard. <see cref="Character"/> is the character it typed
/// (respects case and layout); it is a control character for keys like Enter or the arrows.
/// </summary>
public sealed class KeyEvent(Key key, char character) : Event
{
    public Key Key { get; } = key;

    public char Character { get; } = character;

    public override EventType GetEventType() => EventType.Key;
}
