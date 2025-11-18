using System.Collections.Concurrent;
using Presence.Api.Domain.Repositories;
using Presence.Api.Domain.ValueObjects;
// Alias så 'Presence' refererer til klassen og ikke namespace
using PresenceEntity = Presence.Api.Domain.Presence;

namespace Presence.Api.Infrastructure;

public sealed class InMemoryUserPresenceRepository : IUserPresenceRepository
{
    private readonly ConcurrentDictionary<string, PresenceEntity> _store =
        new(StringComparer.OrdinalIgnoreCase);

    public bool Exists(UserId id) => _store.ContainsKey(id.Value);

    public PresenceEntity Upsert(PresenceEntity presence)
    {
        _store.AddOrUpdate(presence.UserId.Value, presence, (_, __) => presence);
        return presence;
    }

    public bool TryGet(UserId id, out PresenceEntity? presence)
    {
        var ok = _store.TryGetValue(id.Value, out var p);
        presence = p;
        return ok;
    }

    public IReadOnlyCollection<PresenceEntity> GetAll() => _store.Values.ToArray();

    public bool Delete(UserId id) => _store.TryRemove(id.Value, out _);
}
