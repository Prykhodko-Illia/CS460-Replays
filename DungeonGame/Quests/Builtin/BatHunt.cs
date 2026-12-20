using DungeonGame.Game;
using DungeonGame.Game.Events;
using DungeonGame.Game.Objects;

namespace DungeonGame.Quests.Builtin;

/// <summary>"Every bat" is every bat of the game: those defeated so far and those still on the map.</summary>
public sealed class BatHunt : Quest
{
    /// <summary>Every bat must be defeated while the turn is lower than this.</summary>
    private const int Deadline = 20;

    public override string Name => "Bat Hunt";

    public override string Goal => $"Defeat every bat before turn {Deadline}";

    public override Reward Reward { get; } = new MaxHealthReward(20);

    protected override string Progress =>
        $"{Count("defeated")}/{Count("defeated") + BatsLeft} bats defeated, {Math.Max(0, Deadline - Game.Turns.TurnNumber)} turns left";

    /// <summary>The deadline has come, or the game has no bats at all.</summary>
    protected override bool IsImpossible =>
        Game.Turns.TurnNumber >= Deadline || Count("defeated") + BatsLeft == 0;

    private int BatsLeft => Game.Map.Objects.OfType<Enemy>().Count(enemy => enemy.Type == EnemyType.Bat);

    protected override void Subscribe(QuestEvents events) =>
        events.Subscribe<EnemyDefeated>(e =>
        {
            if (e.Enemy.Type != EnemyType.Bat)
                return;
            Increment("defeated");
            if (BatsLeft == 0)
                Complete();
        });
}
