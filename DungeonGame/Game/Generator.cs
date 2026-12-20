using DungeonGame.Game.Events;
using DungeonGame.Game.Objects;
using DungeonGame.Messages;
using DungeonMapStarter;

namespace DungeonGame.Game;

/// <summary>
/// Builds a new <see cref="GameSession"/> from the supplied <see cref="MapGenerator"/>:
/// turns its terrain into a <see cref="Map"/> and its spawn positions into live objects, and wires every new
/// or loaded game to the application's <paramref name="events"/>.
/// </summary>
public sealed class Generator(GameEvents events)
{
    private const int MessageLines = 5;

    public GameSession CreateSession(int seed, Difficulty difficulty)
    {
        ArgumentNullException.ThrowIfNull(difficulty);
        var layout = new MapGenerator().Generate(seed, healingPotions: difficulty.PotionsFor);
        var map = new Map(layout);

        var inventory = new Inventory();
        inventory.Add(new Weapon(layout.PlayerStart, "Basic sword", attack: 10));
        var player = new Player(layout.PlayerStart, inventory);

        foreach (var spawn in layout.Items)
            map.AddObject(Items.Create(spawn.Kind, spawn.Position));
        foreach (var spawn in layout.Enemies)
            map.AddObject(new Enemy(map.NewEnemyId(), spawn.Position, TypeOf(spawn.Kind), difficulty));
        map.AddObject(player);

        var session = Assemble(NewId(), seed, difficulty, new GameRandom(seed), map, player, inventory);
        session.Messages.Add(new GameStarted(seed, difficulty.Name));
        events.Publish(new GameCreated(session));
        return session;
    }

    /// <summary>
    /// Wires the parts of a session around the given map, player and inventory: messages, status and
    /// turns with the enemies' turn, combat. Used for a new game and for a loaded one.
    /// </summary>
    public GameSession Assemble(string id, int seed, Difficulty difficulty, GameRandom random, Map map, Player player, Inventory inventory)
    {
        var messages = new MessageLog(MessageLines);
        var state = new GameState(map, player, events);
        var turns = new TurnManager(new EnemyTurn(map, player, messages, events), state, events, difficulty.PlayerActionPoints);
        return new GameSession(id, seed, difficulty, random, map, player, inventory, turns, messages, state, new Combat(map, messages, events), events);
    }

    /// <summary>A new game id: 8 hex digits, different for every game, also for the same seed.</summary>
    public static string NewId() => Guid.NewGuid().ToString("N")[..8];

    /// <summary>The type of an enemy of <paramref name="kind"/>: its stats and behaviour.</summary>
    public static EnemyType TypeOf(EnemyKind kind) => kind switch
    {
        EnemyKind.Goblin => EnemyType.Goblin,
        EnemyKind.Bat => EnemyType.Bat,
        EnemyKind.Golem => EnemyType.Golem,
        EnemyKind.Wisp => EnemyType.Wisp,
        EnemyKind.SkeletonArcher => EnemyType.SkeletonArcher,
        EnemyKind.Slime => EnemyType.Slime,
        EnemyKind.SmallSlime => EnemyType.SmallSlime,
        EnemyKind.Mimic => EnemyType.Mimic,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown enemy kind."),
    };
}
