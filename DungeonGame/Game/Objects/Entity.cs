using DungeonMapStarter;

namespace DungeonGame.Game.Objects;

/// <summary>A character on the map: has health, attacks, and faces a direction.</summary>
public abstract class Entity : MapObject
{
    protected Entity(Position position, string fullName, char displaySymbol, int maxHealth, int rawAttack)
        : base(position, fullName, displaySymbol)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxHealth);
        ArgumentOutOfRangeException.ThrowIfNegative(rawAttack);
        MaxHealth = maxHealth;
        Health = maxHealth;
        RawAttack = rawAttack;
    }

    public override int ZLayer => 2;

    public override Rigidity Rigidity => Rigidity.Hard;

    public int MaxHealth { get; private set; }

    public int Health { get; private set; }

    /// <summary>Bare-handed damage, used when there is no weapon.</summary>
    public int RawAttack { get; }

    /// <summary>The weapon in hand, if any.</summary>
    public virtual Weapon? Weapon => null;

    /// <summary>Flyers may enter pits.</summary>
    public virtual bool CanFly => false;

    public Direction DirectionFacing { get; private set; } = Direction.Right;

    public bool IsDead => Health == 0;

    public bool CanHeal => !IsDead && Health < MaxHealth;

    /// <summary>Damage one attack deals: the weapon's, or <see cref="RawAttack"/> without one.</summary>
    public int AttackDamage => Weapon?.Attack ?? RawAttack;

    /// <summary>Restores up to <paramref name="amount"/> health, capped at <see cref="MaxHealth"/>.</summary>
    /// <returns>How much health was actually restored.</returns>
    public int Heal(int amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        var before = Health;
        Health = Math.Min(MaxHealth, Health + amount);
        return Health - before;
    }

    /// <summary>Raises <see cref="MaxHealth"/> by <paramref name="amount"/>; health itself stays (a quest reward, or loading one).</summary>
    public void IncreaseMaxHealth(int amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        MaxHealth += amount;
    }

    /// <summary>
    /// Takes <paramref name="amount"/> damage of <paramref name="type"/>, changed by <see cref="DamageReceived"/>;
    /// health bottoms out at zero.
    /// </summary>
    /// <returns>The damage actually taken.</returns>
    public int ConsumeDamage(int amount, DamageType type)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        var taken = DamageReceived(amount, type);
        Health = Math.Max(0, Health - taken);
        return taken;
    }

    /// <summary>How much of an incoming <paramref name="amount"/> this entity takes. Full by default.</summary>
    protected virtual int DamageReceived(int amount, DamageType type) => amount;

    /// <summary>Sets health and facing as they were saved; for loading a snapshot, no game rules apply.</summary>
    public void Restore(int health, Direction facing)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(health);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(health, MaxHealth);
        Health = health;
        DirectionFacing = facing;
    }

    public void RotateLeft() => DirectionFacing = DirectionFacing.RotatedLeft();

    public void RotateRight() => DirectionFacing = DirectionFacing.RotatedRight();
}
