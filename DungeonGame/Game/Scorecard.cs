namespace DungeonGame.Game;

/// <summary>
/// The statistics of one game: named counts (enemies defeated, damage taken, potions drunk...). Plain data,
/// saved and loaded with the game; the rules never read it. It is kept up to date from the game's events by
/// <c>Statistics.ScorecardKeeper</c>, outside the Model, which also names the counts.
/// </summary>
public sealed class Scorecard
{
    private readonly SortedDictionary<string, int> counts = new(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, int> Counts => counts;

    /// <summary>The count <paramref name="name"/>; 0 if nothing was counted.</summary>
    public int Count(string name) => counts.GetValueOrDefault(name);

    public void Add(string name, int amount = 1)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        counts[name] = Count(name) + amount;
    }

    /// <summary>Replaces everything with a saved state.</summary>
    public void Restore(IReadOnlyDictionary<string, int> saved)
    {
        counts.Clear();
        foreach (var (name, value) in saved)
            counts[name] = value;
    }
}
