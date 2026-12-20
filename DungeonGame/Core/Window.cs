namespace DungeonGame.Core;

/// <summary>
/// The console the game runs in: text output for layers to render into, and key input
/// for the main loop. Keys are not echoed: in GameMode a key press prints nothing.
/// As a platform it draws only when asked and waits for one key at a time.
/// </summary>
public sealed class Window : IPlatform, ITextScreen
{
    private readonly Func<KeyEvent?> readKey;
    private readonly TextWriter output;
    private readonly Action clear;

    /// <summary>Real console. Falls back to reading characters when input is redirected (piped).</summary>
    public Window()
        : this(Console.IsInputRedirected ? FromReader(Console.In) : FromConsole(), Console.Out, ClearConsole)
    {
    }

    /// <summary>Reads keys from characters of <paramref name="input"/>; for tests and scripted runs. Never clears.</summary>
    public Window(TextReader input, TextWriter output)
        : this(FromReader(input ?? throw new ArgumentNullException(nameof(input))), output, () => { })
    {
    }

    private Window(Func<KeyEvent?> readKey, TextWriter output, Action clear)
    {
        ArgumentNullException.ThrowIfNull(output);
        this.readKey = readKey;
        this.output = output;
        this.clear = clear;
    }

    /// <summary>Clears the screen before a new frame (no-op when output is redirected).</summary>
    public void Clear() => clear();

    public void Write(string text) => output.Write(text);

    public void WriteLine(string text = "") => output.WriteLine(text);

    /// <summary>Blocks until a key is pressed; <c>null</c> if input has ended.</summary>
    public KeyEvent? ReadKey() => readKey();

    public bool RendersEveryFrame => false;

    public void BeginFrame() { }

    public void EndFrame() { }

    /// <summary>Blocks for one key.</summary>
    public IReadOnlyList<KeyEvent>? ReadKeys() => ReadKey() is { } key ? [key] : null;

    private static void ClearConsole()
    {
        if (!Console.IsOutputRedirected)
            Console.Clear();
    }

    private static Func<KeyEvent?> FromConsole() => () =>
    {
        var info = Console.ReadKey(intercept: true);
        return new KeyEvent(ToKey(info.Key), info.KeyChar);
    };

    private static Func<KeyEvent?> FromReader(TextReader reader) => () =>
    {
        int c;
        do c = reader.Read();
        while (c == '\r'); // "\r\n" line endings: treat as a single Enter
        return c < 0 ? null : new KeyEvent(ToKey((char)c), (char)c);
    };

    private static Key ToKey(ConsoleKey key) => key switch
    {
        >= ConsoleKey.A and <= ConsoleKey.Z => Key.A + (key - ConsoleKey.A),
        >= ConsoleKey.D0 and <= ConsoleKey.D9 => Key.D0 + (key - ConsoleKey.D0),
        >= ConsoleKey.NumPad0 and <= ConsoleKey.NumPad9 => Key.D0 + (key - ConsoleKey.NumPad0),
        ConsoleKey.Spacebar => Key.Space,
        ConsoleKey.Enter => Key.Enter,
        ConsoleKey.Backspace => Key.Backspace,
        ConsoleKey.Escape => Key.Escape,
        ConsoleKey.UpArrow => Key.ArrowUp,
        ConsoleKey.DownArrow => Key.ArrowDown,
        ConsoleKey.LeftArrow => Key.ArrowLeft,
        ConsoleKey.RightArrow => Key.ArrowRight,
        _ => Key.Unknown,
    };

    private static Key ToKey(char c) => c switch
    {
        >= 'a' and <= 'z' => Key.A + (c - 'a'),
        >= 'A' and <= 'Z' => Key.A + (c - 'A'),
        >= '0' and <= '9' => Key.D0 + (c - '0'),
        ' ' => Key.Space,
        '\n' => Key.Enter,
        '\b' or (char)127 => Key.Backspace,
        (char)27 => Key.Escape,
        _ => Key.Unknown,
    };
}
