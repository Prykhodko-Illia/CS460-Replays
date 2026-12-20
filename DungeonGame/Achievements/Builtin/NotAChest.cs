using DungeonGame.Game.Events;

namespace DungeonGame.Achievements.Builtin;

public sealed class NotAChest : Achievement
{
    public override string Name => "Not a Chest";

    public override string Condition => "Reveal a mimic by trying to pick it up";

    protected override void Subscribe(GameEvents events) => events.Subscribe<MimicExposed>(e =>
    {
        if (e.By == Exposure.PickUpTried)
            Unlock();
    });
}
