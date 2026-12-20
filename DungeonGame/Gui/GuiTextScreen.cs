using DungeonGame.Core;
using Raylib_cs;

namespace DungeonGame.Gui;

/// <summary>
/// Text lines drawn in the window, top to bottom, for the screens that are text in the window too
/// (menu, help, inventory, game over, text input, achievements, quests). Raylib's default font has only ASCII:
/// the symbols the texts use are drawn as ASCII (<see cref="GuiText"/>).
/// </summary>
public sealed class GuiTextScreen : ITextScreen
{
    private const int Margin = 24;
    private const int FontSize = 20;
    private const int LineHeight = 26;

    private int x = Margin;
    private int y = Margin;

    public void Clear()
    {
        x = Margin;
        y = Margin;
    }

    public void Write(string text)
    {
        text = GuiText.Ascii(text);
        Raylib.DrawText(text, x, y, FontSize, Color.RayWhite);
        x += Raylib.MeasureText(text, FontSize);
    }

    public void WriteLine(string text = "")
    {
        Write(text);
        x = Margin;
        y += LineHeight;
    }
}
