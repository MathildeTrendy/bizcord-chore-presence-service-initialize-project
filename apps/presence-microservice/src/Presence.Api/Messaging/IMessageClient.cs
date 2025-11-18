using System;
using System.Threading;
using System.Threading.Tasks;

namespace Presence.Api.Messaging;

public interface IMessageClient : IDisposable
{
    Task PublishAsync<T>(T message, string? topic = null, CancellationToken ct = default);

    Task<IDisposable> SubscribeAsync<T>(
        string subscriptionId,
        Func<T, CancellationToken, Task> onMessage,
        string? topic = null,
        CancellationToken ct = default);
}
