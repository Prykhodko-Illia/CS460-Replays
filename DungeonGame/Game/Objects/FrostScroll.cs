using DungeonMapStarter;

namespace DungeonGame.Game.Objects;

/// <summary>A scroll whose target, if it survives, skips its next turn.</summary>
public sealed class FrostScroll(Position position, string fullName, int damage) : Scroll(position, fullName, damage)
{
    public override void OnHit(Enemy target)
    {
        if (!target.IsDead)
            target.Freeze();
    }
}
