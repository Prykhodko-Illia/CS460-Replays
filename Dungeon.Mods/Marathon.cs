using DungeonGame.Game;
using DungeonGame.Game.Events;
using DungeonGame.Logging;
using DungeonGame.Quests;
using DungeonGame.Statistics;

namespace Dungeon.Mods;

/// <summary>
/// A mod quest with constructor services: the player's statistics (the scorecard counts every step of the game,
/// and the quest is offered when the game starts) and the log.
/// </summary>
public sealed class Marathon(ScorecardKeeper statistics, Log log) : Quest
{
    private const int StepsNeeded = 40;
    private const int Deadline = 30;

    public override string Name => "Marathon";

    public override string Goal => $"Walk {StepsNeeded} steps before turn {Deadline}";

    public override Reward Reward { get; } = new MaxHealthReward(10);

    private int Steps => statistics.Current?.Count(Stat.Steps) ?? 0;

    protected override string Progress =>
        $"{Math.Min(Steps, StepsNeeded)}/{StepsNeeded} steps, {Math.Max(0, Deadline - Game.Turns.TurnNumber)} turns left";

    protected override bool IsImpossible => Game.Turns.TurnNumber >= Deadline;

    protected override void Subscribe(QuestEvents events) =>
        events.Subscribe<PlayerStepped>(_ =>
        {
            if (Steps < StepsNeeded)
                return;
            log.Debug($"mod: {Name} goal reached");
            Complete();
        });
}
