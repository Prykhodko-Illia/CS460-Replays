using DungeonGame.Game;
using DungeonGame.Game.Events;
using DungeonGame.Game.Objects;
using DungeonMapStarter;

namespace DungeonGame.Quests.Builtin;

/// <summary>Counts items picked up from the map; items received as rewards are not picked up.</summary>
public sealed class Collector : Quest
{
    private static readonly (string Name, Func<Item, bool> Is)[] Kinds =
    [
        ("potion", item => item is Potion),
        ("scroll", item => item is Scroll),
        ("sword", item => item is Weapon),
    ];

    public override string Name => "Collector";

    public override string Goal => "Pick up a potion, a scroll and a sword (in any order)";

    public override Reward Reward { get; } = new ItemReward(ItemKind.FireScroll);

    protected override string Progress =>
        string.Join(", ", Kinds.Select(kind => $"{kind.Name} {(Count(kind.Name) > 0 ? "✓" : "✗")}"));

    /// <summary>A kind not picked up yet is no longer on the map.</summary>
    protected override bool IsImpossible =>
        Kinds.Any(kind => Count(kind.Name) == 0 && !Game.Map.Objects.OfType<Item>().Any(kind.Is));

    protected override void Subscribe(QuestEvents events) =>
        events.Subscribe<ItemsCollected>(e =>
        {
            foreach (var kind in Kinds.Where(kind => e.Items.Any(kind.Is)))
                SetCount(kind.Name, 1);
            if (Kinds.All(kind => Count(kind.Name) > 0))
                Complete();
        });
}
