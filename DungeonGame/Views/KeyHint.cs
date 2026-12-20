using DungeonGame.Core;

namespace DungeonGame.Views;

/// <summary>A key a screen accepts and what it does: what views show as hints and help. No action attached.</summary>
public sealed record KeyHint(Key Key, string Description)
{
    public string KeyName => Key switch
    {
        Key.Escape => "Esc",
        Key.ArrowLeft => "<-",
        Key.ArrowRight => "->",
        Key.ArrowUp => "Up",
        Key.ArrowDown => "Down",
        >= Key.D0 and <= Key.D9 => ((int)(Key - Key.D0)).ToString(), // digits: "1", not "D1"
        _ => Key.ToString(),
    };

    /// <summary>All hints on one line, e.g. <c>Q Rotate left   E Rotate right</c>.</summary>
    public static string Line(IEnumerable<KeyHint> hints) =>
        string.Join("   ", hints.Select(hint => $"{hint.KeyName} {hint.Description}"));
}
