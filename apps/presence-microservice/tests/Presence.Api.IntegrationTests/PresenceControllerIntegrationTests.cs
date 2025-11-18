using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Presence.Api.Messaging;
using Presence.Api.Domain.Repositories;
using Presence.Api.Infrastructure; // for InMemoryUserPresenceRepository
using PresenceMicroservice.Shared.v1;
using Xunit;

namespace Presence.Api.IntegrationTests;

public class PresenceControllerIntegrationTests 
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public PresenceControllerIntegrationTests(WebApplicationFactory<Program> baseFactory)
    {
        var factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                // 1) Fjern hosted subscriber (PresenceEventSubscriber) så vi ikke åbner en ægte RabbitMQ-subscription
                var hosted = services.Where(s => s.ServiceType.FullName?.Contains("PresenceEventSubscriber") == true).ToList();
                foreach (var d in hosted) services.Remove(d);

                // 2) Fjern EasyNetQ-bus registrering (IBus/IMessageClient), hvis nogen
                var busRegs = services.Where(s =>
                    s.ServiceType == typeof(IMessageClient) ||
                    s.ServiceType.FullName == "EasyNetQ.IBus").ToList();
                foreach (var d in busRegs) services.Remove(d);

                // 3) Registrér testdouble for bus + repo
                services.AddSingleton<IMessageClient, InMemoryBus>();
                services.AddSingleton<IUserPresenceRepository, InMemoryUserPresenceRepository>();
            });
        });

        _client = factory.CreateClient();
    }

    [Fact]
    public async Task PutPresence_ShouldReturn200_AndCorrectResponse()
    {
        // arrange
        var userId = "u-999";
        var body = new PresenceUpsertRequest
        {
            UserId = userId,
            Status = PresenceStatusValues.Online
        };

        // act
        var response = await _client.PutAsJsonAsync($"/presence/{userId}", body);

        // assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var dto = await response.Content.ReadFromJsonAsync<PresenceDto>();
        dto.Should().NotBeNull();
        dto!.UserId.Should().Be(userId);
        dto.Status.Should().Be(PresenceStatusValues.Online);
    }

    // ---- Test doubles ----
    private sealed class InMemoryBus : IMessageClient
    {
        public Task PublishAsync<T>(T message, string? topic = null, CancellationToken ct = default)
            => Task.CompletedTask;

        public Task<IDisposable> SubscribeAsync<T>(
            string subscriptionId,
            Func<T, CancellationToken, Task> onMessage,
            string? topic = null,
            CancellationToken ct = default)
            => Task.FromResult<IDisposable>(new Dummy());

        public void Dispose() { }

        private sealed class Dummy : IDisposable { public void Dispose() { } }
    }
}
