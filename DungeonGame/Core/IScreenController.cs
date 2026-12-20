namespace DungeonGame.Core;

/// <summary>The input half of a screen: decides what a key does. It never draws.</summary>
public interface IScreenController
{
    /// <summary>The screen has just been opened (pushed on the layer stack).</summary>
    void OnAttach() { }

    void OnKey(KeyEvent key);
}
