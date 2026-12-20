using DungeonGame.Core;
using DungeonGame.Replays;
using DungeonGame.Views.State;

namespace DungeonGame.Views;

/// <summary>The words for a watched replay, the same in both interfaces.</summary>
public static class ReplayText
{
    public static IReadOnlyList<string> Lines(ReplayPosition position, MessageSlot error)
    {
        var lines = new List<string>
        {
            $"Replay {position.ReplayId}: step {position.Step} of {position.Commands}" +
            (position.LastStep < position.Commands ? $" (steps after {position.LastStep} cannot be reached)" : ""),
        };
        if (position.Verdict is { } verdict)
            lines.Add(MessageText.Format(verdict));
        if (error.Current is { } message)
            lines.Add($"> {MessageText.Format(message)}");
        return lines;
    }
}

/// <summary>A view made anew for every render, e.g. the map of whichever game a watched replay is at.</summary>
public sealed class CurrentView(Func<IView> current) : IView
{
    public void Render() => current().Render();
}

/// <summary>Typing the step to jump to; both interfaces show it as text.</summary>
public sealed class StepPromptView(ITextScreen screen, Func<ReplayPosition> position, TextInput input, IReadOnlyList<KeyHint> keys, MessageSlot error) : IView
{
    public void Render()
    {
        var at = position();
        screen.Clear();
        screen.WriteLine($"Go to step (0 to {at.LastStep}): {input.Text}_");
        screen.WriteLine();
        screen.WriteLine($"Replay {at.ReplayId}, now at step {at.Step} of {at.Commands}.");
        screen.WriteLine();
        if (error.Current is { } message)
            screen.WriteLine($"> {MessageText.Format(message)}");
        screen.WriteLine(KeyHint.Line(keys));
    }
}
