using DungeonGame.Core;
using DungeonGame.Game;
using DungeonGame.Messages;
using DungeonGame.Views.State;

namespace DungeonGame.Controller;

/// <summary>
/// The map and inventory screens: a key runs its action; an action's own message (from the controller side,
/// e.g. "Nothing selected") goes to the game's log, as does an unknown key. Game actions write their messages
/// themselves (<see cref="GameHandler"/>). The end of the game is not checked here: the navigation listens for it.
/// </summary>
public sealed class GameScreenController(KeyBindings bindings, GameSession session) : IScreenController
{
    public void OnKey(KeyEvent key)
    {
        if (bindings.Execute(key.Key) is not { } result)
            session.Messages.Add(new UnknownKey());
        else if (result.Message is { } message)
            session.Messages.Add(message);
    }
}

/// <summary>The main menu: an action's message, or an unknown key, goes to the menu's own log.</summary>
public sealed class MenuController(KeyBindings bindings, MessageLog messages) : IScreenController
{
    public void OnKey(KeyEvent key)
    {
        if (bindings.Execute(key.Key) is not { } result)
            messages.Add(new UnknownKey());
        else if (result.Message is { } message)
            messages.Add(message);
    }
}

/// <summary>
/// A screen with only a key or two (help, game over): an unbound key shows <paramref name="unknownKey"/> on the
/// screen itself; opening the screen clears it.
/// </summary>
public sealed class DialogController(KeyBindings bindings, MessageSlot error, Message unknownKey) : IScreenController
{
    public void OnAttach() => error.Clear();

    public void OnKey(KeyEvent key)
    {
        if (bindings.Execute(key.Key) is null)
            error.Set(unknownKey);
    }
}

/// <summary>
/// Typing a line of text, e.g. a save name: an unbound printable key is typed into <paramref name="input"/>;
/// the bound keys (Enter, Backspace, Esc) run actions. A refused action's message stays on the prompt; a
/// successful one goes to <paramref name="messages"/>, the log of the screen the prompt was opened from.
/// Every opening starts with an empty line.
/// </summary>
public sealed class TextInputController(KeyBindings bindings, TextInput input, MessageSlot error, MessageLog messages)
    : IScreenController
{
    public void OnAttach()
    {
        input.Clear();
        error.Clear();
    }

    public void OnKey(KeyEvent key)
    {
        if (bindings.Execute(key.Key) is { } result)
        {
            error.Set(result.Success ? null : result.Message);
            if (result is { Success: true, Message: { } message })
                messages.Add(message);
        }
        else if (!char.IsControl(key.Character))
            input.Append(key.Character);
    }
}
