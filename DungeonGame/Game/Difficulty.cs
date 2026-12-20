namespace DungeonGame.Game;

/// <summary>
/// How hard a game is: chosen for a new game and saved with it (by <see cref="Name"/>). The rules read the
/// numbers from here; nothing else checks which difficulty it is. <see cref="Normal"/> is the game of
/// Assignment 1 and the checkpoint, so older saves and replays, which have no difficulty, are Normal.
/// </summary>
/// <param name="EnemyHealth">Factor on every enemy's maximum health (the README's table is Normal).</param>
/// <param name="EnemyAttack">Factor on every enemy's attack.</param>
/// <param name="PotionsPerRoom">Healing potions placed on the map per room (at least one in all).</param>
/// <param name="PlayerActionPoints">The player's AP per turn; the enemies always have <see cref="TurnManager.EnemyActionPoints"/>.</param>
public sealed record Difficulty(string Name, double EnemyHealth, double EnemyAttack, double PotionsPerRoom, int PlayerActionPoints)
{
    public static readonly Difficulty Easy = new("Easy", EnemyHealth: 0.75, EnemyAttack: 0.75, PotionsPerRoom: 1, PlayerActionPoints: 3);

    public static readonly Difficulty Normal = new("Normal", EnemyHealth: 1, EnemyAttack: 1, PotionsPerRoom: 0.5, PlayerActionPoints: 2);

    public static readonly Difficulty Hard = new("Hard", EnemyHealth: 1.25, EnemyAttack: 1.25, PotionsPerRoom: 0.25, PlayerActionPoints: 2);

    /// <summary>In the order they are offered.</summary>
    public static IReadOnlyList<Difficulty> All { get; } = [Easy, Normal, Hard];

    /// <summary>The difficulty saved as <paramref name="name"/>; Normal when there is none (an older save or replay).</summary>
    /// <exception cref="InvalidDataException">No difficulty has that name.</exception>
    public static Difficulty FromName(string? name) =>
        name is null
            ? Normal
            : All.FirstOrDefault(difficulty => difficulty.Name == name) ?? throw new InvalidDataException($"Unknown difficulty '{name}'.");

    /// <summary>An enemy's maximum health at this difficulty: rounded, at least 1.</summary>
    public int ScaleHealth(int health) => Math.Max(1, Round(health * EnemyHealth));

    /// <summary>An enemy's attack at this difficulty: rounded, at least 1.</summary>
    public int ScaleAttack(int attack) => Math.Max(1, Round(attack * EnemyAttack));

    /// <summary>How many healing potions a map with <paramref name="rooms"/> rooms gets: at least one.</summary>
    public int PotionsFor(int rooms) => Math.Max(1, Round(rooms * PotionsPerRoom));

    private static int Round(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
}
