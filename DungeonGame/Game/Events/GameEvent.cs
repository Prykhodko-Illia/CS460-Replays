using DungeonGame.Game.Objects;
using DungeonMapStarter;

namespace DungeonGame.Game.Events;

/// <summary>
/// Something that happened in the game, published on <see cref="GameEvents"/> right after it happened.
/// Events carry the objects involved and the values of the moment (damage, turn); they are facts, not
/// requests, and nothing in the rules waits for them.
/// </summary>
public abstract record GameEvent;

// Published by Generator and GameSerializer: which game is the current one. Not gameplay: a restored game
// must not count as anything happening in it (achievements ignore GameRestored).

/// <summary>A new game was generated; nothing has happened in it yet.</summary>
public sealed record GameCreated(GameSession Session) : GameEvent;

/// <summary>A saved game was loaded and is about to be played on.</summary>
public sealed record GameRestored(GameSession Session) : GameEvent;

// Published by GameHandler: the player's actions that happened (refused actions publish nothing).

public sealed record PlayerStepped(Position From, Position To) : GameEvent;

public sealed record ItemsCollected(IReadOnlyList<Item> Items) : GameEvent;

public sealed record PotionUsed(Potion Potion, int Healed) : GameEvent;

/// <summary>A scroll was read at <paramref name="Target"/>; its damage is a separate <see cref="EnemyDamaged"/>.</summary>
public sealed record ScrollUsed(Scroll Scroll, Enemy Target) : GameEvent;

/// <summary>A frost scroll froze <paramref name="Enemy"/>, which survived its damage: it skips its next turn.</summary>
public sealed record FreezeApplied(Enemy Enemy) : GameEvent;

/// <param name="Targets">The enemies around the player when it exploded; each hit is an <see cref="EnemyDamaged"/>.</param>
public sealed record BombUsed(Bomb Bomb, IReadOnlyList<Enemy> Targets) : GameEvent;

/// <summary>A sword or shield was equipped, or a potion, scroll or bomb made active.</summary>
public sealed record ItemActivated(Item Item) : GameEvent;

public sealed record ItemDropped(Item Item) : GameEvent;

public sealed record PlayerWaited : GameEvent;

/// <summary>A reward was given (<see cref="GameHandler.Grant"/>), e.g. for a quest; not a player action.</summary>
public sealed record RewardGranted(Reward Reward) : GameEvent;

/// <summary>
/// The player's action is completely over: its effects, the enemies' turn it may have ended and the end of the
/// game are all published before this. Published for refused actions too (<paramref name="Happened"/> false).
/// A listener that reacts to several events of one action (e.g. announces an achievement) can act here.
/// </summary>
public sealed record ActionFinished(bool Happened) : GameEvent;

// Published by Combat and the enemy behaviours.

public sealed record EnemyDamaged(Enemy Enemy, int Damage, DamageType Type) : GameEvent;

/// <param name="Type">The type of the damage that defeated it.</param>
/// <param name="AbovePit">Whether it was over a pit (a flyer) when defeated.</param>
public sealed record EnemyDefeated(Enemy Enemy, DamageType Type, bool AbovePit) : GameEvent;

/// <summary>How a hidden mimic was found out.</summary>
public enum Exposure
{
    /// <summary>The player hit it.</summary>
    Attacked,

    /// <summary>The player tried to pick it up.</summary>
    PickUpTried,

    /// <summary>The player stood next to it at the enemies' turn.</summary>
    PlayerAdjacent,
}

public sealed record MimicExposed(Enemy Mimic, Exposure By) : GameEvent;

/// <param name="Children">The small slimes it split into; empty if there was no free tile.</param>
public sealed record SlimeDivided(Enemy Slime, IReadOnlyList<Enemy> Children) : GameEvent;

public sealed record PlayerDamaged(Enemy Attacker, int Damage, DamageType Type) : GameEvent;

// Published by TurnManager and GameState.

/// <summary>The enemies have acted; <paramref name="Turn"/> is the turn that just ended.</summary>
public sealed record TurnEnded(int Turn) : GameEvent;

public sealed record TurnStarted(int Turn) : GameEvent;

/// <summary>Victory or defeat; published once, when the status leaves <see cref="GameStatus.Running"/>.</summary>
public sealed record GameEnded(GameStatus Result) : GameEvent;

/// <summary>A developer command was used: the game is now a developer game.</summary>
/// <param name="Name">The command as typed, e.g. <c>spawn</c>.</param>
public sealed record DeveloperCommandUsed(string Name) : GameEvent;
