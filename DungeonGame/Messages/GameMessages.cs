namespace DungeonGame.Messages;

// Messages the Model writes into the game's log (GameSession.Messages). They are saved with the game.

/// <param name="Difficulty">The difficulty's name; none in saves written before difficulties.</param>
public sealed record GameStarted(int Seed, string? Difficulty = null) : Message;

public sealed record GameLoaded(string Name) : Message;

public sealed record NoActionPoints : Message;

public sealed record WayBlocked : Message;

/// <summary>What the player attacked with.</summary>
public enum PlayerAttack
{
    Sword,
    Bolt,
    Scroll,
}

public sealed record NoTarget(PlayerAttack With) : Message;

/// <summary>An item the player uses up from the inventory.</summary>
public enum Usable
{
    Potion,
    Scroll,
    Bomb,
}

public sealed record NothingToUse(Usable Item) : Message;

/// <param name="ScrollName">The scroll's name when <paramref name="With"/> is <see cref="PlayerAttack.Scroll"/>.</param>
public sealed record EnemyHit(PlayerAttack With, string? ScrollName, string Target, int Damage, int Health, int MaxHealth, bool Defeated)
    : Message;

public sealed record MimicRevealed : Message;

public sealed record SlimeSplit(string Name, int Count) : Message;

public enum EnemyStepKind
{
    Move,
    Hit,
    Shoot,
}

/// <summary>One AP of an enemy's turn; <paramref name="Damage"/> is the damage the player took, if any.</summary>
public sealed record EnemyStep(EnemyStepKind Kind, int Damage = 0);

/// <summary>An enemy's whole turn.</summary>
/// <param name="PlayerHealth">The player's health after the turn, or <c>null</c> if it did not change.</param>
public sealed record EnemyActed(string Name, IReadOnlyList<EnemyStep> Steps, int? PlayerHealth, int PlayerMaxHealth) : Message;

public sealed record EnemyFrozen(string Name) : Message;

public sealed record PickedUp(IReadOnlyList<string> Items) : Message;

public sealed record NothingToPickUp : Message;

public sealed record HealthFull : Message;

public sealed record PotionDrunk(string Potion, int Healed, int Health, int MaxHealth) : Message;

public sealed record BombHit(string Target, int Damage, int Health, int MaxHealth, bool Defeated);

/// <param name="Hits">Empty when no enemy was around.</param>
public sealed record BombExploded(IReadOnlyList<BombHit> Hits) : Message;

public sealed record Waited : Message;

public enum EquipSlot
{
    Sword,
    Shield,
}

public sealed record CannotDropEquipped(EquipSlot Slot) : Message;

public sealed record Dropped(string Item) : Message;

public sealed record AlreadyEquipped(string Item) : Message;

public sealed record Equipped(string Item) : Message;

public sealed record AlreadyActive(string Item) : Message;

public sealed record MadeActive(string Item) : Message;

/// <summary>An achievement was unlocked in this game; written by the achievements, after the action.</summary>
public sealed record AchievementUnlocked(string Name) : Message;

// Rewards (GameHandler.Grant) and quests.

public sealed record ItemReceived(string Item) : Message;

public sealed record MaxHealthRaised(int Amount, int MaxHealth) : Message;

/// <summary>The next turn starts with <paramref name="Amount"/> more AP.</summary>
public sealed record ActionPointsGranted(int Amount) : Message;

public sealed record QuestCompleted(string Name) : Message;

public sealed record QuestFailed(string Name) : Message;

// Developer commands (--dev).

/// <param name="Name">The enemy's name as the player sees it (a hidden mimic is a chest).</param>
public sealed record EnemySpawned(string Name, int X, int Y) : Message;

public sealed record SpawnBlocked(int X, int Y) : Message;

public sealed record HealthRestored(int Health, int MaxHealth) : Message;

public sealed record MimicsRevealed(int Count) : Message;

public sealed record Teleported(int X, int Y) : Message;

public sealed record TeleportBlocked(int X, int Y) : Message;
