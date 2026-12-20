using DungeonMapStarter;

namespace DungeonGame.Game.Objects;

/// <summary>The player. Its weapon and shield are the active ones of its <see cref="Inventory"/>.</summary>
public sealed class Player(Position position, Inventory inventory)
    : Entity(position, "Player", '@', maxHealth: 100, rawAttack: 1)
{
    /// <summary>A shield never brings physical damage below this.</summary>
    public const int MinShieldedDamage = 1;

    public override Weapon? Weapon => inventory.ActiveWeapon;

    public Shield? Shield => inventory.ActiveShield;

    /// <summary>With a shield, physical damage is reduced by its <see cref="Shield.Reduction"/>, to at least <see cref="MinShieldedDamage"/>.</summary>
    protected override int DamageReceived(int amount, DamageType type) =>
        type == DamageType.Physical && Shield is { } shield
            ? Math.Max(MinShieldedDamage, amount - shield.Reduction)
            : amount;
}
