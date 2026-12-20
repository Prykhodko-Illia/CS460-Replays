using DungeonGame.Messages;
using DungeonMapStarter;

namespace DungeonGame.Game;

/// <summary>
/// Something the game gives the player outside an action, such as a quest reward. Given through
/// <see cref="GameHandler.Grant"/>, which applies it by the game rules. The kinds are the Model's own: only the
/// Model can apply one, so a quest (in the game or in a mod) chooses one of these and never changes the game
/// itself.
/// </summary>
public abstract record Reward
{
    /// <summary>Changes <paramref name="session"/>.</summary>
    /// <returns>What the player is told.</returns>
    internal abstract Message Apply(GameSession session);
}

/// <summary>An item of <paramref name="Kind"/> goes to the inventory (active only if its column was empty).</summary>
public sealed record ItemReward(ItemKind Kind) : Reward
{
    internal override Message Apply(GameSession session)
    {
        var item = Items.Create(Kind, session.Player.Position);
        session.Inventory.Add(item);
        return new ItemReceived(item.FullName);
    }
}

/// <summary>The player's maximum health rises by <paramref name="Amount"/>; health itself stays (team decision).</summary>
public sealed record MaxHealthReward(int Amount) : Reward
{
    public int Amount { get; } = Amount > 0 ? Amount : throw new ArgumentOutOfRangeException(nameof(Amount));

    internal override Message Apply(GameSession session)
    {
        session.Player.IncreaseMaxHealth(Amount);
        return new MaxHealthRaised(Amount, session.Player.MaxHealth);
    }
}

/// <summary>The next turn starts with <paramref name="Amount"/> more AP.</summary>
public sealed record ActionPointsReward(int Amount) : Reward
{
    public int Amount { get; } = Amount > 0 ? Amount : throw new ArgumentOutOfRangeException(nameof(Amount));

    internal override Message Apply(GameSession session)
    {
        session.Turns.AddNextTurnActionPoints(Amount);
        return new ActionPointsGranted(Amount);
    }
}
