using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DungeonGame.Game.Replays;

namespace DungeonGame.Replays;

/// <summary>
/// Replays on the replay server, through <paramref name="http"/> (its base address is the server's, made in the
/// composition root). The bodies are the records of <see cref="IReplayStore"/> as JSON:
/// <list type="bullet">
/// <item><c>POST /replays</c> with <see cref="ReplayMetadata"/>: 201, <c>{ "id" }</c>;</item>
/// <item><c>POST /replays/{id}/commands</c> with <see cref="CommandBatch"/>: 200, <c>{ "lastSeq", "isDuplicate" }</c>;</item>
/// <item><c>POST /replays/{id}/complete</c> with <see cref="ReplayCompletion"/>: 200, <c>{ "finalSeq" }</c>;</item>
/// <item><c>GET /replays/{id}</c>: 200, the <see cref="ReplayDocument"/> with the id as a string.</item>
/// </list>
/// A refusal (400, 404, 409) has a <see cref="ReplayError"/> as its body. No answer, a timeout, a 5xx or a body
/// that cannot be read is <see cref="ReplayErrorCode.Unavailable"/>; nothing here throws.
/// </summary>
public sealed class HttpReplayStore(HttpClient http) : IReplayStore
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private sealed record Created(string Id);

    private sealed record Appended(int LastSeq, bool IsDuplicate);

    private sealed record Completed(int FinalSeq);

    private sealed record Document(string Id, ReplayMetadata Metadata, List<ReplayCommand> Commands, int LastSeq, ReplayCompletion? Completion);

    public async Task<StoreResult<ReplayId>> CreateAsync(ReplayMetadata metadata)
    {
        var (body, error) = await Send<Created>(HttpMethod.Post, "replays", metadata).ConfigureAwait(false);
        return body is { Id: { } id } && !string.IsNullOrWhiteSpace(id)
            ? new StoreResult<ReplayId>(true, new ReplayId(id), null)
            : new StoreResult<ReplayId>(false, null, error ?? Unreadable("POST /replays"));
    }

    public async Task<AppendResult> AppendAsync(ReplayId id, CommandBatch batch)
    {
        var (body, error) = await Send<Appended>(HttpMethod.Post, $"replays/{Segment(id)}/commands", batch).ConfigureAwait(false);
        if (body is not null)
            return new AppendResult(true, body.IsDuplicate, body.LastSeq, null);
        error ??= Unreadable("POST /replays/{id}/commands");
        return new AppendResult(false, false, error.LastSeq ?? 0, error);
    }

    public async Task<CompleteResult> CompleteAsync(ReplayId id, ReplayCompletion completion)
    {
        // HTTP does not change with R6: the snapshots are not sent.
        var withoutSnapshots = new { completion.FinalSeq, completion.FinalStateJson, completion.FinalStateHash };
        var (body, error) = await Send<Completed>(HttpMethod.Post, $"replays/{Segment(id)}/complete", withoutSnapshots).ConfigureAwait(false);
        if (body is not null)
            return new CompleteResult(true, body.FinalSeq, null);
        error ??= Unreadable("POST /replays/{id}/complete");
        return new CompleteResult(false, error.LastSeq ?? 0, error);
    }

    public async Task<StoreResult<ReplayDocument>> GetAsync(ReplayId id)
    {
        var (body, error) = await Send<Document>(HttpMethod.Get, $"replays/{Segment(id)}", null).ConfigureAwait(false);
        return body is { Id: not null, Metadata: not null, Commands: not null }
            ? new StoreResult<ReplayDocument>(true, new ReplayDocument(new ReplayId(body.Id), body.Metadata, body.Commands, body.LastSeq, body.Completion), null)
            : new StoreResult<ReplayDocument>(false, null, error ?? Unreadable("GET /replays/{id}"));
    }

    /// <returns>The answer's body on success, otherwise why not.</returns>
    private async Task<(T? Body, ReplayError? Error)> Send<T>(HttpMethod method, string path, object? content) where T : class
    {
        try
        {
            using var request = new HttpRequestMessage(method, path);
            if (content is not null)
                request.Content = JsonContent.Create(content, content.GetType(), options: Json);
            using var response = await http.SendAsync(request).ConfigureAwait(false);
            if (response.IsSuccessStatusCode)
                return (await response.Content.ReadFromJsonAsync<T>(Json).ConfigureAwait(false), null);
            if ((int)response.StatusCode >= 500)
                return (null, Unavailable($"the replay server answered {(int)response.StatusCode} {response.ReasonPhrase}"));
            var error = await response.Content.ReadFromJsonAsync<ReplayError>(Json).ConfigureAwait(false);
            return (null, error is { Message: not null } ? error : Unreadable($"{method} /{path} ({(int)response.StatusCode})"));
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException or NotSupportedException)
        {
            return (null, Unavailable(e is TaskCanceledException ? "the replay server did not answer in time" : $"the replay server cannot be reached: {e.Message}"));
        }
    }

    private static string Segment(ReplayId id) => WebUtility.UrlEncode(id.Value);

    private static ReplayError Unavailable(string message) => new(ReplayErrorCode.Unavailable, message);

    private static ReplayError Unreadable(string request) => Unavailable($"the replay server's answer to {request} cannot be read");
}
