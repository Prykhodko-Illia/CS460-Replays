using DungeonGame.Game.Events;

namespace DungeonGame.Achievements.Builtin;

/// <summary>Checked after every action that happened, so items from any source count (not only pickups).</summary>
public sealed class Hoarder : Achievement
{
    private const int Items = 6;

    public override string Name => "Hoarder";

    public override string Condition => "Carry six or more items at once";

    protected override void Subscribe(GameEvents events) => events.Subscribe<ActionFinished>(e =>
    {
        var inventory = Game.Inventory;
        var carried = inventory.Weapons.Count + inventory.Shields.Count + inventory.Potions.Count +
                      inventory.Scrolls.Count + inventory.Bombs.Count;
        if (e.Happened && carried >= Items)
            Unlock();
    });
}
