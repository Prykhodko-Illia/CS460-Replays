namespace DungeonGame.Messages;

/// <summary>
/// The last few messages, newest first. A new message goes on top; when the log is full, the oldest one
/// disappears. It stores <see cref="Message"/> records, not text: a view turns them into words when it draws.
/// </summary>
public sealed class MessageLog(int capacity)
{
    private readonly List<Message> lines = new();

    public int Capacity { get; } = capacity > 0 ? capacity : throw new ArgumentOutOfRangeException(nameof(capacity));

    /// <summary>Newest first.</summary>
    public IReadOnlyList<Message> Lines => lines;

    public void Add(Message message)
    {
        ArgumentNullException.ThrowIfNull(message);
        lines.Insert(0, message);
        if (lines.Count > Capacity)
            lines.RemoveAt(lines.Count - 1);
    }

    public void Clear() => lines.Clear();
}
