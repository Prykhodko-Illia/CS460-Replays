using DungeonGame.Controller.Actions;
using DungeonGame.Core;
using DungeonGame.Game;
using DungeonGame.Game.Saves;
using DungeonGame.Messages;
using DungeonGame.Views;
using DungeonGame.Views.State;

namespace DungeonGame.Controller.Screens;

/// <summary>
/// The save and load prompts: a name is typed, Enter saves or loads, Backspace erases, Esc cancels.
/// No H here: every letter is part of the name.
/// </summary>
public sealed class PromptScreen(IScreens views, NavigationHandler navigation, IActionObserver actions)
{
    private const int DeveloperInputLength = 60;

    /// <param name="messages">Where "Game saved" goes: the log of the screen the prompt is opened from.</param>
    public ILayer Save(MessageLog messages)
    {
        var input = new TextInput(GameSerializer.MaxNameLength);
        return Create("Save as", input, new SaveGameAction(navigation, input), "Save", messages);
    }

    public ILayer Load(MessageLog messages)
    {
        var input = new TextInput(GameSerializer.MaxNameLength);
        return Create("Load", input, new LoadGameAction(navigation, input), "Load", messages);
    }

    /// <summary>The developer prompt (<c>--dev</c>): a command is typed, Enter plays it on <paramref name="session"/>.</summary>
    public ILayer Developer(GameSession session, DeveloperCommandParser parser)
    {
        var input = new TextInput(DeveloperInputLength);
        var keys = new KeyBindings("Developer prompt", actions)
            .Bind(Key.Enter, new DeveloperCommandAction(navigation, session, input, parser), "Run")
            .Bind(Key.Backspace, new EraseAction(input), "Erase")
            .Bind(Key.Escape, new CloseLayerAction(navigation), "Cancel");
        var error = new MessageSlot();
        return new ScreenLayer(
            new TextInputController(keys, input, error, session.Messages),
            views.DeveloperPrompt(session, parser.Usages, input, keys.Hints, error));
    }

    private ILayer Create(string prompt, TextInput input, IAction submit, string submitName, MessageLog messages)
    {
        var keys = new KeyBindings($"{prompt} prompt", actions)
            .Bind(Key.Enter, submit, submitName)
            .Bind(Key.Backspace, new EraseAction(input), "Erase")
            .Bind(Key.Escape, new CloseLayerAction(navigation), "Cancel");
        var error = new MessageSlot();
        return new ScreenLayer(
            new TextInputController(keys, input, error, messages),
            views.TextInput(prompt, navigation.ListSaves, input, keys.Hints, error));
    }
}
