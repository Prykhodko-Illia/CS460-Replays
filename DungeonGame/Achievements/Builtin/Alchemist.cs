using DungeonGame.Game.Events;

namespace DungeonGame.Achievements.Builtin;

/// <summary>Every potion in the game is a healing potion.</summary>
public sealed class Alchemist : Achievement
{
    private const int Potions = 3;

    public override string Name => "Alchemist";

    public override string Condition => "Use three healing potions in one game";

    protected override void Subscribe(GameEvents events) => events.Subscribe<PotionUsed>(_ =>
    {
        if (Increment("potions") >= Potions)
            Unlock();
    });
}
