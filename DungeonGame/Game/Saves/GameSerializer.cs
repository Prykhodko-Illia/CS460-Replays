using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using DungeonGame.Game.Commands;
using DungeonGame.Game.Events;
using DungeonGame.Game.Objects;
using DungeonGame.Messages;
using DungeonMapStarter;

namespace DungeonGame.Game.Saves;

/// <summary>
/// Saves a <see cref="GameSession"/> as a <see cref="GameSnapshot"/> to its own JSON file,
/// <c>&lt;directory&gt;/&lt;name&gt;.json</c>, and builds a session back from such a file.
/// The same name overwrites the earlier save. Knows nothing about screens. A loaded game is wired by
/// <paramref name="generator"/> like a new one and announced on <paramref name="events"/>.
/// </summary>
public sealed class GameSerializer(string directory, Generator generator, GameEvents events)
{
    private const string Extension = ".json";
    public const int MaxNameLength = 40;

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { SaveMessagesByKind } },
    };

    /// <summary>
    /// Message records and recorded commands are saved with their type name in a <c>kind</c> field, so they
    /// read back as the same records. Every concrete type of the game is listed, so a new message or command
    /// needs no change here.
    /// </summary>
    private static void SaveMessagesByKind(JsonTypeInfo info)
    {
        if (info.Type != typeof(Message) && info.Type != typeof(GameCommand))
            return;
        info.PolymorphismOptions = new JsonPolymorphismOptions { TypeDiscriminatorPropertyName = "kind" };
        foreach (var type in info.Type.Assembly.GetTypes()
                     .Where(type => type.IsSubclassOf(info.Type) && !type.IsAbstract)
                     .OrderBy(type => type.Name, StringComparer.Ordinal))
            info.PolymorphismOptions.DerivedTypes.Add(new JsonDerivedType(type, type.Name));
    }

    /// <summary>How saves are written as JSON; replays use the same, since they hold a snapshot and the commands.</summary>
    public static JsonSerializerOptions JsonOptions => Options;

    public string Directory { get; } = !string.IsNullOrWhiteSpace(directory)
        ? directory
        : throw new ArgumentException("A save directory is required.", nameof(directory));

    /// <summary>Letters, digits, spaces, <c>-</c> and <c>_</c>, at most 40 characters.</summary>
    public static bool IsValidName(string name) =>
        !string.IsNullOrWhiteSpace(name) &&
        name.Length <= MaxNameLength &&
        name.All(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '_');

    /// <summary>The names of the saves in <see cref="Directory"/>, sorted.</summary>
    public IReadOnlyList<string> ListSaves() =>
        System.IO.Directory.Exists(Directory)
            ? System.IO.Directory.GetFiles(Directory, "*" + Extension)
                .Select(Path.GetFileNameWithoutExtension)
                .OfType<string>()
                .Order(StringComparer.OrdinalIgnoreCase)
                .ToList()
            : [];

    public bool Exists(string name) => File.Exists(PathOf(name));

    /// <summary>Writes a snapshot of <paramref name="session"/>; an existing save with that name is replaced.</summary>
    /// <exception cref="ArgumentException"><paramref name="name"/> is not <see cref="IsValidName">valid</see>.</exception>
    public void Save(GameSession session, string name)
    {
        ArgumentNullException.ThrowIfNull(session);
        var path = PathOf(name);
        System.IO.Directory.CreateDirectory(Directory);
        // Written next to it first, so a failed write never leaves half a save behind.
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(Capture(session), Options));
        File.Move(temporary, path, overwrite: true);
    }

    /// <summary>Reads the save <paramref name="name"/> and builds a session from it, wired like a new game.</summary>
    /// <exception cref="ArgumentException"><paramref name="name"/> is not <see cref="IsValidName">valid</see>.</exception>
    /// <exception cref="FileNotFoundException">There is no such save.</exception>
    /// <exception cref="InvalidDataException">The file is not a save this version can read.</exception>
    public GameSession Load(string name)
    {
        GameSnapshot? snapshot;
        try
        {
            snapshot = JsonSerializer.Deserialize<GameSnapshot>(File.ReadAllText(PathOf(name)), Options);
        }
        catch (JsonException e)
        {
            throw new InvalidDataException($"Save '{name}' is damaged.", e);
        }

        var session = Restore(snapshot ?? throw new InvalidDataException($"Save '{name}' is empty."));
        events.Publish(new GameRestored(session));
        return session;
    }

    /// <summary>The snapshot of <paramref name="session"/>: plain data, nothing shared with the live objects.</summary>
    public static GameSnapshot Capture(GameSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        var inventory = session.Inventory;
        return new GameSnapshot(
            GameSnapshot.CurrentVersion,
            session.Seed,
            session.Turns.TurnNumber,
            session.Turns.ActionPoints,
            session.Map.Objects.Select(CaptureObject).ToList(),
            new InventorySnapshot(
                inventory.Weapons.Select(CaptureWeapon).ToList(), IndexOf(inventory.Weapons, inventory.ActiveWeapon),
                inventory.Potions.Select(CapturePotion).ToList(), IndexOf(inventory.Potions, inventory.ActivePotion),
                inventory.Scrolls.Select(CaptureScroll).ToList(), IndexOf(inventory.Scrolls, inventory.ActiveScroll),
                inventory.Shields.Select(CaptureShield).ToList(), IndexOf(inventory.Shields, inventory.ActiveShield),
                inventory.Bombs.Select(CaptureBomb).ToList(), IndexOf(inventory.Bombs, inventory.ActiveBomb)),
            Messages: null,
            Log: session.Messages.Lines.ToList(),
            RandomState: session.Random.State,
            LastEnemyId: session.Map.LastEnemyId,
            Achievements: new AchievementsSnapshot(
                session.Achievements.Counters.ToDictionary(),
                session.Achievements.IdSets.ToDictionary(pair => pair.Key, IReadOnlyList<int> (pair) => pair.Value.ToList())),
            BonusActionPoints: session.Turns.BonusActionPoints,
            NextTurnBonusActionPoints: session.Turns.NextTurnBonusActionPoints,
            Quests: CaptureQuests(session.Quests),
            GameId: session.Id,
            Scorecard: session.Scorecard.Counts.ToDictionary(),
            Commands: session.Recording.FromStart ? session.Recording.Commands.ToList() : null,
            DeveloperGame: session.IsDeveloperGame,
            Difficulty: session.Difficulty.Name);
    }

    /// <summary>Builds a live session from <paramref name="snapshot"/>; the terrain is regenerated from its seed.</summary>
    /// <exception cref="InvalidDataException">The snapshot is from another version or inconsistent.</exception>
    public GameSession Restore(GameSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.Version is not (GameSnapshot.CurrentVersion or GameSnapshot.TextMessagesVersion))
            throw new InvalidDataException($"Save version {snapshot.Version} is not supported.");
        // Version 1 kept the messages as text: they come back as LegacyText records.
        var messages = snapshot.Version == GameSnapshot.TextMessagesVersion
            ? snapshot.Messages?.Select(Message (text) => new LegacyText(text)).ToList()
            : snapshot.Log?.ToList();
        // A file may leave out fields that the records declare non-null.
        if (snapshot.MapObjects is null || messages is null || messages.Any(message => message is null) || snapshot.Inventory is not
            { Weapons: not null, Potions: not null, Scrolls: not null })
            throw new InvalidDataException("The save is incomplete.");

        try
        {
            var inventory = new Inventory();
            RestoreColumn(inventory, snapshot.Inventory.Weapons.Select(RestoreWeapon).ToList(), snapshot.Inventory.ActiveWeapon);
            RestoreColumn(inventory, snapshot.Inventory.Potions.Select(RestorePotion).ToList(), snapshot.Inventory.ActivePotion);
            RestoreColumn(inventory, snapshot.Inventory.Scrolls.Select(RestoreScroll).ToList(), snapshot.Inventory.ActiveScroll);
            RestoreColumn(inventory, (snapshot.Inventory.Shields ?? []).Select(RestoreShield).ToList(), snapshot.Inventory.ActiveShield);
            RestoreColumn(inventory, (snapshot.Inventory.Bombs ?? []).Select(RestoreBomb).ToList(), snapshot.Inventory.ActiveBomb);

            var difficulty = Difficulty.FromName(snapshot.Difficulty); // the enemies' stats depend on it
            var players = snapshot.MapObjects.OfType<PlayerSnapshot>().ToList();
            if (players.Count != 1)
                throw new InvalidDataException($"A save needs exactly one player, found {players.Count}.");
            var player = new Player(players[0].Position, inventory);
            if (players[0].MaxHealth != 0 && players[0].MaxHealth != player.MaxHealth)
                player.IncreaseMaxHealth(players[0].MaxHealth - player.MaxHealth); // below the start: ArgumentException
            player.Restore(players[0].Health, players[0].Facing);

            var map = new Map(new MapGenerator().Generate(snapshot.Seed));
            // Ids continue the saved counter; enemies of saves written before ids existed get new ones, in order.
            var savedIds = snapshot.MapObjects.OfType<EnemySnapshot>().Select(enemy => enemy.Id).DefaultIfEmpty(0).Max();
            map.RestoreLastEnemyId(Math.Max(snapshot.LastEnemyId, savedIds));
            foreach (var mapObject in snapshot.MapObjects)
                map.AddObject(mapObject switch
                {
                    PlayerSnapshot => player,
                    EnemySnapshot enemy => RestoreEnemy(enemy, enemy.Id > 0 ? enemy.Id : map.NewEnemyId(), difficulty),
                    _ => RestoreObject(mapObject),
                });

            var random = snapshot.RandomState is { } state ? GameRandom.Restore(state) : new GameRandom(snapshot.Seed);
            var id = string.IsNullOrWhiteSpace(snapshot.GameId) ? Generator.NewId() : snapshot.GameId;
            var session = generator.Assemble(id, snapshot.Seed, difficulty, random, map, player, inventory);
            session.Turns.Restore(snapshot.TurnNumber, snapshot.ActionPoints, snapshot.BonusActionPoints, snapshot.NextTurnBonusActionPoints);
            for (var i = messages.Count - 1; i >= 0; i--) // Add puts each one on top
                session.Messages.Add(messages[i]);
            if (snapshot.Achievements is { Counters: not null, Ids: not null } progress)
                session.Achievements.Restore(progress.Counters, progress.Ids);
            session.Recording.Restore(snapshot.Commands);
            session.RestoreDeveloperGame(snapshot.DeveloperGame);
            if (snapshot.Scorecard is { } scorecard)
                session.Scorecard.Restore(scorecard);
            if (snapshot.Quests is { Offered: not null, Counters: not null, Ids: not null } quests)
                session.Quests.Restore(
                    quests.Offered.Select(quest => quest is { Name: not null }
                        ? (quest.Name, quest.Status)
                        : throw new InvalidDataException("A quest in the save has no name.")),
                    quests.Counters, quests.Ids);
            return session;
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException)
        {
            throw new InvalidDataException("The save is inconsistent.", e);
        }
    }

    private string PathOf(string name) =>
        IsValidName(name)
            ? Path.Combine(Directory, name + Extension)
            : throw new ArgumentException($"'{name}' is not a valid save name.", nameof(name));

    private static ObjectSnapshot CaptureObject(MapObject mapObject) => mapObject switch
    {
        Player player => new PlayerSnapshot(player.Position, player.Health, player.DirectionFacing, player.MaxHealth),
        Enemy enemy => new EnemySnapshot(enemy.Position, enemy.Type.Name, enemy.Health, enemy.DirectionFacing, enemy.IsHidden, enemy.IsFrozen, enemy.Id),
        Weapon weapon => CaptureWeapon(weapon),
        Potion potion => CapturePotion(potion),
        Scroll scroll => CaptureScroll(scroll),
        Bomb bomb => CaptureBomb(bomb),
        Shield shield => CaptureShield(shield),
        _ => throw new ArgumentException($"Unknown map object {mapObject.GetType().Name}.", nameof(mapObject)),
    };

    private static QuestsSnapshot CaptureQuests(QuestBook quests) => new(
        quests.Offered.Select(name => new QuestSnapshot(name, quests.StatusOf(name)!.Value)).ToList(),
        quests.Progress.Counters.ToDictionary(),
        quests.Progress.IdSets.ToDictionary(pair => pair.Key, IReadOnlyList<int> (pair) => pair.Value.ToList()));

    private static WeaponSnapshot CaptureWeapon(Weapon weapon) => new(weapon.Position, weapon.FullName, weapon.Attack);

    private static PotionSnapshot CapturePotion(Potion potion) => new(potion.Position, potion.FullName, potion.HealAmount);

    private static ScrollSnapshot CaptureScroll(Scroll scroll) => new(scroll.Position, scroll.FullName, scroll.Damage, scroll is FrostScroll);

    private static BombSnapshot CaptureBomb(Bomb bomb) => new(bomb.Position, bomb.FullName, bomb.Damage);

    private static ShieldSnapshot CaptureShield(Shield shield) => new(shield.Position, shield.FullName, shield.Reduction);

    private static int? IndexOf<T>(IReadOnlyList<T> items, T? active) where T : class =>
        active is null ? null : items.ToList().IndexOf(active);

    private static MapObject RestoreObject(ObjectSnapshot snapshot) => snapshot switch
    {
        WeaponSnapshot weapon => RestoreWeapon(weapon),
        PotionSnapshot potion => RestorePotion(potion),
        ScrollSnapshot scroll => RestoreScroll(scroll),
        BombSnapshot bomb => RestoreBomb(bomb),
        ShieldSnapshot shield => RestoreShield(shield),
        _ => throw new InvalidDataException($"Unknown object in the save: {snapshot.GetType().Name}."),
    };

    private static Enemy RestoreEnemy(EnemySnapshot snapshot, int id, Difficulty difficulty)
    {
        var type = EnemyType.All.FirstOrDefault(type => type.Name == snapshot.Type)
                   ?? throw new InvalidDataException($"Unknown enemy type '{snapshot.Type}'.");
        var enemy = new Enemy(id, snapshot.Position, type, difficulty);
        enemy.Restore(snapshot.Health, snapshot.Facing, snapshot.Hidden, snapshot.Frozen);
        return enemy;
    }

    private static Weapon RestoreWeapon(WeaponSnapshot snapshot) => new(snapshot.Position, snapshot.Name, snapshot.Attack);

    private static Potion RestorePotion(PotionSnapshot snapshot) => new(snapshot.Position, snapshot.Name, snapshot.HealAmount);

    private static Scroll RestoreScroll(ScrollSnapshot snapshot) =>
        snapshot.Freezes
            ? new FrostScroll(snapshot.Position, snapshot.Name, snapshot.Damage)
            : new Scroll(snapshot.Position, snapshot.Name, snapshot.Damage);

    private static Bomb RestoreBomb(BombSnapshot snapshot) => new(snapshot.Position, snapshot.Name, snapshot.Damage);

    private static Shield RestoreShield(ShieldSnapshot snapshot) => new(snapshot.Position, snapshot.Name, snapshot.Reduction);

    private static void RestoreColumn(Inventory inventory, IReadOnlyList<Item> items, int? active)
    {
        foreach (var item in items)
            inventory.Add(item);
        if (active is { } index)
            inventory.SetActive(items[index]); // out of range: ArgumentOutOfRangeException, an ArgumentException
    }
}
