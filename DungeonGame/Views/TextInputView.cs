using DungeonGame.Core;
using DungeonGame.Views.State;

namespace DungeonGame.Views;

/// <summary>Typing a line of text, e.g. a save name: the prompt with what is typed so far, then the existing saves.</summary>
public sealed class TextInputView(
    ITextScreen screen,
    string prompt,
    Func<SaveListing> saves,
    TextInput input,
    IReadOnlyList<KeyHint> keys,
    MessageSlot error) : IView
{
    public void Render()
    {
        screen.Clear();
        screen.WriteLine($"{prompt}: {input.Text}_");
        screen.WriteLine();

        var listing = saves();
        screen.WriteLine(listing switch
        {
            { Error: { } reason } => $"Can't read the saves: {reason}",
            { Names.Count: > 0 } => $"Saves: {string.Join(", ", listing.Names)}",
            _ => "No saves yet.",
        });
        screen.WriteLine();

        if (error.Current is { } message)
            screen.WriteLine($"> {MessageText.Format(message)}");
        screen.WriteLine(KeyHint.Line(keys));
    }
}
