using System;
using FluentAssertions;
using Presence.Api.Domain.ValueObjects;
using Xunit;

namespace Presence.Api.UnitTests.Domain;

public class UserIdTests
{
    [Fact]
    public void Ctor_Throws_On_Empty()
    {
        Action act = () => new UserId("   ");
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Equality_Is_CaseInsensitive()
    {
        var a = new UserId("U-123");
        var b = new UserId("u-123");

        a.Equals(b).Should().BeTrue();
        a.GetHashCode().Should().Be(b.GetHashCode());
        a.ToString().Should().Be("U-123");
    }
}
