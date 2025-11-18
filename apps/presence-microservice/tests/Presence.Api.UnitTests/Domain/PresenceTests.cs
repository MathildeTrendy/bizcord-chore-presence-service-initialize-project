using System;
using Presence.Api.Domain;
using Presence.Api.Domain.ValueObjects;
using Xunit;
using FluentAssertions;

namespace Presence.Api.UnitTests.Domain;

public class PresenceTests
{
    [Fact]
    public void GoOnline_FromOffline_ReturnsEvent_And_ChangesState()
    {
        // arrange
        var now = new DateTimeOffset(2025, 10, 14, 12, 00, 00, TimeSpan.Zero);
        var agg = new Presence.Api.Domain.Presence(new UserId("u-123"), PresenceState.Offline, now);

        // act
        var later = now.AddMinutes(1);
        var evt = agg.GoOnline(later);

        // assert
        evt.Should().NotBeNull();
        agg.State.Should().Be(PresenceState.Online);
        agg.LastChangedAtUtc.Should().Be(later);
    }

    [Fact]
    public void GoOnline_WhenAlreadyOnline_IsIdempotent_NoEvent()
    {
        var now = new DateTimeOffset(2025, 10, 14, 12, 00, 00, TimeSpan.Zero);
        var agg = new Presence.Api.Domain.Presence(new UserId("u-123"), PresenceState.Online, now);

        var later = now.AddMinutes(1);
        var evt = agg.GoOnline(later);

        evt.Should().BeNull(); // ingen domain-event ved ingen reel ændring
        agg.State.Should().Be(PresenceState.Online);
        agg.LastChangedAtUtc.Should().Be(later); // timestamp må gerne opdateres
    }
}
