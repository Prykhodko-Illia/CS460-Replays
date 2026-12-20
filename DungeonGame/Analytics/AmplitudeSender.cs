using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using DungeonGame.Logging;

namespace DungeonGame.Analytics;

/// <summary>
/// Sends events to Amplitude's HTTP API in the background: <see cref="Enqueue"/> only puts the event in a queue,
/// so the game never waits for the network. A batch that fails (no network, timeout, 429, 5xx) is tried again
/// a few times, with pauses; a batch Amplitude rejects (400, 413) is dropped. What is still unsent at
/// <see cref="Dispose"/> is tried once more, for at most two seconds in all. Failures go to the log.
/// </summary>
public sealed class AmplitudeSender : IAnalyticsSender
{
    public static readonly Uri DefaultEndpoint = new("https://api2.amplitude.com/2/httpapi");

    /// <summary>Amplitude's free plan takes at most 10 events per request.</summary>
    private const int BatchSize = 10;

    private const int Attempts = 3;
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan ExitBudget = TimeSpan.FromSeconds(2);

    private readonly string apiKey;
    private readonly Log log;
    private readonly Uri endpoint;
    private readonly HttpClient http;
    private readonly TimeSpan retryPause;
    private readonly ConcurrentQueue<AnalyticsEvent> queue = new();
    private readonly SemaphoreSlim waiting = new(0);
    private readonly CancellationTokenSource stopping = new();
    private readonly Task worker;
    private volatile AnalyticsEvent[] sending = [];

    /// <param name="endpoint">Amplitude's by default; another one for tests.</param>
    /// <param name="retryPause">The first pause before a retry; it doubles (30 s after a 429).</param>
    public AmplitudeSender(string apiKey, Log log, Uri? endpoint = null, HttpMessageHandler? handler = null, TimeSpan? retryPause = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
        this.apiKey = apiKey;
        this.log = log;
        this.endpoint = endpoint ?? DefaultEndpoint;
        this.retryPause = retryPause ?? TimeSpan.FromSeconds(1);
        http = handler is null ? new HttpClient() : new HttpClient(handler);
        http.Timeout = Timeout.InfiniteTimeSpan; // each request has its own timeout
        worker = Task.Run(SendLoop);
    }

    public void Enqueue(AnalyticsEvent e)
    {
        queue.Enqueue(e);
        waiting.Release();
    }

    /// <summary>Stops the background sending and tries what is left once, for at most two seconds.</summary>
    public void Dispose()
    {
        var clock = Stopwatch.StartNew();
        stopping.Cancel();
        try
        {
            worker.Wait(ExitBudget);
        }
        catch (AggregateException)
        {
            // cancelled while pausing or sending: what it was sending is in `sending`
        }

        var left = sending.Concat(Drain()).ToList();
        var lost = 0;
        for (var i = 0; i < left.Count; i += BatchSize)
        {
            var batch = left.Skip(i).Take(BatchSize).ToList();
            var remaining = ExitBudget - clock.Elapsed;
            if (remaining <= TimeSpan.Zero || !worker.IsCompleted)
            {
                lost += batch.Count;
                continue;
            }
            using var timeout = new CancellationTokenSource(remaining);
            if (TrySend(batch, timeout.Token).GetAwaiter().GetResult() != Outcome.Sent)
                lost += batch.Count;
        }
        if (lost > 0)
            log.Warning($"analytics: {lost} events not sent at exit");
        http.Dispose();
    }

    private async Task SendLoop()
    {
        var token = stopping.Token;
        while (!token.IsCancellationRequested)
        {
            try
            {
                await waiting.WaitAsync(token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            var batch = Drain(BatchSize);
            if (batch.Length == 0)
                continue;
            sending = batch;
            if (!await SendWithRetries(batch, token))
                return; // stopping: Dispose tries `sending` once more
            sending = [];
        }
    }

    /// <returns><c>false</c> if stopping interrupted it before the batch was sent or given up.</returns>
    private async Task<bool> SendWithRetries(AnalyticsEvent[] batch, CancellationToken token)
    {
        var pause = retryPause;
        for (var attempt = 1; attempt <= Attempts; attempt++)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(RequestTimeout);
            var outcome = await TrySend(batch, timeout.Token);
            if (outcome is Outcome.Sent or Outcome.Rejected)
                return true;
            if (token.IsCancellationRequested)
                return false;
            if (attempt == Attempts)
                break;
            try
            {
                await Task.Delay(outcome == Outcome.Throttled ? TimeSpan.FromSeconds(30) : pause, token);
            }
            catch (OperationCanceledException)
            {
                return false;
            }
            pause *= 2;
        }
        log.Warning($"analytics: {batch.Length} events lost after {Attempts} attempts");
        return true;
    }

    private enum Outcome
    {
        Sent,
        Rejected,
        Throttled,
        Failed,
    }

    private async Task<Outcome> TrySend(IReadOnlyList<AnalyticsEvent> batch, CancellationToken token)
    {
        try
        {
            // A string body has a Content-Length (a JSON stream would be sent chunked).
            var json = JsonSerializer.Serialize(new { api_key = apiKey, events = batch }, AnalyticsEvent.Json);
            using var body = new StringContent(json, Encoding.UTF8, "application/json");
            using var response = await http.PostAsync(endpoint, body, token);
            switch (response.StatusCode)
            {
                case HttpStatusCode.OK:
                    log.Debug($"analytics: {batch.Count} events sent");
                    return Outcome.Sent;
                case HttpStatusCode.BadRequest or HttpStatusCode.RequestEntityTooLarge:
                    log.Warning($"analytics: Amplitude rejected {batch.Count} events ({(int)response.StatusCode}): {await response.Content.ReadAsStringAsync(CancellationToken.None)}");
                    return Outcome.Rejected;
                case HttpStatusCode.TooManyRequests:
                    log.Warning("analytics: throttled by Amplitude (429)");
                    return Outcome.Throttled;
                default:
                    log.Warning($"analytics: sending failed ({(int)response.StatusCode})");
                    return Outcome.Failed;
            }
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException)
        {
            log.Warning($"analytics: sending failed: {(e is OperationCanceledException ? "timed out" : e.Message)}");
            return Outcome.Failed;
        }
    }

    private AnalyticsEvent[] Drain(int max = int.MaxValue)
    {
        var taken = new List<AnalyticsEvent>();
        while (taken.Count < max && queue.TryDequeue(out var e))
            taken.Add(e);
        return taken.ToArray();
    }
}
