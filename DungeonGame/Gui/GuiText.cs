namespace DungeonGame.Gui;

/// <summary>
/// Raylib's default font has only ASCII: other characters would show as '?'. The few symbols the game's texts use
/// are drawn as ASCII look-alikes instead.
/// </summary>
public static class GuiText
{
    public static string Ascii(string text) => text
        .Replace('★', '*')
        .Replace('✓', '+')
        .Replace('✗', '-')
        .Replace('·', '.')
        .Replace('→', '>')
        .Replace('←', '<')
        .Replace('↑', '^')
        .Replace('↓', 'v');
}
