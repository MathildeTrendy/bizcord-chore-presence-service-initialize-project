using System;
using System.Collections.Generic;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Presence.Api.Messaging;
using Xunit;

namespace Presence.Api.UnitTests.Infrastructure;

public class RabbitMqConfigTests
{
    [Fact]
    public void Build_Uses_RABBITMQ_CONNECTION_Amqp_Uri_WhenEnvVarIsSet()
    {
        // Arrange: Sæt rigtig environment variable, da Build() læser via Environment.GetEnvironmentVariable
        var original = Environment.GetEnvironmentVariable("RABBITMQ_CONNECTION");
        try
        {
            Environment.SetEnvironmentVariable("RABBITMQ_CONNECTION", "amqp://user:pass@my-host/");

            // IConfiguration kan være tom her – metoden læser env direkte først.
            var cfg = new ConfigurationBuilder().Build();

            // Act
            var (easy, amqp) = RabbitMqConfig.Build(cfg);

            // Assert
            amqp.Should().Be("amqp://user:pass@my-host/");
            // EasyNetQ-conn i dette branch bygges ud fra HOST/USER/PASS fallback (da vi gav en amqp:// som override)
            // Vi forventer derfor et key=value-format med host/username/password-nøgler
            easy.Should().Contain("host=").And.Contain("username=").And.Contain("password=");
        }
        finally
        {
            // Clean up
            Environment.SetEnvironmentVariable("RABBITMQ_CONNECTION", original);
        }
    }

    [Fact]
    public void Build_Uses_RABBITMQ_CONNECTION_KeyValue_WhenEnvVarIsSet()
    {
        // Arrange: Her giver vi et key=value-format direkte i env variablen
        var original = Environment.GetEnvironmentVariable("RABBITMQ_CONNECTION");
        try
        {
            Environment.SetEnvironmentVariable(
                "RABBITMQ_CONNECTION",
                "host=my-host;username=me;password=secret"
            );

            var cfg = new ConfigurationBuilder().Build();

            // Act
            var (easy, amqp) = RabbitMqConfig.Build(cfg);

            // Assert
            easy.Should().Be("host=my-host;username=me;password=secret");
            amqp.Should().Be("amqp://me:secret@my-host/");
        }
        finally
        {
            Environment.SetEnvironmentVariable("RABBITMQ_CONNECTION", original);
        }
    }

    [Fact]
    public void Build_From_ConnectionString_KeyValue_Pattern_ReturnsGivenEasyNetQ_AndBuildsAmqp()
    {
        // Arrange: Vi bruger ConnectionStrings:RabbitMq i key=value-format
        var dict = new Dictionary<string, string?>
        {
            ["ConnectionStrings:RabbitMq"] = "host=my-host;username=me;password=secret"
        };
        var cfg = new ConfigurationBuilder().AddInMemoryCollection(dict!).Build();

        // Act
        var (easy, amqp) = RabbitMqConfig.Build(cfg);

        // Assert: Implementationen returnerer præcis input som EasyNetQ-conn (uden ekstra flags)
        easy.Should().Be("host=my-host;username=me;password=secret");
        amqp.Should().Be("amqp://me:secret@my-host/");
    }

    [Fact]
    public void Build_Fallbacks_To_HostUserPass_Env_Variables_WhenNothingElseProvided()
    {
        // Arrange: Nulstil relevante env vars for et rent fallback-scenarie
        var origConn = Environment.GetEnvironmentVariable("RABBITMQ_CONNECTION");
        var origHost = Environment.GetEnvironmentVariable("RABBITMQ_HOST");
        var origUser = Environment.GetEnvironmentVariable("RABBITMQ_USER");
        var origPass = Environment.GetEnvironmentVariable("RABBITMQ_PASS");

        try
        {
            Environment.SetEnvironmentVariable("RABBITMQ_CONNECTION", null);
            Environment.SetEnvironmentVariable("RABBITMQ_HOST", "custom-host");
            Environment.SetEnvironmentVariable("RABBITMQ_USER", "alice");
            Environment.SetEnvironmentVariable("RABBITMQ_PASS", "wonderland");

            // VIGTIGT: Tilføj env-variabler som configuration provider
            var cfg = new ConfigurationBuilder()
                .AddEnvironmentVariables()
                .Build();

            // Act
            var (easy, amqp) = RabbitMqConfig.Build(cfg);

            // Assert
            easy.Should().Be("host=custom-host;username=alice;password=wonderland;publisherConfirms=true;timeout=60");
            amqp.Should().Be("amqp://alice:wonderland@custom-host/");
        }
        finally
        {
            // Clean up
            Environment.SetEnvironmentVariable("RABBITMQ_CONNECTION", origConn);
            Environment.SetEnvironmentVariable("RABBITMQ_HOST", origHost);
            Environment.SetEnvironmentVariable("RABBITMQ_USER", origUser);
            Environment.SetEnvironmentVariable("RABBITMQ_PASS", origPass);
        }
    }

}
