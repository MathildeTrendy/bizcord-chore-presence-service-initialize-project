using System;
using Presence.Api.Domain.Time;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Presence.Api.Domain;
using Presence.Api.Domain.Repositories;
using Presence.Api.Domain.ValueObjects;
using Presence.Api.Messaging;
using Presence.Api.Services;
using PresenceMicroservice.Shared.v1;
using Xunit;

namespace Presence.Api.UnitTests.Application;

public class PresenceServiceTests
{
    private sealed class TestClock : IClock
    {
        public DateTimeOffset Now { get; set; } = new(2025, 10, 14, 12, 00, 00, TimeSpan.Zero);
        public DateTimeOffset UtcNow => Now;
    }

    [Fact]
    public void Update_ToOnline_Publishes_Event_Once()
    {
        var repo = new Mock<IUserPresenceRepository>();
        var bus  = new Mock<IMessageClient>();
        var clock = new TestClock();
        var logger = Mock.Of<ILogger<PresenceService>>();
        var delay = Mock.Of<IDelay>(); // 👈 nyt

        repo.Setup(r => r.TryGet(It.IsAny<UserId>(), out It.Ref<Presence.Api.Domain.Presence?>.IsAny))
            .Returns(false);

        var svc = new PresenceService(repo.Object, bus.Object, clock, logger, delay); // 👈 delay medsendt

        var dto = svc.Update("u-123", PresenceStatusValues.Online);

        bus.Verify(b => b.PublishAsync(
                It.IsAny<PresenceEvent>(),
                PresenceTopics.Online,
                It.IsAny<CancellationToken>()),
            Times.Once);

        dto.UserId.Should().Be("u-123");
        dto.Status.Should().Be(PresenceStatusValues.Online);
    }


    [Fact]
    public void Heartbeat_WhenAlreadyOnline_DoesNotPublishAgain()
    {
        var existing = new Presence.Api.Domain.Presence(new UserId("u-123"),
                                                        Presence.Api.Domain.PresenceState.Online,
                                                        new DateTimeOffset(2025, 10, 14, 12, 00, 00, TimeSpan.Zero));

        var repo = new Mock<IUserPresenceRepository>();
        var bus  = new Mock<IMessageClient>();
        var clock = new TestClock { Now = existing.LastChangedAtUtc.AddMinutes(1) };
        var logger = Mock.Of<ILogger<PresenceService>>();
        var delay = Mock.Of<IDelay>(); // 👈 nyt

        repo.Setup(r => r.TryGet(It.IsAny<UserId>(), out existing)).Returns(true);

        var svc = new PresenceService(repo.Object, bus.Object, clock, logger, delay);

        var dto = svc.Update("u-123", PresenceStatusValues.Online);

        bus.Verify(b => b.PublishAsync(
                It.IsAny<PresenceEvent>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        dto.Status.Should().Be(PresenceStatusValues.Online);
    }


    [Fact]
    public void Update_Retries_On_Publish_Failure()
    {
        var repo = new Mock<IUserPresenceRepository>();
        var bus  = new Mock<IMessageClient>(MockBehavior.Strict);
        var clock = new TestClock();
        var logger = Mock.Of<ILogger<PresenceService>>();
        var delay = new Mock<IDelay>(); // 👈 vi vil ikke vente rigtigt
        delay.Setup(d => d.WaitAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        repo.Setup(r => r.TryGet(It.IsAny<UserId>(), out It.Ref<Presence.Api.Domain.Presence?>.IsAny))
            .Returns(false);
        repo.Setup(r => r.Upsert(It.IsAny<Presence.Api.Domain.Presence>()));

        var calls = 0;
        bus.Setup(b => b.PublishAsync(It.IsAny<PresenceEvent>(), PresenceTopics.Online, It.IsAny<CancellationToken>()))
        .Returns(() =>
        {
            calls++;
            if (calls < 3) throw new Exception("transient");
            return Task.CompletedTask;
        });

        var svc = new PresenceService(repo.Object, bus.Object, clock, logger, delay.Object);

        // act
        var dto = svc.Update("u-xyz", PresenceStatusValues.Online);

        // assert
        dto.Status.Should().Be(PresenceStatusValues.Online);
        calls.Should().BeGreaterThanOrEqualTo(3);
    }

}
