using System;
using System.Threading;
using System.Threading.Tasks;
using EasyNetQ;

namespace Presence.Api.Messaging;

public sealed class RabbitMqMessageClient : IMessageClient
{
    private readonly IBus _bus;

    public RabbitMqMessageClient(IBus bus) => _bus = bus;

    public Task PublishAsync<T>(T message, string? topic = null, CancellationToken ct = default)
        => _bus.PubSub.PublishAsync(message, topic ?? typeof(T).Name, ct);

    public async Task<IDisposable> SubscribeAsync<T>(
        string subscriptionId,
        Func<T, CancellationToken, Task> onMessage,
        string? topic = null,
        CancellationToken ct = default)
    {
        // Giv den rigtige CancellationToken videre til handleren
        var handle = await _bus.PubSub.SubscribeAsync<T>(
            subscriptionId,
            msg => onMessage(msg, ct),
            cfg =>
            {
                if (!string.IsNullOrWhiteSpace(topic))
                    cfg.WithTopic(topic);
            },
            ct
        );

        return handle;
    }

    public void Dispose() => _bus.Dispose();
}
