namespace PresenceMicroservice.Shared.v1;

public sealed class PresenceUpsertRequest
{
    public string UserId { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
}
