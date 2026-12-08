using Application.Workers;
using Infrastructure.HealthChecks;
using Messaging.RabbitMQ;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMessaging(builder.Configuration);
builder.Services.AddHostedService<JobProcessingWorker>();

builder.Services.AddHealthChecks()
    .AddCheck("self",
        () => HealthCheckResult.Healthy(),
        tags: new[] { "live" })
    .AddCheck<WorkerReadinessHealthCheck>(
        "rabbitmq-consumer",
        tags: new[] { "ready" });

var app = builder.Build();

app.MapHealthChecks("/healthz/live", new HealthCheckOptions
{
    Predicate = r => r.Tags.Contains("live")
});
app.MapHealthChecks("/healthz/ready", new HealthCheckOptions
{
    Predicate = r => r.Tags.Contains("ready")
});

app.Run();