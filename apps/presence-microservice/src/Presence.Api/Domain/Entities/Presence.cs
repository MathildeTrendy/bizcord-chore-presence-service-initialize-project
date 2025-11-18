using Presence.Api.Domain.ValueObjects;

namespace Presence.Api.Domain;


public sealed class Presence
{
    public UserId UserId { get; }
    public PresenceState State { get; private set; }
    public DateTimeOffset LastChangedAtUtc { get; private set; }

    public Presence(UserId userId, PresenceState initialState, DateTimeOffset atUtc)
    {
        UserId = userId;
        State = initialState;
        LastChangedAtUtc = EnsureUtc(atUtc);
    }

    public static Presence CreateNew(UserId id, DateTimeOffset nowUtc) =>
        new(id, PresenceState.Offline, nowUtc);


    public UserPresenceChanged? GoOnline(DateTimeOffset atUtc)
        => TransitionTo(PresenceState.Online, atUtc);


    public UserPresenceChanged? GoOffline(DateTimeOffset atUtc)
        => TransitionTo(PresenceState.Offline, atUtc);

    private UserPresenceChanged? TransitionTo(PresenceState newState, DateTimeOffset atUtc)
    {
        var ts = EnsureUtc(atUtc);

        // Idempotens: ingen event hvis state ikke ændres
        if (State == newState)
        {
            // Men opdater last seen timestamp
            LastChangedAtUtc = ts;
            return null;
        }

        State = newState;
        LastChangedAtUtc = ts;
        return new UserPresenceChanged(UserId, State, LastChangedAtUtc);
    }

    private static DateTimeOffset EnsureUtc(DateTimeOffset dto) =>
        dto.Offset == TimeSpan.Zero ? dto : dto.ToUniversalTime();
}


public sealed record UserPresenceChanged(
    ValueObjects.UserId UserId,
    PresenceState NewState,
    DateTimeOffset AtUtc
);
