using DungeonGame.Game.Replays;

namespace DungeonGame.Replays;

public enum ReplayOperation
{
    Create,
    Append,
    Complete,
}

/// <summary>
/// One operation waiting for the server, as one line of the queue (JSON Lines). <paramref name="Id"/> orders the
/// queue; <paramref name="LocalId"/> is the replay's local id. Only the field of its operation is set:
/// <paramref name="Metadata"/> for Create, <paramref name="Batch"/> for Append, <paramref name="Completion"/> for
/// Complete. <paramref name="Reason"/> is set only in the file of refused entries: why the server refused it.
/// </summary>
public sealed record ReplayQueueEntry(
    long Id,
    ReplayOperation Operation,
    string LocalId,
    ReplayMetadata? Metadata = null,
    CommandBatch? Batch = null,
    ReplayCompletion? Completion = null,
    string? Reason = null);
