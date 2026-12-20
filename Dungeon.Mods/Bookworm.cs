using DungeonGame.Achievements;
using DungeonGame.Game.Events;
using DungeonGame.Logging;
using DungeonGame.Statistics;

namespace Dungeon.Mods;

/// <summary>
/// A mod achievement with constructor services: the player's statistics (the game's scorecard counts every
/// scroll read) and the log.
/// </summary>
public sealed class Bookworm(ScorecardKeeper statistics, Log log) : Achievement
{
    private const int Scrolls = 2;

    public override string Name => "Bookworm";

    public override string Condition => $"Read {Scrolls} scrolls in one game";

    protected override void Subscribe(GameEvents events) =>
        // ActionFinished: the scorecard has counted the scroll by then.
        events.Subscribe<ActionFinished>(_ =>
        {
            if ((statistics.Current?.Count(Stat.ScrollsRead) ?? 0) < Scrolls)
                return;
            log.Debug($"mod: {Name} condition met");
            Unlock();
        });
}
