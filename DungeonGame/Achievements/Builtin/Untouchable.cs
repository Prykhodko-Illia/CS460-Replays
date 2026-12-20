using DungeonGame.Game;
using DungeonGame.Game.Events;

namespace DungeonGame.Achievements.Builtin;

public sealed class Untouchable : Achievement
{
    public override string Name => "Untouchable";

    public override string Condition => "Win a game without losing any health";

    protected override void Subscribe(GameEvents events)
    {
        events.Subscribe<PlayerDamaged>(e =>
        {
            if (e.Damage > 0)
                SetCount("health lost", 1);
        });
        events.Subscribe<GameEnded>(e =>
        {
            if (e.Result == GameStatus.Victory && Count("health lost") == 0)
                Unlock();
        });
    }
}
