namespace PresenceMicroservice.Shared.v1;

public sealed record PresenceDto(
    string UserId,
    string Status,
    DateTimeOffset UpdatedAt
);
