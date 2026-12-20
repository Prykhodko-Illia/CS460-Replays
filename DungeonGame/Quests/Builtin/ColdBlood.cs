using DungeonGame.Game;
using DungeonGame.Game.Events;
using DungeonGame.Game.Objects;
using DungeonMapStarter;

namespace DungeonGame.Quests.Builtin;

/// <summary>
/// An enemy counts when it is defeated after a frost scroll froze it (it need not be frozen still); two
/// different ones are needed. Only frost scrolls freeze, so it is impossible once the frozen enemies still alive
/// and the frost scrolls left cannot make up the difference.
/// </summary>
public sealed class ColdBlood : Quest
{
    private const int Target = 2;

    public override string Name => "Cold Blood";

    public override string Goal => $"Freeze {Target} different enemies, then defeat both of them";

    public override Reward Reward { get; } = new ItemReward(ItemKind.Bomb);

    protected override string Progress =>
        $"{Math.Min(ReadIds("frozen").Count, Target)}/{Target} frozen, {Math.Min(ReadIds("defeated").Count, Target)}/{Target} of them defeated";

    protected override bool IsImpossible
    {
        get
        {
            var alive = Game.Map.Objects.OfType<Enemy>().ToList();
            var frozenAlive = alive.Count(enemy => ReadIds("frozen").Contains(enemy.Id));
            var frostScrolls = Game.Map.Objects.OfType<FrostScroll>().Count() + Game.Inventory.Scrolls.OfType<FrostScroll>().Count();
            return ReadIds("defeated").Count + frozenAlive + Math.Min(frostScrolls, alive.Count - frozenAlive) < Target;
        }
    }

    protected override void Subscribe(QuestEvents events)
    {
        events.Subscribe<FreezeApplied>(e => Ids("frozen").Add(e.Enemy.Id));
        events.Subscribe<EnemyDefeated>(e =>
        {
            if (!ReadIds("frozen").Contains(e.Enemy.Id))
                return;
            Ids("defeated").Add(e.Enemy.Id);
            if (Ids("defeated").Count >= Target)
                Complete();
        });
    }
}
