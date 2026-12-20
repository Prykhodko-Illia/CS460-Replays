using DungeonGame.Core;
using DungeonGame.Game;
using DungeonGame.Views.State;

namespace DungeonGame.Views;

/// <summary>The result of a finished game: victory or defeat, the turn it ended on and the last messages.</summary>
public sealed class GameOverView(ITextScreen screen, GameSession session, IReadOnlyList<KeyHint> keys, MessageSlot error) : IView
{
    public void Render()
    {
        screen.Clear();
        screen.WriteLine(session.State.Status switch
        {
            GameStatus.Victory => "Victory! Every enemy is defeated.",
            GameStatus.Defeat => "Defeat. You have died.",
            _ => "The game goes on.",
        });
        screen.WriteLine();

        screen.WriteLine($"Turn: {session.Turns.TurnNumber}     Seed: {session.Seed}");
        screen.WriteLine();

        foreach (var message in session.Messages.Lines)
            screen.WriteLine($"> {MessageText.Format(message)}");
        screen.WriteLine();

        if (error.Current is { } current)
            screen.WriteLine($"> {MessageText.Format(current)}");
        screen.WriteLine(KeyHint.Line(keys));
    }
}
