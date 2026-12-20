using DungeonGame.Core;
using DungeonGame.Game;
using DungeonGame.Views.State;

namespace DungeonGame.Views;

/// <summary>Typing a developer command (<c>--dev</c>): the prompt, the player's position, and how each command is typed.</summary>
public sealed class DeveloperPromptView(
    ITextScreen screen,
    GameSession session,
    IReadOnlyList<string> usages,
    TextInput input,
    IReadOnlyList<KeyHint> keys,
    MessageSlot error) : IView
{
    public void Render()
    {
        screen.Clear();
        screen.WriteLine($"Developer command: {input.Text}_");
        screen.WriteLine();
        var position = session.Player.Position;
        screen.WriteLine($"You are at ({position.X}, {position.Y}); the map is {session.Map.Width} x {session.Map.Height}.");
        screen.WriteLine("Developer commands cost no AP. A game where one is used unlocks no achievements.");
        screen.WriteLine();
        foreach (var usage in usages)
            screen.WriteLine($"  {usage}");
        screen.WriteLine();

        if (error.Current is { } message)
            screen.WriteLine($"> {MessageText.Format(message)}");
        screen.WriteLine(KeyHint.Line(keys));
    }
}
