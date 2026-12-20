using DungeonGame.Logging;

namespace DungeonGame;

/// <summary>
/// The command line, read once in <c>Program</c>:
/// <c>[--ui console|gui] [--log &lt;file&gt;] [--log-level debug|info|warning|error] [--no-analytics]
/// [--analytics-file &lt;file&gt;] [--seed &lt;n&gt;] [--replay &lt;file or id&gt;] [--replay-store file|http]
/// [--replay-url &lt;url&gt;] [--snapshot-interval &lt;n&gt;] [--dev] [seed]</c>.
/// </summary>
public sealed record StartupOptions(
    string Ui = "console",
    int? Seed = null,
    string? LogFile = null,
    LogLevel LogLevel = LogLevel.Info,
    bool NoAnalytics = false,
    string? AnalyticsFile = null,
    string? ReplayFile = null,
    bool Developer = false,
    string ReplayStore = "file",
    string ReplayUrl = "http://localhost:5080",
    int SnapshotInterval = 10)
{
    public bool IsGui => Ui == "gui";

    /// <summary>Replays go to the replay server (<see cref="ReplayUrl"/>) rather than to files.</summary>
    public bool IsHttpReplayStore => ReplayStore == "http";

    /// <returns>The options, or <c>null</c> with <paramref name="error"/> saying what is wrong.</returns>
    public static StartupOptions? Parse(IReadOnlyList<string> args, out string? error)
    {
        var options = new StartupOptions();
        error = null;
        for (var i = 0; i < args.Count; i++)
        {
            var hasValue = i + 1 < args.Count;
            switch (args[i])
            {
                case "--ui" when hasValue:
                    options = options with { Ui = args[++i] };
                    break;
                case "--log" when hasValue:
                    options = options with { LogFile = args[++i] };
                    break;
                case "--log-level" when hasValue:
                    if (!Log.TryParseLevel(args[++i], out var level))
                    {
                        error = $"Unknown log level '{args[i]}'. Use debug, info, warning or error.";
                        return null;
                    }
                    options = options with { LogLevel = level };
                    break;
                case "--no-analytics":
                    options = options with { NoAnalytics = true };
                    break;
                case "--analytics-file" when hasValue:
                    options = options with { AnalyticsFile = args[++i] };
                    break;
                case "--seed" when hasValue:
                    if (!int.TryParse(args[++i], out var fixedSeed))
                    {
                        error = $"A seed is a whole number, not '{args[i]}'.";
                        return null;
                    }
                    options = options with { Seed = fixedSeed };
                    break;
                case "--dev":
                    options = options with { Developer = true };
                    break;
                case "--replay" when hasValue:
                    options = options with { ReplayFile = args[++i] };
                    break;
                case "--replay-store" when hasValue:
                    options = options with { ReplayStore = args[++i] };
                    break;
                case "--replay-url" when hasValue:
                    options = options with { ReplayUrl = args[++i] };
                    break;
                case "--snapshot-interval" when hasValue:
                    if (!int.TryParse(args[++i], out var interval) || interval < 1)
                    {
                        error = $"--snapshot-interval is a whole number from 1, not '{args[i]}'.";
                        return null;
                    }
                    options = options with { SnapshotInterval = interval };
                    break;
                case "--replay-store" or "--replay-url" or "--snapshot-interval":
                    error = $"{args[i]} needs a value.";
                    return null;
                default:
                    if (int.TryParse(args[i], out var seed))
                        options = options with { Seed = seed };
                    break;
            }
        }
        if (options.Ui is not ("console" or "gui"))
        {
            error = $"Unknown interface '{options.Ui}'. Use --ui console or --ui gui.";
            return null;
        }
        if (options.ReplayStore is not ("file" or "http"))
        {
            error = $"Unknown replay store '{options.ReplayStore}'. Use --replay-store file or --replay-store http.";
            return null;
        }
        if (!Uri.TryCreate(options.ReplayUrl, UriKind.Absolute, out var url) || url.Scheme is not ("http" or "https"))
        {
            error = $"'{options.ReplayUrl}' is not an http or https address for --replay-url.";
            return null;
        }
        return options;
    }
}
