using DungeonGame.Game.Events;
using DungeonGame.Game.Objects;
using DungeonGame.Messages;
using DungeonMapStarter;

namespace DungeonGame.Game;

/// <summary>
/// The rules of the developer commands, apart from <see cref="GameHandler"/>: they cost no AP and do not end
/// the turn, so the enemies do not act after them. Each operation checks whether it is possible, applies it,
/// writes what happened to the game's log and announces that the action is over (<see cref="ActionFinished"/>),
/// so listeners react as after any action. That the game is a developer game is marked by
/// <see cref="GameSession.Execute"/>, not here.
/// </summary>
public sealed class DeveloperHandler(GameSession session)
{
    private Map Map => session.Map;
    private Player Player => session.Player;

    /// <summary>An enemy of <paramref name="kind"/> on the tile next to the player in <paramref name="direction"/>; a mimic is hidden.</summary>
    public bool Spawn(EnemyKind kind, Direction direction)
    {
        var target = Player.Position.Step(direction);
        var type = Generator.TypeOf(kind);
        if (!Map.CanPlace(target, type.CanFly))
            return Finish(new SpawnBlocked(target.X, target.Y), happened: false);
        var enemy = new Enemy(Map.NewEnemyId(), target, type, session.Difficulty);
        Map.AddObject(enemy);
        return Finish(new EnemySpawned(enemy.FullName, target.X, target.Y), happened: true);
    }

    /// <summary>An item of <paramref name="kind"/> into the inventory, at the end of its column.</summary>
    public bool Give(ItemKind kind)
    {
        var item = Items.Create(kind, Player.Position);
        session.Inventory.Add(item);
        return Finish(new ItemReceived(item.FullName), happened: true);
    }

    /// <summary>Restores the player's health to the maximum.</summary>
    public bool Heal()
    {
        Player.Heal(Player.MaxHealth);
        return Finish(new HealthRestored(Player.Health, Player.MaxHealth), happened: true);
    }

    /// <summary>Reveals every hidden mimic on the map.</summary>
    public bool Reveal()
    {
        var hidden = Map.Objects.OfType<Enemy>().Where(enemy => enemy.IsHidden).ToList();
        foreach (var mimic in hidden)
            mimic.Reveal();
        return Finish(new MimicsRevealed(hidden.Count), happened: hidden.Count > 0);
    }

    /// <summary>Moves the player to <paramref name="target"/>, which must be floor (not a pit) with no character on it.</summary>
    public bool Teleport(Position target)
    {
        if (Map.TileAt(target) != Tile.Floor || !Map.CanPlace(target, canFly: false))
            return Finish(new TeleportBlocked(target.X, target.Y), happened: false);
        Player.MoveTo(target);
        return Finish(new Teleported(target.X, target.Y), happened: true);
    }

    private bool Finish(Message message, bool happened)
    {
        session.Messages.Add(message);
        session.Events.Publish(new ActionFinished(happened));
        return happened;
    }
}
