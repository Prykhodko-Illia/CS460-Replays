using DungeonGame.Game.Behaviors;

namespace DungeonGame.Game.Objects;

/// <summary>
/// What every enemy of one kind has in common: stats from the README's enemy table and its
/// <see cref="Behavior"/>. Received multipliers scale incoming damage (0.5 half, 1 full, 2 double).
/// <see cref="StartsHidden"/>: a new enemy of this kind is hidden (a mimic).
/// </summary>
public sealed record EnemyType(
    string Name,
    char Symbol,
    int MaxHealth,
    int Attack,
    bool CanFly,
    double PhysicalReceived,
    double MagicalReceived,
    IEnemyBehavior Behavior,
    bool StartsHidden = false)
{
    // Declared first: static fields are initialised in order, and the types below use it.
    private static readonly WalkBehavior Walk = new();

    public static readonly EnemyType Goblin = new("Goblin", 'g', MaxHealth: 20, Attack: 5, CanFly: false, PhysicalReceived: 1, MagicalReceived: 1, Behavior: Walk);
    public static readonly EnemyType Bat = new("Bat", 'b', MaxHealth: 10, Attack: 3, CanFly: true, PhysicalReceived: 1, MagicalReceived: 1, Behavior: Walk);
    public static readonly EnemyType Golem = new("Golem", 'G', MaxHealth: 30, Attack: 10, CanFly: false, PhysicalReceived: 0.5, MagicalReceived: 0.5, Behavior: Walk);
    public static readonly EnemyType Wisp = new("Wisp", 'w', MaxHealth: 20, Attack: 5, CanFly: true, PhysicalReceived: 2, MagicalReceived: 0.5, Behavior: Walk);

    public static readonly EnemyType SkeletonArcher = new("Skeleton archer", 'a', MaxHealth: 15, Attack: 4, CanFly: false, PhysicalReceived: 0.5, MagicalReceived: 1, Behavior: new ArcherBehavior(Walk));
    public static readonly EnemyType Slime = new("Slime", 'S', MaxHealth: 24, Attack: 3, CanFly: false, PhysicalReceived: 1, MagicalReceived: 2, Behavior: new SlimeBehavior(Walk));
    public static readonly EnemyType SmallSlime = new("Small slime", 'o', MaxHealth: 8, Attack: 2, CanFly: false, PhysicalReceived: 1, MagicalReceived: 2, Behavior: Walk);
    public static readonly EnemyType Mimic = new("Mimic", 'M', MaxHealth: 25, Attack: 8, CanFly: false, PhysicalReceived: 1, MagicalReceived: 1, Behavior: new MimicBehavior(), StartsHidden: true);

    public static IReadOnlyList<EnemyType> All { get; } = [Goblin, Bat, Golem, Wisp, SkeletonArcher, Slime, SmallSlime, Mimic];
}
