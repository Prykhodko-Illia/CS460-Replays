using ReplayServer.Domain;

namespace ReplayServer.Application;

/// <summary>A whole replay as it is read: a copy, so it does not change when commands are appended later.</summary>
public sealed record ReplayView(
    string Id,
    ReplayMetadata Metadata,
    IReadOnlyList<ReplayCommand> Commands,
    int LastSeq,
    ReplayCompletion? Completion)
{
    public static ReplayView Of(Replay replay) =>
        new(replay.Id, replay.Metadata, replay.Commands.ToList(), replay.LastSeq, replay.Completion);
}
