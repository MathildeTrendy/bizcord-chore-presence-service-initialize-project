using System.Collections.Generic;
using Presence.Api.Domain.ValueObjects;

namespace Presence.Api.Domain.Repositories;

public interface IUserPresenceRepository
{
    bool Exists(UserId id);
    Presence Upsert(Presence presence);
    bool TryGet(UserId id, out Presence? presence);
    IReadOnlyCollection<Presence> GetAll();
    bool Delete(UserId id);
}
