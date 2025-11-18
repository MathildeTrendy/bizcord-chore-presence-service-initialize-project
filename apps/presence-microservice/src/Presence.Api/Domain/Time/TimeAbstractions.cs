
namespace Presence.Api.Domain
{
    /// <summary>Abstraktion for tid – gør logik testbar og drift mere fleksibel.</summary>
    public interface IClock
    {
        DateTimeOffset UtcNow { get; }
    }

    public sealed class SystemClock : IClock
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    }
}

namespace Presence.Api.Domain.Time
{
    /// <summary>Abstraktion for ventetid — bruges så tests ikke skal vente reelt.</summary>
    public interface IDelay
    {
        Task WaitAsync(int milliseconds, CancellationToken ct = default);
    }

    public sealed class SystemDelay : IDelay
    {
        public Task WaitAsync(int milliseconds, CancellationToken ct = default)
            => Task.Delay(milliseconds, ct);
    }
}
