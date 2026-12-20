namespace DungeonGame.Game;

/// <summary>
/// Counters and sets of enemy ids, by key: how far a game has got towards each achievement
/// (<see cref="GameSession.Achievements"/>) or quest (<see cref="QuestBook.Progress"/>). Plain data that the
/// rules never read: achievements and quests live outside the Model and keep their per-game state here only so
/// that it is saved and loaded with the game. Each of them prefixes its keys with its own name.
/// </summary>
public sealed class Progress
{
    private readonly SortedDictionary<string, int> counters = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, SortedSet<int>> idSets = new(StringComparer.Ordinal);

    private static readonly IReadOnlySet<int> Empty = new SortedSet<int>();

    public IReadOnlyDictionary<string, int> Counters => counters;

    public IReadOnlyDictionary<string, SortedSet<int>> IdSets => idSets;

    /// <summary>The counter <paramref name="key"/>; 0 if it was never set.</summary>
    public int Count(string key) => counters.GetValueOrDefault(key);

    public void SetCount(string key, int value) => counters[key] = value;

    /// <summary>The set of enemy ids <paramref name="key"/>, created empty on first use.</summary>
    public ISet<int> Ids(string key)
    {
        if (!idSets.TryGetValue(key, out var set))
            idSets[key] = set = new SortedSet<int>();
        return set;
    }

    /// <summary>The set of enemy ids <paramref name="key"/> to read: empty, and not created, if it was never used.</summary>
    public IReadOnlySet<int> ReadIds(string key) => idSets.TryGetValue(key, out var set) ? set : Empty;

    /// <summary>Whether the set <paramref name="key"/> was ever created (it may be empty).</summary>
    public bool HasIds(string key) => idSets.ContainsKey(key);

    /// <summary>Replaces everything with a saved state.</summary>
    public void Restore(IReadOnlyDictionary<string, int> savedCounters, IReadOnlyDictionary<string, IReadOnlyList<int>> savedIds)
    {
        counters.Clear();
        idSets.Clear();
        foreach (var (key, value) in savedCounters)
            counters[key] = value;
        foreach (var (key, values) in savedIds)
            idSets[key] = new SortedSet<int>(values);
    }
}
