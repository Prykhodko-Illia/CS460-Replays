namespace DungeonGame.Logging;

public enum LogLevel
{
    Debug,
    Info,
    Warning,
    Error,
}

/// <summary>Where log lines go: a file or the terminal. Writing may throw; <see cref="Log"/> catches it.</summary>
public interface ILogTarget
{
    void WriteLine(string line);
}

/// <summary>
/// The application's log: one per run, created in <c>Program</c> from the start-up options, given to the
/// composition root. Writes <c>HH:mm:ss.fff LEVEL text</c> lines of <see cref="Minimum"/> level and above.
/// A failure to write is swallowed (and remembered in <see cref="HasFailed"/>): the log never stops the game.
/// Safe to use from several threads (analytics sends in the background).
/// </summary>
public sealed class Log(ILogTarget target, LogLevel minimum, TimeProvider? clock = null)
{
    private readonly TimeProvider time = clock ?? TimeProvider.System;
    private readonly Lock writing = new();

    public LogLevel Minimum { get; } = minimum;

    /// <summary>Whether a line could not be written (the target refused it).</summary>
    public bool HasFailed { get; private set; }

    public bool IsEnabled(LogLevel level) => level >= Minimum;

    public void Write(LogLevel level, string text)
    {
        if (!IsEnabled(level))
            return;
        lock (writing)
        {
            try
            {
                target.WriteLine($"{time.GetLocalNow():HH:mm:ss.fff} {Label(level),-5} {text}");
            }
            catch (Exception)
            {
                HasFailed = true;
            }
        }
    }

    public void Debug(string text) => Write(LogLevel.Debug, text);

    public void Info(string text) => Write(LogLevel.Info, text);

    public void Warning(string text) => Write(LogLevel.Warning, text);

    public void Error(string text) => Write(LogLevel.Error, text);

    /// <summary><c>debug</c>, <c>info</c>, <c>warning</c> or <c>error</c>, as <c>--log-level</c> takes it.</summary>
    public static bool TryParseLevel(string text, out LogLevel level) =>
        Enum.TryParse(text, ignoreCase: true, out level) && Enum.IsDefined(level) && !int.TryParse(text, out _);

    private static string Label(LogLevel level) => level switch
    {
        LogLevel.Debug => "DEBUG",
        LogLevel.Info => "INFO",
        LogLevel.Warning => "WARN",
        _ => "ERROR",
    };
}

/// <summary>
/// Appends to a file: found or created on the first line, so a run that logs nothing creates nothing. Every
/// line is flushed at once, so a crash loses nothing. If the file cannot be opened, the next line tries again.
/// </summary>
public sealed class FileLogTarget(string path) : ILogTarget, IDisposable
{
    private StreamWriter? writer;

    public string Path { get; } = path;

    public void WriteLine(string line)
    {
        writer ??= new StreamWriter(new FileStream(Path, FileMode.Append, FileAccess.Write, FileShare.Read)) { AutoFlush = true };
        writer.WriteLine(line);
    }

    public void Dispose() => writer?.Dispose();
}

/// <summary>Writes to the terminal (standard error), e.g. for the window interface, whose terminal is otherwise unused.</summary>
public sealed class TerminalLogTarget : ILogTarget
{
    public void WriteLine(string line) => Console.Error.WriteLine(line);
}
