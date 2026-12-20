using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using DungeonGame.Game.Replays;
using DungeonGame.Replays;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Replays.Tests;

/// <summary>R5 on the server: a fork's parent goes through the HTTP store, and GET /replays/{id}/forks lists it.</summary>
public sealed class ForkRouteTests : IDisposable
{
    private readonly WebApplicationFactory<Program> server = new();
    private readonly HttpClient client;
    private readonly HttpReplayStore store;

    public ForkRouteTests()
    {
        client = server.CreateClient();
        store = new HttpReplayStore(client);
    }

    public void Dispose()
    {
        client.Dispose();
        server.Dispose();
    }

    [Fact]
    public async Task The_server_lists_the_forks_of_a_replay()
    {
        var parent = (await store.CreateAsync(new ReplayMetadata(42, "Normal", "g1"))).Value!;
        var fork = (await store.CreateAsync(new ReplayMetadata(42, "Normal", "g2", parent.Value, 3))).Value!;
        await store.CreateAsync(new ReplayMetadata(7, "Easy", "g3")); // not a fork

        var forks = await client.GetFromJsonAsync<JsonArray>($"replays/{parent}/forks");
        var only = Assert.Single(forks!)!;
        Assert.Equal((fork.Value, 3, false), ((string)only["id"]!, (int)only["forkAt"]!, (bool)only["completed"]!));
        Assert.Equal((parent.Value, 3), ((await store.GetAsync(fork)).Value!.Metadata.ParentId, (await store.GetAsync(fork)).Value!.Metadata.ForkAt!.Value));
        Assert.Empty((await client.GetFromJsonAsync<JsonArray>($"replays/{fork}/forks"))!);
    }

    [Fact]
    public async Task Forks_of_an_unknown_replay_are_not_found_and_a_half_fork_is_refused()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("replays/nosuchreplay/forks")).StatusCode);
        var halfFork = await store.CreateAsync(new ReplayMetadata(42, "Normal", "g1", "someparent"));
        Assert.Equal(ReplayErrorCode.InvalidBatch, halfFork.Error!.Code);
    }
}
