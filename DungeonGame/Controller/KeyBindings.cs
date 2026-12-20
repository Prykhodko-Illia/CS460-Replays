using System.Diagnostics;
using DungeonGame.Controller.Actions;
using DungeonGame.Core;
using DungeonGame.Views;

namespace DungeonGame.Controller;

/// <summary>A key, the action it triggers, and the text shown for it in key hints and help.</summary>
public sealed record KeyBinding(Key Key, IAction Action, string Description);

/// <summary>
/// The keys of one screen. Each key can be bound once. Views get only <see cref="Hints"/>: which keys exist
/// and what they do, never the actions. Every action run through <see cref="Execute"/> is reported to
/// <paramref name="observer"/> (the log), with its result and how long it took.
/// </summary>
/// <param name="screen">The screen's name, for help and the log.</param>
public sealed class KeyBindings(string screen, IActionObserver observer)
{
    private readonly List<KeyBinding> bindings = new();
    private readonly List<KeyHint> hints = new();

    public string Screen { get; } = !string.IsNullOrWhiteSpace(screen) ? screen : throw new ArgumentException("A screen name is required.", nameof(screen));

    /// <summary>In the order they were bound.</summary>
    public IReadOnlyList<KeyBinding> All => bindings;

    /// <summary>
    /// The keys and their descriptions, in the order they were bound. The same list grows with later
    /// <see cref="Bind"/> calls, so a view holding it also shows keys bound after it was made (e.g. H).
    /// </summary>
    public IReadOnlyList<KeyHint> Hints => hints;

    /// <exception cref="InvalidOperationException"><paramref name="key"/> is already bound.</exception>
    public KeyBindings Bind(Key key, IAction action, string description)
    {
        ArgumentNullException.ThrowIfNull(action);
        ArgumentException.ThrowIfNullOrEmpty(description);
        if (Find(key) is not null)
            throw new InvalidOperationException($"{key} is already bound.");
        bindings.Add(new KeyBinding(key, action, description));
        hints.Add(new KeyHint(key, description));
        return this;
    }

    /// <summary>The binding for <paramref name="key"/>, or <c>null</c> if the key is unbound.</summary>
    public KeyBinding? Find(Key key) => bindings.FirstOrDefault(binding => binding.Key == key);

    /// <summary>Runs the action bound to <paramref name="key"/> and reports it; <c>null</c> if the key is unbound.</summary>
    public ActionResult? Execute(Key key)
    {
        if (Find(key) is not { } binding)
            return null;
        var clock = Stopwatch.StartNew();
        var result = binding.Action.Execute();
        observer.Handled(Screen, binding, result, clock.Elapsed);
        return result;
    }
}
