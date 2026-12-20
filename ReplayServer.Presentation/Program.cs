using System.Text.Json.Serialization;
using ReplayServer.Application;
using ReplayServer.Domain;
using ReplayServer.Infrastructure;
using ReplayServer.Presentation;

// The replay server and its composition root: every object is created and connected here, by hand.
// dotnet run --project ReplayServer.Presentation      (http://localhost:5080, see appsettings.json; --urls to change)
var builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
// A body that is not valid JSON throws, so it is answered below with a ReplayError, like every other refusal.
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
var app = builder.Build();

IReplayRepository replays = new InMemoryReplayRepository();
var locks = new ReplayLocks();

app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (BadHttpRequestException e)
    {
        await ReplayEndpoints.Refused(ReplayError.Invalid($"The request is not valid: {e.Message}")).ExecuteAsync(context);
    }
});
ReplayEndpoints.Map(app,
    new CreateReplay(replays),
    new AppendCommands(replays, locks),
    new CompleteReplay(replays, locks),
    new GetReplay(replays, locks),
    new ListForks(replays));

app.Run();

/// <summary>Visible to the tests, which start the server in memory.</summary>
public partial class Program;
