using DungeonGame.Core;
using DungeonGame.Views.State;

namespace DungeonGame.Views;

/// <summary>Opened with H over any screen: lists that screen's keys, each with its description.</summary>
public sealed class HelpView(ITextScreen screen, string screenName, IReadOnlyList<KeyHint> screenKeys, IReadOnlyList<KeyHint> keys, MessageSlot error)
    : IView
{
    private const int KeyWidth = 7;

    public void Render()
    {
        screen.Clear();
        screen.WriteLine($"Help: {screenName}");
        screen.WriteLine();

        foreach (var key in screenKeys)
            screen.WriteLine($"  {key.KeyName.PadRight(KeyWidth)}{key.Description}");
        screen.WriteLine();

        if (error.Current is { } message)
            screen.WriteLine($"> {MessageText.Format(message)}");
        screen.WriteLine(KeyHint.Line(keys));
    }
}
