using DungeonGame.Game.Events;

namespace DungeonGame.Achievements.Builtin;

/// <summary>
/// For a slime that split into two small slimes, each small slime remembers its sibling; when one is defeated
/// after its sibling was, the slime and both small slimes are defeated. A slime that split into fewer (no free
/// tiles) cannot count.
/// </summary>
public sealed class SlimeTime : Achievement
{
    public override string Name => "Slime Time";

    public override string Condition => "Defeat a slime and both small slimes it split into";

    protected override void Subscribe(GameEvents events)
    {
        events.Subscribe<SlimeDivided>(e =>
        {
            if (e.Children.Count != 2)
                return;
            Ids($"sibling of {e.Children[0].Id}").Add(e.Children[1].Id);
            Ids($"sibling of {e.Children[1].Id}").Add(e.Children[0].Id);
        });
        events.Subscribe<EnemyDefeated>(e =>
        {
            var key = $"sibling of {e.Enemy.Id}";
            if (!HasIds(key))
                return;
            if (Ids(key).Any(Ids("defeated").Contains))
                Unlock();
            Ids("defeated").Add(e.Enemy.Id);
        });
    }
}
