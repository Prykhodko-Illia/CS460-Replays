using DungeonGame.Game;
using DungeonGame.Game.Events;

namespace DungeonGame.Achievements.Builtin;

public sealed class LastBreath : Achievement
{
    private const int MaxHealth = 10;

    public override string Name => "Last Breath";

    public override string Condition => "Win a game with 10 health or less";

    protected override void Subscribe(GameEvents events) => events.Subscribe<GameEnded>(e =>
    {
        if (e.Result == GameStatus.Victory && Game.Player.Health <= MaxHealth)
            Unlock();
    });
}
