namespace DungeonGame.Game.Replays;

/// <summary>Which replay: its own type, so it is never mixed up with a game id or any other string.</summary>
public sealed record ReplayId
{
    public ReplayId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value;
    }

    public string Value { get; }

    public override string ToString() => Value;
}
