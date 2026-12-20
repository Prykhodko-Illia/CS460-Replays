using ReplayServer.Application;
using ReplayServer.Domain;

namespace ReplayServer.Presentation;

/// <summary>The body of <c>POST /replays/{id}/commands</c>.</summary>
public sealed record AppendRequest(int FromSeq, IReadOnlyList<ReplayCommand>? Commands);

public sealed record CreatedResponse(string Id);

public sealed record AppendedResponse(int LastSeq, bool IsDuplicate);

public sealed record CompletedResponse(int FinalSeq);

/// <summary>
/// The routes. Each one only turns HTTP into a use case call and its result back into HTTP: a refusal is its
/// <see cref="ReplayError"/> as the body, with 404 (unknown id), 409 (a conflict of the numbering) or 400
/// (an invalid batch or request).
/// </summary>
public static class ReplayEndpoints
{
    public static void Map(WebApplication app, CreateReplay create, AppendCommands append, CompleteReplay complete, GetReplay get, ListForks forks)
    {
        app.MapPost("/replays", async (ReplayMetadata? metadata, CancellationToken token) =>
        {
            var result = await create.HandleAsync(metadata, token);
            return result is { Ok: true, Value: { } id } ? Results.Created($"/replays/{id}", new CreatedResponse(id)) : Refused(result.Error!);
        });

        app.MapPost("/replays/{id}/commands", async (string id, AppendRequest? request, CancellationToken token) =>
        {
            var result = await append.HandleAsync(id, request?.FromSeq ?? 0, request?.Commands, token);
            return result.Ok ? Results.Ok(new AppendedResponse(result.LastSeq, result.IsDuplicate)) : Refused(result.Error!);
        });

        app.MapPost("/replays/{id}/complete", async (string id, ReplayCompletion? completion, CancellationToken token) =>
        {
            var result = await complete.HandleAsync(id, completion, token);
            return result.Ok ? Results.Ok(new CompletedResponse(result.FinalSeq)) : Refused(result.Error!);
        });

        app.MapGet("/replays/{id}", async (string id, CancellationToken token) =>
        {
            var result = await get.HandleAsync(id, token);
            return result is { Ok: true, Value: { } replay } ? Results.Ok(replay) : Refused(result.Error!);
        });

        MapForks(app, forks);
    }

    private static void MapForks(WebApplication app, ListForks forks) =>
        app.MapGet("/replays/{id}/forks", async (string id, CancellationToken token) =>
        {
            var result = await forks.HandleAsync(id, token);
            return result is { Ok: true, Value: { } list } ? Results.Ok(list) : Refused(result.Error!);
        });

    public static IResult Refused(ReplayError error) => Results.Json(error, statusCode: StatusOf(error.Code));

    private static int StatusOf(ReplayErrorCode code) => code switch
    {
        ReplayErrorCode.NotFound => StatusCodes.Status404NotFound,
        ReplayErrorCode.Conflict => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status400BadRequest,
    };
}
