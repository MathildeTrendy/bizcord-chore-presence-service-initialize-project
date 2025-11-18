using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Presence.Api.Messaging;
using Presence.Api.Domain.Repositories;
using Presence.Api.Infrastructure;
using PresenceMicroservice.Shared.v1;

namespace Presence.Api.IntegrationTests;

public class PresenceControllerIntegrationTests_PostDeleteGet
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public PresenceControllerIntegrationTests_PostDeleteGet(WebApplicationFactory<Program> baseFactory)
    {
        var factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                // Fjern subscriber + real bus
                var hosted = services.Where(s => s.ServiceType.FullName?.Contains("PresenceEventSubscriber") == true).ToList();
                foreach (var d in hosted) services.Remove(d);

                var busRegs = services.Where(s =>
                    s.ServiceType == typeof(IMessageClient) ||
                    s.ServiceType.FullName == "EasyNetQ.IBus").ToList();
                foreach (var d in busRegs) services.Remove(d);

                // Test doubles
                services.AddSingleton<IMessageClient, InMemoryBus>();
                services.AddSingleton<IUserPresenceRepository, InMemoryUserPresenceRepository>();
            });
        });

        _client = factory.CreateClient();
    }

    [Fact]
    public async Task PostPresence_Creates_201_And_GetReturnsIt()
    {
        // arrange
        var body = new PresenceUpsertRequest { UserId = "u-200", Status = PresenceStatusValues.Online };

        // act
        var createResp = await _client.PostAsJsonAsync("/presence", body);

        // assert
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await createResp.Content.ReadFromJsonAsync<PresenceDto>();
        created.Should().NotBeNull();
        created!.UserId.Should().Be("u-200");
        created.Status.Should().Be(PresenceStatusValues.Online);

        // get single
        var getResp = await _client.GetAsync($"/presence/{created.UserId}");
        getResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var got = await getResp.Content.ReadFromJsonAsync<PresenceDto>();
        got!.UserId.Should().Be("u-200");
        got.Status.Should().Be(PresenceStatusValues.Online);

        // get all
        var getAll = await _client.GetFromJsonAsync<List<PresenceDto>>("/presence");
        getAll!.Any(x => x.UserId == "u-200").Should().BeTrue();
    }

    [Fact]
    public async Task PostPresence_Duplicate_Returns409()
    {
        var body = new PresenceUpsertRequest { UserId = "u-dup", Status = PresenceStatusValues.Offline };

        var r1 = await _client.PostAsJsonAsync("/presence", body);
        r1.StatusCode.Should().Be(HttpStatusCode.Created);

        var r2 = await _client.PostAsJsonAsync("/presence", body);
        r2.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task DeletePresence_Existing_Returns204_Then404()
    {
        // create first
        var body = new PresenceUpsertRequest { UserId = "u-del", Status = PresenceStatusValues.Online };
        var createResp = await _client.PostAsJsonAsync("/presence", body);
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);

        // delete
        var delResp = await _client.DeleteAsync("/presence/u-del");
        delResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // get now returns 404
        var getResp = await _client.GetAsync("/presence/u-del");
        getResp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task PostPresence_InvalidStatus_Returns400()
    {
        var body = new PresenceUpsertRequest { UserId = "u-bad", Status = "banana" };
        var resp = await _client.PostAsJsonAsync("/presence", body);
        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PutPresence_RouteBodyMismatch_Returns400()
    {
        var body = new PresenceUpsertRequest { UserId = "u-abc", Status = PresenceStatusValues.Online };
        var resp = await _client.PutAsJsonAsync("/presence/u-xyz", body);
        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetPresence_Unknown_Returns404()
    {
        var resp = await _client.GetAsync("/presence/no-such-user");
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ---- Test doubles ----
    private sealed class InMemoryBus : IMessageClient
    {
        public Task PublishAsync<T>(T message, string? topic = null, CancellationToken ct = default)
            => Task.CompletedTask;

        public Task<IDisposable> SubscribeAsync<T>(string subscriptionId, Func<T, CancellationToken, Task> onMessage, string? topic = null, CancellationToken ct = default)
            => Task.FromResult<IDisposable>(new Dummy());

        public void Dispose() { }
        private sealed class Dummy : IDisposable { public void Dispose() { } }
    }
}
