namespace DungeonGame.Core;

/// <summary>
/// Where an <see cref="Application"/> runs: decides the rhythm of its main loop, frames the drawing of the
/// top layer and delivers keys. The console draws only when asked and waits for one key; a graphical window
/// draws every frame and reports the keys pressed since the last frame.
/// </summary>
public interface IPlatform
{
    /// <summary>Whether the top layer is drawn on every loop step, not only after <see cref="IApplication.RequestRender"/>.</summary>
    bool RendersEveryFrame { get; }

    /// <summary>Called before the top layer draws itself.</summary>
    void BeginFrame();

    /// <summary>Called after the top layer has drawn itself.</summary>
    void EndFrame();

    /// <summary>The keys pressed since the last call (may be none); <c>null</c> once input has ended or the window was closed.</summary>
    IReadOnlyList<KeyEvent>? ReadKeys();
}
