namespace DungeonGame.Core;

/// <summary>
/// One screen of the game (map, inventory, help, ...).
/// Layers live in a <see cref="LayerStack"/>. Only the top one is updated and rendered.
/// Events start at the top; a layer tells event kinds apart in <see cref="OnEvent"/>,
/// usually with an <see cref="EventDispatcher"/>.
/// </summary>
public interface ILayer
{
    /// <summary>
    /// If <c>true</c>, an event this layer does not mark handled is passed on to the layer below.
    /// Default: <c>false</c>, the event stops here.
    /// </summary>
    bool IsTransitive => false;

    /// <summary>Called once, right after the layer is pushed onto the stack.</summary>
    void OnAttach();

    /// <summary>Called once, right after the layer is popped off the stack.</summary>
    void OnDetach();

    /// <summary>Receives an event raised through <see cref="IApplication.RaiseEvent"/>.</summary>
    void OnEvent(Event e);

    /// <summary>Advances the layer's logic. Called every loop iteration while this layer is on top.</summary>
    void OnUpdate();

    /// <summary>
    /// Draws the layer; a layer knows its own drawing target. Called after <see cref="OnUpdate"/>, when a render
    /// was requested (<see cref="IApplication.RequestRender"/>, or the layer was pushed / uncovered by a pop),
    /// or on every frame if the <see cref="IPlatform"/> renders every frame.
    /// </summary>
    void OnRender();
}
