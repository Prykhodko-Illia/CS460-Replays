namespace DungeonGame.Core;

/// <summary>What layers and game code may ask of the running application.</summary>
public interface IApplication
{
    /// <summary>Puts <paramref name="layer"/> on top of the stack and attaches it.</summary>
    void PushLayer(ILayer layer);

    /// <summary>The currently active (top) layer, or <c>null</c> if there is none.</summary>
    ILayer? GetLayer();

    /// <summary>Removes the top layer, detaches it and returns it.</summary>
    ILayer PopLayer();

    /// <summary>Offers <paramref name="e"/> to the layers, starting at the top.</summary>
    void RaiseEvent(Event e);

    /// <summary>Asks for the top layer to be redrawn before the next key is read.</summary>
    void RequestRender();

    /// <summary>Runs the main loop until <see cref="Stop"/> is called.</summary>
    void Run();

    /// <summary>Asks the main loop to finish after the current step.</summary>
    void Stop();
}
