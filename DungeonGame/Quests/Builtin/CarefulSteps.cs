using DungeonGame.Game;
using DungeonGame.Game.Events;
using DungeonMapStarter;

namespace DungeonGame.Quests.Builtin;

/// <summary>Decided when turn 15 starts, after the enemies' turn: health above 50 completes it, anything else fails it.</summary>
public sealed class CarefulSteps : Quest
{
    private const int Turn = 15;
    private const int Health = 50;

    public override string Name => "Careful Steps";

    public override string Goal => $"Reach turn {Turn} with health above {Health}";

    public override Reward Reward { get; } = new ItemReward(ItemKind.HealingPotion);

    protected override string Progress =>
        $"turn {Game.Turns.TurnNumber}/{Turn}, health {Game.Player.Health} (needs more than {Health})";

    protected override bool IsImpossible => Game.Turns.TurnNumber > Turn;

    protected override void Subscribe(QuestEvents events) =>
        events.Subscribe<TurnStarted>(e =>
        {
            if (e.Turn != Turn)
                return;
            if (Game.Player.Health > Health)
                Complete();
            else
                Fail();
        });
}
