namespace Presence.Api.Messaging
{
    public static class PresenceTopics
    {
        public const string Online  = "presence.user.online";
        public const string Offline = "presence.user.offline";
        public const string Any     = "presence.user.*";
    }

    public static class PresenceSubscriptions
    {
        public const string Monitor = "presence-api-monitor";
    }

    public record PresenceEvent(
        string Event,          // fx "presence.user.online"
        string UserId,         // fx "u-123"
        DateTimeOffset At      // UTC tid
    );
}
