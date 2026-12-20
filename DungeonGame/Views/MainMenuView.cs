using DungeonGame.Core;
using DungeonGame.Messages;

namespace DungeonGame.Views;

/// <summary>The first screen: the menu keys and the menu's own messages (e.g. "No game to resume.").</summary>
public sealed class MainMenuView(ITextScreen screen, MessageLog messages, IReadOnlyList<KeyHint> keys) : IView
{
    public void Render()
    {
        screen.Clear();
        screen.WriteLine("Dungeon");
        screen.WriteLine();

        foreach (var key in keys)
            screen.WriteLine($"  {key.KeyName}  {key.Description}");
        screen.WriteLine();

        foreach (var message in messages.Lines)
            screen.WriteLine($"> {MessageText.Format(message)}");
    }
}
