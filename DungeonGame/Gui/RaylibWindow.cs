using DungeonGame.Core;
using Raylib_cs;

namespace DungeonGame.Gui;

/// <summary>
/// The graphical window (Raylib). As a platform it draws every frame and reports the keys pressed since the
/// last frame. Esc is a game key here, not "close the window". Must exist before any texture is loaded.
/// </summary>
public sealed class RaylibWindow : IPlatform, IDisposable
{
    public const int Width = 1280;
    public const int Height = 720;

    public RaylibWindow(string title)
    {
        Raylib.SetTraceLogLevel(TraceLogLevel.Warning);
        Raylib.InitWindow(Width, Height, title);
        Raylib.SetExitKey(KeyboardKey.Null);
        Raylib.SetTargetFPS(60);
    }

    public bool RendersEveryFrame => true;

    public void BeginFrame()
    {
        Raylib.BeginDrawing();
        Raylib.ClearBackground(Color.Black);
    }

    public void EndFrame() => Raylib.EndDrawing();

    /// <summary>Keys the game does not know (Shift, F1, ...) are left out: they are not "unknown key" errors.</summary>
    public IReadOnlyList<KeyEvent>? ReadKeys()
    {
        if (Raylib.WindowShouldClose())
            return null;

        var keys = new List<KeyEvent>();
        for (var pressed = Raylib.GetKeyPressed(); pressed != 0; pressed = Raylib.GetKeyPressed())
            if (ToKey((KeyboardKey)pressed) is var key and not Key.Unknown)
                keys.Add(new KeyEvent(key, CharacterOf(key)));
        return keys;
    }

    public void Dispose() => Raylib.CloseWindow();

    private static Key ToKey(KeyboardKey key) => key switch
    {
        >= KeyboardKey.A and <= KeyboardKey.Z => Key.A + (key - KeyboardKey.A),
        >= KeyboardKey.Zero and <= KeyboardKey.Nine => Key.D0 + (key - KeyboardKey.Zero),
        >= KeyboardKey.Kp0 and <= KeyboardKey.Kp9 => Key.D0 + (key - KeyboardKey.Kp0),
        KeyboardKey.Space => Key.Space,
        KeyboardKey.Enter or KeyboardKey.KpEnter => Key.Enter,
        KeyboardKey.Backspace => Key.Backspace,
        KeyboardKey.Escape => Key.Escape,
        KeyboardKey.Up => Key.ArrowUp,
        KeyboardKey.Down => Key.ArrowDown,
        KeyboardKey.Left => Key.ArrowLeft,
        KeyboardKey.Right => Key.ArrowRight,
        _ => Key.Unknown,
    };

    // The character a key types, for text input (save names): letters in lower case.
    private static char CharacterOf(Key key) => key switch
    {
        >= Key.A and <= Key.Z => (char)('a' + (key - Key.A)),
        >= Key.D0 and <= Key.D9 => (char)('0' + (key - Key.D0)),
        Key.Space => ' ',
        Key.Enter => '\n',
        Key.Backspace => '\b',
        Key.Escape => (char)27,
        _ => '\0',
    };
}
