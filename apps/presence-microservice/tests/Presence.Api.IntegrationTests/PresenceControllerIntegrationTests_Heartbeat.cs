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

public class PresenceControllerIntegrationTests_Heartbeat
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public PresenceControllerIntegrationTests_Heartbeat(WebApplicationFactory<Program> baseFactory)
    {
        var factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                var busRegs = services.Where(s =>
                    s.ServiceType == typeof(IMessageClient) ||
                    s.ServiceType.FullName == "EasyNetQ.IBus").ToList();
                foreach (var d in busRegs) services.Remove(d);

                services.AddSingleton<IMessageClient, InMemoryBus>();
                services.AddSingleton<IUserPresenceRepository, InMemoryUserPresenceRepository>();
            });
        });

        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Heartbeat_CreatesOrUpdates_ToOnline_200()
    {
        var userId = "u-heart";
        // Først heartbeat uden at oprette → skal implicit oprette online
        var resp1 = await _client.PostAsync($"/presence/{userId}/heartbeat", content: null);
        resp1.StatusCode.Should().Be(HttpStatusCode.OK);
        var dto1 = await resp1.Content.ReadFromJsonAsync<PresenceDto>();
        dto1!.UserId.Should().Be(userId);
        dto1.Status.Should().Be(PresenceStatusValues.Online);

        // Andet heartbeat (idempotent online) → stadig 200 og online
        var resp2 = await _client.PostAsync($"/presence/{userId}/heartbeat", content: null);
        resp2.StatusCode.Should().Be(HttpStatusCode.OK);
        var dto2 = await resp2.Content.ReadFromJsonAsync<PresenceDto>();
        dto2!.Status.Should().Be(PresenceStatusValues.Online);
    }

    private sealed class InMemoryBus : IMessageClient
    {
        public Task PublishAsync<T>(T message, string? topic = null, CancellationToken ct = default) => Task.CompletedTask;
        public Task<IDisposable> SubscribeAsync<T>(string subscriptionId, Func<T, CancellationToken, Task> onMessage, string? topic = null, CancellationToken ct = default)
            => Task.FromResult<IDisposable>(new Dummy());
        public void Dispose() { }
        private sealed class Dummy : IDisposable { public void Dispose() { } }
    }
}
