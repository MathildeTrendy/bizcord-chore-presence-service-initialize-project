// apps/presence-microservice/src/Presence.Api/Program.cs

using System;
using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

using Presence.Api.Domain; 
using Presence.Api.Domain.Time;                 
using Presence.Api.Domain.Repositories;
using Presence.Api.Infrastructure;
using Presence.Api.Messaging;
using Presence.Api.Services;
using PresenceMicroservice.Shared.v1;

var builder = WebApplication.CreateBuilder(args);

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// RabbitMQ / Message client
builder.Services.AddMessageClient(builder.Configuration);

// Domain infra + services
builder.Services.AddSingleton<IUserPresenceRepository, InMemoryUserPresenceRepository>();
builder.Services.AddSingleton<IClock, SystemClock>();  // <-- clock DI
builder.Services.AddSingleton<IPresenceService, PresenceService>();
builder.Services.AddSingleton<IDelay, SystemDelay>();

// ---- HealthChecks (RabbitMQ) ----
// Brug fælles config til både EasyNetQ og HealthChecks
var (_, amqpUri) = RabbitMqConfig.Build(builder.Configuration);
builder.Services.AddHealthChecks()
    .AddRabbitMQ(rabbitConnectionString: amqpUri, name: "rabbitmq", timeout: TimeSpan.FromSeconds(3));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Health endpoint: returnerer 'Healthy/Degraded/Unhealthy' + detaljer i JSON
app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

// -------- REST: CRUD + heartbeat --------

// GET /presence        -> alle
app.MapGet("/presence", (IPresenceService svc) =>
{
    var list = svc.GetAll();
    return Results.Ok(list);
})
.WithName("GetAllPresence")
.Produces<List<PresenceDto>>(StatusCodes.Status200OK);

// GET /presence/{userId} -> én
app.MapGet("/presence/{userId}", (string userId, IPresenceService svc) =>
{
    if (string.IsNullOrWhiteSpace(userId)) return Results.BadRequest("userId is required.");
    var dto = svc.Get(userId);
    return dto is null ? Results.NotFound() : Results.Ok(dto);
})
.WithName("GetPresenceById")
.Produces<PresenceDto>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status404NotFound)
.Produces(StatusCodes.Status400BadRequest);

// POST /presence       -> create
app.MapPost("/presence", (PresenceUpsertRequest body, IPresenceService svc) =>
{
    if (string.IsNullOrWhiteSpace(body.UserId)) return Results.BadRequest("userId is required.");
    if (!IsValidStatus(body.Status)) return Results.BadRequest($"Invalid status '{body.Status}'.");

    try
    {
        var created = svc.Create(body.UserId, body.Status);
        return Results.Created($"/presence/{created.UserId}", created);
    }
    catch (InvalidOperationException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
})
.WithName("CreatePresence")
.Produces<PresenceDto>(StatusCodes.Status201Created)
.Produces(StatusCodes.Status400BadRequest)
.Produces(StatusCodes.Status409Conflict);

// PUT /presence/{userId} -> update (idempotent)
app.MapPut("/presence/{userId}", (string userId, PresenceUpsertRequest body, IPresenceService svc) =>
{
    if (string.IsNullOrWhiteSpace(userId) || !string.Equals(userId, body.UserId, StringComparison.OrdinalIgnoreCase))
        return Results.BadRequest("Route userId must match body.userId.");
    if (!IsValidStatus(body.Status)) return Results.BadRequest($"Invalid status '{body.Status}'.");

    try
    {
        var updated = svc.Update(userId, body.Status);
        return Results.Ok(updated);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
})
.WithName("UpdatePresence")
.Produces<PresenceDto>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status400BadRequest);

// DELETE /presence/{userId}
app.MapDelete("/presence/{userId}", (string userId, IPresenceService svc) =>
{
    if (string.IsNullOrWhiteSpace(userId)) return Results.BadRequest("userId is required.");
    var ok = svc.Delete(userId);
    return ok ? Results.NoContent() : Results.NotFound();
})
.WithName("DeletePresence")
.Produces(StatusCodes.Status204NoContent)
.Produces(StatusCodes.Status404NotFound)
.Produces(StatusCodes.Status400BadRequest);

// POST /presence/{userId}/heartbeat  -> implicit online + lastSeen bump
app.MapPost("/presence/{userId}/heartbeat", (string userId, IPresenceService svc) =>
{
    if (string.IsNullOrWhiteSpace(userId)) return Results.BadRequest("userId is required.");
    var updated = svc.Update(userId, PresenceStatusValues.Online);
    return Results.Ok(updated);
})
.WithName("PresenceHeartbeat")
.Produces<PresenceDto>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status400BadRequest);

app.Run();

static bool IsValidStatus(string s)
{
    var v = s?.ToLowerInvariant();
    return v == PresenceStatusValues.Online || v == PresenceStatusValues.Offline;
}

// 👇 Denne linje gør Program synlig for WebApplicationFactory i integrationstests
public partial class Program { }
