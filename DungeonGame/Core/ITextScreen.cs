namespace DungeonGame.Core;

/// <summary>Text output a text-based layer draws into: the console, or text drawn in a graphical window.</summary>
public interface ITextScreen
{
    /// <summary>Starts a new frame at the top.</summary>
    void Clear();

    void Write(string text);

    void WriteLine(string text = "");
}
