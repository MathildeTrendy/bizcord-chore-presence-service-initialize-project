using PresenceMicroservice.Shared.v1;

namespace Presence.Api.Services;

public interface IPresenceService
{
    PresenceDto? Get(string userId);
    IReadOnlyCollection<PresenceDto> GetAll();
    PresenceDto Create(string userId, string status);
    PresenceDto Update(string userId, string status);
    bool Delete(string userId);
}
