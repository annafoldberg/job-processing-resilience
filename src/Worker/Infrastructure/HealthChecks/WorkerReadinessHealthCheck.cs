using Messaging.RabbitMQ;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Infrastructure.HealthChecks;

public sealed class WorkerReadinessHealthCheck : IHealthCheck
{
    private readonly IEventConsumer _consumer;

    public WorkerReadinessHealthCheck(IEventConsumer consumer)
    {
        _consumer = consumer;
    }

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        return Task.FromResult(_consumer.IsReady ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy());
    }
}