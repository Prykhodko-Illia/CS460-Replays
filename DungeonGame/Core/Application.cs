namespace DungeonGame.Core;

/// <summary>
/// Generic part of every application: the platform, the stack of layers, and the main loop.
/// Knows nothing about the game; a concrete application (e.g. <c>GameApplication</c>) adds that.
/// Only the top layer is updated and rendered.
/// </summary>
public abstract class Application : IApplication
{
    private readonly IPlatform platform;
    private readonly LayerStack layerStack = new();
    private bool isRunning;
    private bool renderRequested;

    protected Application(IPlatform platform)
    {
        ArgumentNullException.ThrowIfNull(platform);
        this.platform = platform;
    }

    /// <summary>Puts <paramref name="layer"/> on top of the stack, attaches it, and requests a render.</summary>
    public void PushLayer(ILayer layer)
    {
        layerStack.Push(layer);
        layer.OnAttach();
        RequestRender();
    }

    /// <summary>The currently active (top) layer, or <c>null</c> if there is none.</summary>
    public ILayer? GetLayer() => layerStack.Top;

    /// <summary>Removes the top layer, detaches it, requests a render, and returns it.</summary>
    /// <exception cref="InvalidOperationException">There is no layer to pop.</exception>
    public ILayer PopLayer()
    {
        var layer = layerStack.Pop();
        layer.OnDetach();
        RequestRender();
        return layer;
    }

    /// <summary>
    /// Offers <paramref name="e"/> to the layers from top to bottom. The walk stops when a layer
    /// marks the event handled, or when the layer is not <see cref="ILayer.IsTransitive"/>.
    /// </summary>
    public void RaiseEvent(Event e)
    {
        ArgumentNullException.ThrowIfNull(e);
        foreach (var layer in layerStack.TopToBottom())
        {
            layer.OnEvent(e);
            if (e.IsHandled || !layer.IsTransitive)
                break;
        }
    }

    /// <summary>Asks for the top layer to be redrawn before the next key is read.</summary>
    public void RequestRender() => renderRequested = true;

    /// <summary>
    /// Main loop: update the top layer, render it if a render was requested (or on every frame, if the
    /// <see cref="IPlatform"/> says so), then raise the keys the platform delivers as <see cref="KeyEvent"/>s;
    /// every key requests a render.
    /// Runs until <see cref="Stop"/> is called, the last layer is popped, or input ends / the window closes.
    /// </summary>
    public void Run()
    {
        isRunning = true;
        RequestRender();
        while (isRunning && layerStack.Top is { } top)
        {
            top.OnUpdate();
            // Re-read the top: OnUpdate may have pushed or popped a layer.
            if ((renderRequested || platform.RendersEveryFrame) && layerStack.Top is { } visible)
            {
                renderRequested = false;
                platform.BeginFrame();
                visible.OnRender();
                platform.EndFrame();
            }

            if (!isRunning || layerStack.Top is null)
                break;

            var keys = platform.ReadKeys();
            if (keys is null) // input stream closed (e.g. Ctrl+D) or window closed
                break;
            foreach (var key in keys)
            {
                RaiseEvent(key);
                RequestRender(); // a key may have changed what the screen shows: the Model never asks for a redraw
            }
        }
        isRunning = false;
    }

    /// <summary>Asks the loop to finish after the current step.</summary>
    public void Stop() => isRunning = false;
}
