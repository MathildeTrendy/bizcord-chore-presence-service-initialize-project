using System;
using Microsoft.Extensions.Configuration;

namespace Presence.Api.Messaging;

public static class RabbitMqConfig
{
    /// <summary>
    /// Bygger både EasyNetQ-conn (host=...;username=...;password=...)
    /// og AMQP-URI (amqp://user:pass@host/) fra samme kilder:
    /// 1) RABBITMQ_CONNECTION (overstyrer alt) – kan være enten EasyNetQ-format eller amqp://
    /// 2) ConnectionStrings:RabbitMq
    /// 3) RABBITMQ_HOST / RABBITMQ_USER(/NAME) / RABBITMQ_PASS(/WORD)
    /// </summary>
    public static (string EasyNetQ, string AmqpUri) Build(IConfiguration config)
    {
        var overrideConn = Environment.GetEnvironmentVariable("RABBITMQ_CONNECTION");
        if (!string.IsNullOrWhiteSpace(overrideConn))
        {
            if (overrideConn.StartsWith("amqp://", StringComparison.OrdinalIgnoreCase))
            {
                // HealthCheck kan bruge denne direkte; byg EasyNetQ ud fra HOST/USER/PASS fallback
                var host = config["RABBITMQ_HOST"] ?? "rabbitmq";
                var user = config["RABBITMQ_USER"] ?? config["RABBITMQ_USERNAME"] ?? "guest";
                var pass = config["RABBITMQ_PASS"] ?? config["RABBITMQ_PASSWORD"] ?? "guest";
                var easy = $"host={host};username={user};password={pass};publisherConfirms=true;timeout=60";
                return (easy, overrideConn);
            }
            else
            {
                // Antag EasyNetQ key=value-format; udled AMQP-URI
                var host = GetVal(overrideConn, "host") ?? "rabbitmq";
                var user = GetVal(overrideConn, "username") ?? "guest";
                var pass = GetVal(overrideConn, "password") ?? "guest";
                var amqp = ToAmqpUri(host, user, pass);
                return (overrideConn, amqp);
            }
        }

        var appConn = config.GetConnectionString("RabbitMq");
        if (!string.IsNullOrWhiteSpace(appConn))
        {
            if (appConn.StartsWith("amqp://", StringComparison.OrdinalIgnoreCase))
            {
                var host = config["RABBITMQ_HOST"] ?? "rabbitmq";
                var user = config["RABBITMQ_USER"] ?? config["RABBITMQ_USERNAME"] ?? "guest";
                var pass = config["RABBITMQ_PASS"] ?? config["RABBITMQ_PASSWORD"] ?? "guest";
                var easy = $"host={host};username={user};password={pass};publisherConfirms=true;timeout=60";
                return (easy, appConn);
            }
            else
            {
                var host = GetVal(appConn, "host") ?? "rabbitmq";
                var user = GetVal(appConn, "username") ?? "guest";
                var pass = GetVal(appConn, "password") ?? "guest";
                var amqp = ToAmqpUri(host, user, pass);
                return (appConn, amqp);
            }
        }

        // Fallback: env HOST/USER/PASS eller defaults
        var h = config["RABBITMQ_HOST"] ?? "rabbitmq";
        var u = config["RABBITMQ_USER"] ?? config["RABBITMQ_USERNAME"] ?? "guest";
        var p = config["RABBITMQ_PASS"] ?? config["RABBITMQ_PASSWORD"] ?? "guest";

        var easyDefault = $"host={h};username={u};password={p};publisherConfirms=true;timeout=60";
        var amqpDefault = ToAmqpUri(h, u, p);
        return (easyDefault, amqpDefault);
    }

    private static string ToAmqpUri(string host, string user, string pass)
        => $"amqp://{Uri.EscapeDataString(user)}:{Uri.EscapeDataString(pass)}@{host}/";

    private static string? GetVal(string conn, string key)
    {
        foreach (var part in conn.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = part.Split('=', 2, StringSplitOptions.TrimEntries);
            if (kv.Length == 2 && kv[0].Equals(key, StringComparison.OrdinalIgnoreCase))
                return kv[1];
        }
        return null;
    }
}
