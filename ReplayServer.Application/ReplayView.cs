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

/// <summary>One fork of a replay, as the list of forks shows it.</summary>
public sealed record ForkView(string Id, int ForkAt, int LastSeq, bool Completed)
{
    public static ForkView Of(Replay fork) => new(fork.Id, fork.Metadata.ForkAt ?? 0, fork.LastSeq, fork.Completion is not null);
}
