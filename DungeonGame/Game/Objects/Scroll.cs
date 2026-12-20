using DungeonMapStarter;

namespace DungeonGame.Game.Objects;

public class Scroll(Position position, string fullName, int damage) : Item(position, fullName, 'r')
{
    /// <summary>Damage dealt when used.</summary>
    public int Damage { get; } = damage;

    /// <summary>Called after the scroll's damage hit <paramref name="target"/>, before it is used up. Nothing by default.</summary>
    public virtual void OnHit(Enemy target) { }
}
