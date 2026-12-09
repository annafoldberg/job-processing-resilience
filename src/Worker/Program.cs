using Application.Workers;
using Infrastructure.HealthChecks;
using Messaging.RabbitMQ;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Worker.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHostedService<JobProcessingWorker>();
builder.Services.AddMessaging(builder.Configuration);
builder.Services.AddPersistence(builder.Configuration);

builder.Services.AddHealthChecks()
    .AddCheck("self",
        () => HealthCheckResult.Healthy(),
        tags: new[] { "live" })
    .AddCheck<WorkerReadinessHealthCheck>(
        "rabbitmq-consumer",
        tags: new[] { "ready" });

var app = builder.Build();

await app.MigrateDatabaseAsync();

app.MapHealthChecks("/healthz/live", new HealthCheckOptions
{
    Predicate = r => r.Tags.Contains("live")
});
app.MapHealthChecks("/healthz/ready", new HealthCheckOptions
{
    Predicate = r => r.Tags.Contains("ready")
});

app.Run();