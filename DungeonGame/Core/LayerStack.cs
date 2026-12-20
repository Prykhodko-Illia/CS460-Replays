namespace DungeonGame.Core;

/// <summary>
/// Ordered collection of screens. Pure container: it does not call layer
/// lifecycle methods — <see cref="Application"/> does.
/// </summary>
public sealed class LayerStack
{
    private readonly Stack<ILayer> layers = new();

    public int Count => layers.Count;

    /// <summary>The active layer, or <c>null</c> when the stack is empty.</summary>
    public ILayer? Top => layers.TryPeek(out var layer) ? layer : null;

    public void Push(ILayer layer)
    {
        ArgumentNullException.ThrowIfNull(layer);
        layers.Push(layer);
    }

    /// <exception cref="InvalidOperationException">The stack is empty.</exception>
    public ILayer Pop() => layers.Pop();

    /// <summary>
    /// Copy of the layers, top first. A copy so that layers may push/pop
    /// while the caller is iterating over it.
    /// </summary>
    public IReadOnlyList<ILayer> TopToBottom() => layers.ToArray();
}
