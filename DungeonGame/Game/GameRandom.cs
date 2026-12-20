namespace DungeonGame.Game;

/// <summary>
/// The game's own random numbers (SplitMix64). Seeded from the game's seed, so the same seed gives the same
/// numbers; its <see cref="State"/> is saved with the game, so a loaded game continues the sequence where it
/// stopped. Every random choice in the rules must come from here, never from <see cref="System.Random"/>:
/// otherwise the same game played with a save and load in between, or replayed, would go differently.
/// (The terrain has its own generator inside <c>DungeonMapStarter</c>, also seeded by the game's seed.)
/// </summary>
public sealed class GameRandom
{
    private GameRandom(ulong state) => State = state;

    /// <summary>A new sequence for the game with <paramref name="seed"/>.</summary>
    public GameRandom(int seed) : this(unchecked((ulong)(long)seed)) { }

    /// <summary>Where the sequence is; saving and restoring it continues the same sequence.</summary>
    public ulong State { get; private set; }

    /// <summary>The sequence at a saved <see cref="State"/>.</summary>
    public static GameRandom Restore(ulong state) => new(state);

    /// <summary>A number from 0 up to, not including, <paramref name="maxExclusive"/>.</summary>
    public int Next(int maxExclusive)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxExclusive);
        return (int)(NextUInt64() % (ulong)maxExclusive);
    }

    /// <summary>A number from <paramref name="minInclusive"/> up to, not including, <paramref name="maxExclusive"/>.</summary>
    public int Next(int minInclusive, int maxExclusive)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(minInclusive, maxExclusive);
        return minInclusive + Next(maxExclusive - minInclusive);
    }

    /// <summary>One of <paramref name="items"/>.</summary>
    public T Pick<T>(IReadOnlyList<T> items)
    {
        ArgumentOutOfRangeException.ThrowIfZero(items.Count);
        return items[Next(items.Count)];
    }

    /// <summary><paramref name="count"/> different items of <paramref name="items"/>, in random order.</summary>
    public IReadOnlyList<T> PickDistinct<T>(IReadOnlyList<T> items, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, items.Count);
        var pool = items.ToList();
        for (var i = 0; i < count; i++) // Fisher–Yates, stopped after count picks
        {
            var j = Next(i, pool.Count);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }
        return pool.GetRange(0, count);
    }

    private ulong NextUInt64()
    {
        unchecked
        {
            var z = State += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }
}
