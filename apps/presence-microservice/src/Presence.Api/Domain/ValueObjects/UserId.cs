namespace Presence.Api.Domain.ValueObjects;

public readonly struct UserId : IEquatable<UserId>
{
    public string Value { get; }

    public UserId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("UserId must be non-empty.", nameof(value));

        Value = value.Trim();
    }

    public override string ToString() => Value;

    // Case-insensitive lighed er ofte hensigtsmæssig for IDs der kommer udefra
    public bool Equals(UserId other) =>
        string.Equals(Value, other.Value, StringComparison.OrdinalIgnoreCase);

    public override bool Equals(object? obj) => obj is UserId other && Equals(other);

    public override int GetHashCode() =>
        StringComparer.OrdinalIgnoreCase.GetHashCode(Value);

    public static implicit operator string(UserId id) => id.Value;
    public static explicit operator UserId(string value) => new(value);
}
