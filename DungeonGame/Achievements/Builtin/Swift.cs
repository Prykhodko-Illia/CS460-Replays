using DungeonGame.Game;
using DungeonGame.Game.Events;

namespace DungeonGame.Achievements.Builtin;

public sealed class Swift : Achievement
{
    private const int Turns = 25;

    public override string Name => "Swift";

    public override string Condition => "Win a game in 25 turns or fewer";

    protected override void Subscribe(GameEvents events) => events.Subscribe<GameEnded>(e =>
    {
        if (e.Result == GameStatus.Victory && Game.Turns.TurnNumber <= Turns)
            Unlock();
    });
}
