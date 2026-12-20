namespace DungeonGame.Game;

public enum QuestStatus
{
    Active,
    Completed,
    Failed,
}

/// <summary>
/// The quests of one game: which ones it offers, in order, how each one stands, and their progress. Plain data,
/// saved and loaded with the game as a whole, so quests are always in step with the game they belong to. The
/// quests themselves live outside the Model and decide when one is completed or failed; the rules never read
/// this. A quest is completed or failed only once, and never comes back.
/// </summary>
public sealed class QuestBook
{
    private readonly List<string> offered = new();
    private readonly Dictionary<string, QuestStatus> statuses = new(StringComparer.Ordinal);

    /// <summary>The names of the offered quests, in the order they were offered.</summary>
    public IReadOnlyList<string> Offered => offered;

    /// <summary>Counters and enemy-id sets of the offered quests.</summary>
    public Progress Progress { get; } = new();

    /// <summary>The status of the quest <paramref name="name"/>; <c>null</c> if this game does not offer it.</summary>
    public QuestStatus? StatusOf(string name) => statuses.TryGetValue(name, out var status) ? status : null;

    public bool IsActive(string name) => StatusOf(name) == QuestStatus.Active;

    /// <summary>Offers the quest <paramref name="name"/> in this game, as active.</summary>
    /// <exception cref="InvalidOperationException">It is already offered.</exception>
    public void Offer(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (!statuses.TryAdd(name, QuestStatus.Active))
            throw new InvalidOperationException($"The quest '{name}' is already offered.");
        offered.Add(name);
    }

    /// <summary>Ends an active quest as <see cref="QuestStatus.Completed"/> or <see cref="QuestStatus.Failed"/>.</summary>
    /// <returns>Whether it was active; an ended or unknown quest stays as it is.</returns>
    public bool End(string name, QuestStatus outcome)
    {
        if (outcome == QuestStatus.Active)
            throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "A quest ends as completed or failed.");
        if (!IsActive(name))
            return false;
        statuses[name] = outcome;
        return true;
    }

    /// <summary>Replaces everything with a saved state.</summary>
    public void Restore(
        IEnumerable<(string Name, QuestStatus Status)> savedQuests,
        IReadOnlyDictionary<string, int> savedCounters,
        IReadOnlyDictionary<string, IReadOnlyList<int>> savedIds)
    {
        offered.Clear();
        statuses.Clear();
        foreach (var (name, status) in savedQuests)
        {
            Offer(name);
            statuses[name] = status;
        }
        Progress.Restore(savedCounters, savedIds);
    }
}
