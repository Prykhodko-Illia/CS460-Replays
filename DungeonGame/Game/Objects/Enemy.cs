using DungeonMapStarter;

namespace DungeonGame.Game.Objects;

/// <summary>
/// An enemy. Its stats come from its <see cref="EnemyType"/>; it fights bare-handed
/// (<see cref="Entity.RawAttack"/>). What it does on its turn and when defeated is decided by <see cref="EnemyType.Behavior"/>.
/// A hidden enemy (a mimic) looks like a chest: its name and symbol are the chest's until it is revealed.
/// A frozen enemy skips its next turn.
/// </summary>
/// <param name="difficulty">Scales the type's health and attack; kept, so the enemy's offspring (small slimes) get the same.</param>
/// <param name="id">Unique in its game and kept in saves, so a listener can recognise the same enemy after a
/// load (e.g. "this golem took only magical damage"). Given by <see cref="Map.NewEnemyId"/>.</param>
public sealed class Enemy(int id, Position position, EnemyType type, Difficulty difficulty)
    : Entity(position, type.Name, type.Symbol, difficulty.ScaleHealth(type.MaxHealth), difficulty.ScaleAttack(type.Attack))
{
    public const string ChestName = "Chest";
    public const char ChestSymbol = 'c';

    public int Id { get; } = id;

    public EnemyType Type { get; } = type;

    /// <summary>The difficulty of its game, which its stats were scaled by.</summary>
    public Difficulty Difficulty { get; } = difficulty;

    public override bool CanFly => Type.CanFly;

    public bool IsHidden { get; private set; } = type.StartsHidden;

    public bool IsFrozen { get; private set; }

    public override string FullName => IsHidden ? ChestName : base.FullName;

    public override char Render() => IsHidden ? ChestSymbol : base.Render();

    public void Reveal() => IsHidden = false;

    public void Freeze() => IsFrozen = true;

    public void Unfreeze() => IsFrozen = false;

    /// <summary>Sets the state as it was saved; for loading a snapshot, no game rules apply.</summary>
    public void Restore(int health, Direction facing, bool hidden, bool frozen)
    {
        Restore(health, facing);
        IsHidden = hidden;
        IsFrozen = frozen;
    }

    // The cast drops the fraction, so halves are rounded down (README).
    protected override int DamageReceived(int amount, DamageType type) =>
        (int)(amount * (type == DamageType.Physical ? Type.PhysicalReceived : Type.MagicalReceived));
}
