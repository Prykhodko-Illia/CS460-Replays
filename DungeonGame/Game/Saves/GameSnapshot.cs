using System.Text.Json.Serialization;
using DungeonGame.Game.Commands;
using DungeonGame.Messages;
using DungeonMapStarter;

namespace DungeonGame.Game.Saves;

/// <summary>
/// Everything a saved game needs, as plain data: the seed (the terrain is regenerated from it),
/// every object on the map in map order, the inventory, the turn and the messages.
/// Written to and read from a file by <see cref="GameSerializer"/>.
/// </summary>
/// <param name="MapObjects">In map order (it decides which item of a stack is on top); exactly one player.</param>
/// <param name="Messages">Version 1 only: the messages as text, newest first. Version 2 writes <paramref name="Log"/>.</param>
/// <param name="Log">Version 2: the messages as <see cref="Message"/> records, newest first, as in <see cref="MessageLog.Lines"/>.</param>
/// <param name="RandomState">Where the game's random sequence was (<see cref="GameRandom.State"/>). Saves written
/// before it existed have none: nothing had drawn from the sequence then, so it starts from the seed.</param>
/// <param name="LastEnemyId">The enemy id counter (<see cref="Map.LastEnemyId"/>); 0 in saves without ids.</param>
/// <param name="Achievements">The game's <see cref="Progress"/>; none in older saves (no progress).</param>
/// <param name="BonusActionPoints">Extra AP of the saved turn (<see cref="TurnManager.BonusActionPoints"/>); 0 in older saves.</param>
/// <param name="NextTurnBonusActionPoints">Extra AP waiting for the next turn; 0 in older saves.</param>
/// <param name="GameId">The game's <see cref="GameSession.Id"/>; older saves have none and get a new one on load.</param>
/// <param name="Scorecard">The game's <see cref="Game.Scorecard"/> counts; none in older saves (counted from the load on).</param>
/// <param name="Quests">The game's <see cref="QuestBook"/>; none in older saves: such a game has no quests.</param>
/// <param name="Commands">The game's <see cref="GameRecording"/>; none in older saves: such a game cannot be replayed.</param>
/// <param name="Difficulty">The game's <see cref="Game.Difficulty.Name"/>; none in older saves: Normal.</param>
/// <param name="DeveloperGame">Whether a developer command was used (<see cref="GameSession.IsDeveloperGame"/>); <c>false</c> in older saves.</param>
public sealed record GameSnapshot(
    int Version,
    int Seed,
    int TurnNumber,
    int ActionPoints,
    IReadOnlyList<ObjectSnapshot> MapObjects,
    InventorySnapshot Inventory,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<string>? Messages,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<Message>? Log = null,
    ulong? RandomState = null,
    int LastEnemyId = 0,
    AchievementsSnapshot? Achievements = null,
    int BonusActionPoints = 0,
    int NextTurnBonusActionPoints = 0,
    QuestsSnapshot? Quests = null,
    string? GameId = null,
    IReadOnlyDictionary<string, int>? Scorecard = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<GameCommand>? Commands = null,
    bool DeveloperGame = false,
    string? Difficulty = null)
{
    /// <summary>Bumped when the format changes. Version 2 stores message records instead of text.</summary>
    public const int CurrentVersion = 2;

    /// <summary>Saves of Assignment 1 and of the checkpoint: messages as text. Still loaded.</summary>
    public const int TextMessagesVersion = 1;
}

/// <summary>One object on the map. The <c>kind</c> field in the file says which one.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(PlayerSnapshot), "player")]
[JsonDerivedType(typeof(EnemySnapshot), "enemy")]
[JsonDerivedType(typeof(WeaponSnapshot), "weapon")]
[JsonDerivedType(typeof(PotionSnapshot), "potion")]
[JsonDerivedType(typeof(ScrollSnapshot), "scroll")]
[JsonDerivedType(typeof(BombSnapshot), "bomb")]
[JsonDerivedType(typeof(ShieldSnapshot), "shield")]
public abstract record ObjectSnapshot(Position Position);

/// <param name="MaxHealth">Saved since quest rewards can raise it; 0 in older saves: the player's starting maximum.</param>
public sealed record PlayerSnapshot(Position Position, int Health, Direction Facing, int MaxHealth = 0) : ObjectSnapshot(Position);

/// <param name="Type">The <see cref="Objects.EnemyType.Name"/>; the stats come from it.</param>
/// <param name="Hidden">Default <c>false</c>: saves from before mimics existed still load.</param>
/// <param name="Frozen">Default <c>false</c>, as <paramref name="Hidden"/>.</param>
/// <param name="Id">The enemy's id; 0 in saves written before ids existed, and then a new one is given on load.</param>
public sealed record EnemySnapshot(Position Position, string Type, int Health, Direction Facing, bool Hidden = false, bool Frozen = false, int Id = 0)
    : ObjectSnapshot(Position);

public sealed record WeaponSnapshot(Position Position, string Name, int Attack) : ObjectSnapshot(Position);

public sealed record PotionSnapshot(Position Position, string Name, int HealAmount) : ObjectSnapshot(Position);

/// <param name="Freezes">A frost scroll. Default <c>false</c>: saves from before frost scrolls existed still load.</param>
public sealed record ScrollSnapshot(Position Position, string Name, int Damage, bool Freezes = false) : ObjectSnapshot(Position);

public sealed record BombSnapshot(Position Position, string Name, int Damage) : ObjectSnapshot(Position);

public sealed record ShieldSnapshot(Position Position, string Name, int Reduction) : ObjectSnapshot(Position);

/// <summary>
/// The columns in their order; the active item of each as an index, <c>null</c> if the column is empty (or, for
/// shields, none is equipped). Shields and bombs default to none: saves from before them still load.
/// </summary>
public sealed record InventorySnapshot(
    IReadOnlyList<WeaponSnapshot> Weapons,
    int? ActiveWeapon,
    IReadOnlyList<PotionSnapshot> Potions,
    int? ActivePotion,
    IReadOnlyList<ScrollSnapshot> Scrolls,
    int? ActiveScroll,
    IReadOnlyList<ShieldSnapshot>? Shields = null,
    int? ActiveShield = null,
    IReadOnlyList<BombSnapshot>? Bombs = null,
    int? ActiveBomb = null);

/// <summary>A game's <see cref="Progress"/>: counters and enemy-id sets by key.</summary>
public sealed record AchievementsSnapshot(
    IReadOnlyDictionary<string, int> Counters,
    IReadOnlyDictionary<string, IReadOnlyList<int>> Ids);

/// <summary>A game's <see cref="QuestBook"/>: the offered quests in order, and their progress.</summary>
public sealed record QuestsSnapshot(
    IReadOnlyList<QuestSnapshot> Offered,
    IReadOnlyDictionary<string, int> Counters,
    IReadOnlyDictionary<string, IReadOnlyList<int>> Ids);

public sealed record QuestSnapshot(string Name, QuestStatus Status);
