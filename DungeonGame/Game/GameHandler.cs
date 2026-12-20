using DungeonGame.Game.Events;
using DungeonGame.Game.Objects;
using DungeonGame.Messages;
using DungeonMapStarter;

namespace DungeonGame.Game;

public enum Rotation
{
    Left,
    Right,
}

/// <summary>
/// The game rules as operations on one <see cref="GameSession"/>: every player action in the game goes
/// through here, whichever interface asked for it, so both interfaces play by the same rules.
/// Each operation checks whether the action is possible, applies it, writes what happened to the game's
/// log and then lets <see cref="TurnManager.AfterAction"/> finish it (the enemies' turn when AP runs out,
/// the next turn, victory or defeat). A refused action spends nothing and publishes only <see cref="ActionFinished"/>.
/// It returns whether the action happened; it never calls back into the interface. What happened is
/// published on the session's <see cref="GameEvents"/>: the action's own event here, damage, defeats and
/// turns from the parts it uses.
/// </summary>
public sealed class GameHandler(GameSession session)
{
    /// <summary>Damage of the magic bolt; it uses no item.</summary>
    public const int BoltDamage = 10;

    private Map Map => session.Map;
    private Player Player => session.Player;
    private Inventory Inventory => session.Inventory;
    private TurnManager Turns => session.Turns;
    private Combat Combat => session.Combat;
    private MessageLog Log => session.Messages;
    private GameEvents Events => session.Events;

    /// <summary>Turns the player 90°. Free.</summary>
    public bool Rotate(Rotation rotation)
    {
        if (rotation == Rotation.Left)
            Player.RotateLeft();
        else
            Player.RotateRight();
        return Done();
    }

    /// <summary>One tile in the direction the player faces. 1 AP; a blocked step costs nothing.</summary>
    public bool StepForward()
    {
        if (!Turns.HasActionPoints)
            return Refused(new NoActionPoints());

        var target = Player.Position.Step(Player.DirectionFacing);
        if (!Map.CanMoveTo(Player, target))
            return Refused(new WayBlocked());

        var from = Player.Position;
        Player.MoveTo(target);
        Turns.SpendActionPoint();
        Events.Publish(new PlayerStepped(from, target));
        return Done();
    }

    /// <summary>The equipped sword (or fists) on the enemy in front: physical damage.</summary>
    public bool Attack() =>
        HitInFront(PlayerAttack.Sword, DamageType.Physical, Player.AttackDamage);

    /// <summary>A magic bolt at the enemy in front: <see cref="BoltDamage"/> magical damage.</summary>
    public bool CastBolt() =>
        HitInFront(PlayerAttack.Bolt, DamageType.Magical, BoltDamage);

    /// <summary>The active scroll on the enemy in front: magical damage, then its effect; the scroll is used up.</summary>
    public bool ReadScroll()
    {
        if (Inventory.ActiveScroll is not { } scroll)
            return Turns.HasActionPoints ? Refused(new NothingToUse(Usable.Scroll)) : Refused(new NoActionPoints());

        return HitInFront(PlayerAttack.Scroll, DamageType.Magical, scroll.Damage, scroll.FullName, enemy =>
        {
            var wasFrozen = enemy.IsFrozen;
            scroll.OnHit(enemy);
            if (enemy.IsFrozen && !wasFrozen)
                Events.Publish(new FreezeApplied(enemy));
            Inventory.Remove(scroll);
            Events.Publish(new ScrollUsed(scroll, enemy));
        });
    }

    /// <summary>
    /// Picks up every item on the player's tile; a hidden mimic in front is revealed instead. 1 AP;
    /// nothing to pick up costs nothing.
    /// </summary>
    public bool PickUp()
    {
        if (!Turns.HasActionPoints)
            return Refused(new NoActionPoints());

        if (Map.EntityAt(Player.Position.Step(Player.DirectionFacing)) is Enemy { IsHidden: true } mimic)
        {
            mimic.Reveal();
            Turns.SpendActionPoint();
            Events.Publish(new MimicExposed(mimic, Exposure.PickUpTried));
            return Done(new MimicRevealed());
        }

        var items = Map.ObjectsAt(Player.Position).OfType<Item>().ToList();
        if (items.Count == 0)
            return Refused(new NothingToPickUp());

        foreach (var item in items)
        {
            Map.RemoveObject(item);
            Inventory.Add(item);
        }
        Turns.SpendActionPoint();
        Events.Publish(new ItemsCollected(items));
        return Done(new PickedUp(items.Select(item => item.FullName).ToList()));
    }

    /// <summary>Drinks the active potion, capped at max health. 1 AP; no potion or full health costs nothing.</summary>
    public bool DrinkPotion()
    {
        if (!Turns.HasActionPoints)
            return Refused(new NoActionPoints());
        if (Inventory.ActivePotion is not { } potion)
            return Refused(new NothingToUse(Usable.Potion));
        if (!Player.CanHeal)
            return Refused(new HealthFull());

        var healed = Player.Heal(potion.HealAmount);
        Inventory.Remove(potion);
        Turns.SpendActionPoint();
        Events.Publish(new PotionUsed(potion, healed));
        return Done(new PotionDrunk(potion.FullName, healed, Player.Health, Player.MaxHealth));
    }

    /// <summary>
    /// The active bomb explodes around the player: its damage (physical) to every enemy on the eight tiles
    /// around, through walls. 1 AP; it explodes even with no enemy around (team decision).
    /// </summary>
    public bool UseBomb()
    {
        if (!Turns.HasActionPoints)
            return Refused(new NoActionPoints());
        if (Inventory.ActiveBomb is not { } bomb)
            return Refused(new NothingToUse(Usable.Bomb));

        var targets = Around(Player.Position).Select(Map.EntityAt).OfType<Enemy>().ToList();
        Inventory.Remove(bomb);
        var hits = targets.Select(enemy =>
        {
            var damage = Combat.DamageEnemy(enemy, bomb.Damage, DamageType.Physical);
            return new BombHit(enemy.FullName, damage, enemy.Health, enemy.MaxHealth, enemy.IsDead);
        }).ToList();
        Turns.SpendActionPoint();
        Events.Publish(new BombUsed(bomb, targets));
        return Done(new BombExploded(hits));
    }

    /// <summary>Ends the player's turn: the remaining AP is dropped, so the enemies act.</summary>
    public bool Wait()
    {
        Turns.DiscardActionPoints();
        Events.Publish(new PlayerWaited());
        return Done(new Waited());
    }

    /// <summary>
    /// Makes an inventory item the active one of its column. A sword or shield is equipped: 1 AP, nothing if
    /// it already is. Choosing the active potion, scroll or bomb is free (team rule).
    /// </summary>
    public bool MakeActive(Item item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item is Weapon or Shield)
        {
            if (item == Inventory.ActiveWeapon || item == Inventory.ActiveShield)
                return Refused(new AlreadyEquipped(item.FullName));
            if (!Turns.HasActionPoints)
                return Refused(new NoActionPoints());
            Inventory.SetActive(item);
            Turns.SpendActionPoint();
            Events.Publish(new ItemActivated(item));
            return Done(new Equipped(item.FullName));
        }

        if (item == Inventory.ActivePotion || item == Inventory.ActiveScroll || item == Inventory.ActiveBomb)
            return Refused(new AlreadyActive(item.FullName));
        Inventory.SetActive(item);
        Events.Publish(new ItemActivated(item));
        return Done(new MadeActive(item.FullName));
    }

    /// <summary>Puts an inventory item on the player's tile. 1 AP; the equipped sword and shield stay.</summary>
    public bool Drop(Item item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item == Inventory.ActiveWeapon)
            return Refused(new CannotDropEquipped(EquipSlot.Sword));
        if (item == Inventory.ActiveShield)
            return Refused(new CannotDropEquipped(EquipSlot.Shield));
        if (!Turns.HasActionPoints)
            return Refused(new NoActionPoints());

        Inventory.Remove(item);
        item.MoveTo(Player.Position);
        Map.AddObject(item);
        Turns.SpendActionPoint();
        Events.Publish(new ItemDropped(item));
        return Done(new Dropped(item.FullName));
    }

    /// <summary>
    /// Gives the player <paramref name="reward"/>, e.g. a quest reward. Not a player action: it costs nothing,
    /// writes nothing to the log and does not finish an action, so it may be called while one is going on
    /// (an AP reward then belongs to the turn after the current one). The caller tells the player.
    /// </summary>
    /// <returns>What to tell the player.</returns>
    public Message Grant(Reward reward)
    {
        ArgumentNullException.ThrowIfNull(reward);
        var message = reward.Apply(session);
        Events.Publish(new RewardGranted(reward));
        return message;
    }

    /// <summary>
    /// Damages the enemy on the tile the player faces (adjacent only) through <see cref="Combat"/>, reports the
    /// hit, runs <paramref name="afterHit"/> (e.g. a scroll's effect) and spends 1 AP. No enemy there costs nothing.
    /// </summary>
    private bool HitInFront(PlayerAttack with, DamageType type, int amount, string? scrollName = null, Action<Enemy>? afterHit = null)
    {
        if (!Turns.HasActionPoints)
            return Refused(new NoActionPoints());
        if (Map.EntityAt(Player.Position.Step(Player.DirectionFacing)) is not Enemy enemy)
            return Refused(new NoTarget(with));

        var damage = Combat.DamageEnemy(enemy, amount, type);
        var hit = new EnemyHit(with, scrollName, enemy.FullName, damage, enemy.Health, enemy.MaxHealth, enemy.IsDead);
        afterHit?.Invoke(enemy);
        Turns.SpendActionPoint();
        return Done(hit);
    }

    private static IEnumerable<Position> Around(Position center) =>
        from dy in new[] { -1, 0, 1 }
        from dx in new[] { -1, 0, 1 }
        where dx != 0 || dy != 0
        select new Position(center.X + dx, center.Y + dy);

    /// <summary>The action happened: log it, then finish the action.</summary>
    private bool Done(Message? message = null)
    {
        Finish(message, happened: true);
        return true;
    }

    /// <summary>The action could not be done: log why. Nothing was spent, so finishing changes nothing.</summary>
    private bool Refused(Message message)
    {
        Finish(message, happened: false);
        return false;
    }

    /// <summary>Logs the outcome, lets the turn go on, then announces that the action, enemies included, is over.</summary>
    private void Finish(Message? message, bool happened)
    {
        if (message is not null)
            Log.Add(message);
        Turns.AfterAction();
        Events.Publish(new ActionFinished(happened));
    }
}
