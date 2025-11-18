using System;
using EasyNetQ;
using EasyNetQ.Serialization;
using EasyNetQ.Serialization.NewtonsoftJson;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Presence.Api.Messaging;

public static class MessageClientServiceCollectionExtensions
{
    // ENV skal have højeste prioritet, derefter appsettings, til sidst en fornuftig default.
    public static IServiceCollection AddMessageClient(this IServiceCollection services, IConfiguration config)
    {
        var (easyConn, _) = RabbitMqConfig.Build(config);

        services.AddSingleton<IBus>(_ =>
            RabbitHutch.CreateBus(easyConn, reg =>
            {
                // EasyNetQ 7.8: brug ikke-generisk overload til at vælge Newtonsoft-serializer
                reg.Register(typeof(ISerializer), typeof(NewtonsoftJsonSerializer));
                // Alternativt (factory):
                // reg.Register<ISerializer>(_ => new NewtonsoftJsonSerializer());
            }));

        services.AddSingleton<IMessageClient, RabbitMqMessageClient>();
        return services;
    }
}
