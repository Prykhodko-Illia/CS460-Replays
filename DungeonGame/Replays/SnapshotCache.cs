using DungeonGame.Game.Saves;

namespace DungeonGame.Replays;

/// <summary>
/// The snapshots of one watched replay, in memory (Memento: <see cref="GameSerializer.Capture"/> makes them, the
/// navigator restores them). It keeps the state at step 0 and at every <see cref="Interval"/>-th step, never every
/// step, and the snapshots the replay file brought (<see cref="Preload"/>). A snapshot is the state without the list
/// of commands: the commands are the replay's.
/// </summary>
public sealed class SnapshotCache
{
    private readonly SortedDictionary<int, GameSnapshot> snapshots = new();

    /// <param name="interval">Every how many commands a snapshot is kept (<c>--snapshot-interval</c>).</param>
    public SnapshotCache(int interval)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(interval, 1);
        Interval = interval;
    }

    public int Interval { get; }

    public int Count => snapshots.Count;

    /// <summary>Whether a snapshot is kept at <paramref name="step"/>: step 0 and every <see cref="Interval"/>-th.</summary>
    public bool Keeps(int step) => step % Interval == 0;

    public bool Has(int step) => snapshots.ContainsKey(step);

    /// <summary>Keeps <paramref name="snapshot"/> as the state after <paramref name="step"/> commands, if that step is kept.</summary>
    public void Add(int step, GameSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (Keeps(step))
            snapshots[step] = snapshot with { Commands = null };
    }

    /// <summary>
    /// Keeps a ready snapshot from a replay file (R6) at <paramref name="step"/>, whatever the interval: the file may
    /// have been written with another one.
    /// </summary>
    public void Preload(int step, GameSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentOutOfRangeException.ThrowIfNegative(step);
        snapshots[step] = snapshot with { Commands = null };
    }

    /// <summary>The kept snapshot at the latest step not after <paramref name="step"/>.</summary>
    /// <exception cref="InvalidOperationException">There is none (step 0 was never added).</exception>
    public (int Step, GameSnapshot Snapshot) Nearest(int step)
    {
        var nearest = snapshots.Keys.Where(kept => kept <= step).DefaultIfEmpty(-1).Max();
        return nearest >= 0
            ? (nearest, snapshots[nearest])
            : throw new InvalidOperationException($"No snapshot at or before step {step}.");
    }
}
