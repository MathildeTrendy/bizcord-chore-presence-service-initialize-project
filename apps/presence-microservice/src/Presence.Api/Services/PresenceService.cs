using Microsoft.Extensions.Logging;
using Presence.Api.Domain;
using Presence.Api.Domain.Repositories;
using Presence.Api.Domain.ValueObjects;
using Presence.Api.Messaging;
using PresenceMicroservice.Shared.v1;
// Alias så 'Presence' refererer til klassen og ikke namespace
using PresenceEntity = Presence.Api.Domain.Presence;
using Presence.Api.Domain.Time;

namespace Presence.Api.Services;

public sealed class PresenceService : IPresenceService
{
    private readonly IUserPresenceRepository _repo;
    private readonly IMessageClient _bus;
    private readonly IClock _clock;
    private readonly ILogger<PresenceService> _log;
    private readonly IDelay _delay;

    public PresenceService(
        IUserPresenceRepository repo,
        IMessageClient bus,
        IClock clock,
        ILogger<PresenceService> log,
        IDelay delay) 
    {
        _repo  = repo;
        _bus   = bus;
        _clock = clock;
        _log   = log;
        _delay = delay;
    }

    public PresenceDto? Get(string userId)
    {
        if (!_repo.TryGet(new UserId(userId), out var p) || p is null) return null;
        return ToDto(p);
    }

    public IReadOnlyCollection<PresenceDto> GetAll()
        => _repo.GetAll().Select(ToDto).ToArray();

    public PresenceDto Create(string userId, string status)
    {
        var id = new UserId(userId);
        if (_repo.Exists(id))
            throw new InvalidOperationException($"Presence for '{userId}' already exists.");

        var now   = _clock.UtcNow;
        var state = ToState(status);
        var agg   = new PresenceEntity(id, state, now);

        _repo.Upsert(agg);

        // Ny oprettelse er altid en ændring → publish
        FirePresenceChanged(agg);

        return ToDto(agg);
    }

    public PresenceDto Update(string userId, string status)
    {
        var id   = new UserId(userId);
        var now  = _clock.UtcNow;
        var newState = ToState(status);

        // Hent eksisterende, eller skab en offline default (idempotent upsert)
        if (!_repo.TryGet(id, out var agg) || agg is null)
            agg = PresenceEntity.CreateNew(id, now);

        // Kør domain transition (giver evt. domain-event ved reel ændring)
        var domainEvent = newState switch
        {
            PresenceState.Online  => agg.GoOnline(now),
            PresenceState.Offline => agg.GoOffline(now),
            _ => null
        };

        _repo.Upsert(agg);

        if (domainEvent is not null)
            FirePresenceChanged(agg); // publish kun ved ændring

        return ToDto(agg);
    }

    public bool Delete(string userId) => _repo.Delete(new UserId(userId));

    // ---- Helpers ----

    private void FirePresenceChanged(PresenceEntity agg)
    {
        var topic = agg.State switch
        {
            PresenceState.Online  => PresenceTopics.Online,
            PresenceState.Offline => PresenceTopics.Offline,
            _ => PresenceTopics.Any
        };

        var evt = new PresenceEvent(
            Event: topic,
            UserId: agg.UserId.Value,
            At: agg.LastChangedAtUtc
        );

        // async fire-and-forget med lille retry + logging
        _ = PublishWithRetryAsync(evt, topic);
    }

    private async Task PublishWithRetryAsync(PresenceEvent evt, string topic, int maxAttempts = 3)
    {
        var attempt = 0;
        var delayMs = 100; // enkel exponential backoff

        while (true)
        {
            attempt++;
            try
            {
                await _bus.PublishAsync(evt, topic);
                if (attempt > 1)
                    _log.LogInformation("Published presence event after {Attempts} attempts (topic={Topic}, userId={UserId})",
                        attempt, topic, evt.UserId);
                else
                    _log.LogDebug("Published presence event (topic={Topic}, userId={UserId})", topic, evt.UserId);

                return;
            }
            catch (Exception ex) when (attempt < maxAttempts)
            {
                _log.LogWarning(ex, "Publish attempt {Attempt}/{Max} failed (topic={Topic}, userId={UserId}). Retrying in {Delay}ms...",
                    attempt, maxAttempts, topic, evt.UserId, delayMs);
                await _delay.WaitAsync(delayMs);
                delayMs *= 2;
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Publish failed after {MaxAttempts} attempts (topic={Topic}, userId={UserId})",
                    maxAttempts, topic, evt.UserId);
                return; // vi eskalerer ikke – presence-opdatering må ikke crash’e requestet
            }
        }
    }

    private static PresenceDto ToDto(PresenceEntity p)
        => new(p.UserId.Value, FromState(p.State), p.LastChangedAtUtc);

    private static PresenceState ToState(string status) => status.ToLowerInvariant() switch
    {
        var s when s == PresenceStatusValues.Online  => PresenceState.Online,
        var s when s == PresenceStatusValues.Offline => PresenceState.Offline,
        _ => throw new ArgumentException(
            $"Unknown status '{status}'. Allowed: '{PresenceStatusValues.Online}', '{PresenceStatusValues.Offline}'.")
    };

    private static string FromState(PresenceState s) => s switch
    {
        PresenceState.Online  => PresenceStatusValues.Online,
        PresenceState.Offline => PresenceStatusValues.Offline,
        _ => "unknown"
    };
}
