using Application.Interfaces;
using Domain.Entities;
using Messaging.Contracts;
using Messaging.RabbitMQ;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Application.Workers;

public class JobProcessingWorker : BackgroundService
{
    private readonly IEventConsumer _consumer;
    private IServiceScopeFactory _scopeFactory;
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    public JobProcessingWorker(IEventConsumer consumer, IServiceScopeFactory scopeFactory)
    {
        _consumer = consumer;
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        const string queue = "worker.job-requested";

        while (!ct.IsCancellationRequested)
        {
            try
            {
                await _consumer.SubscribeAsync(queue, Exchanges.JobRequested, ct);
                await _consumer.RunAsync(HandleJobRequestedAsync, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch
            {
                await Task.Delay(TimeSpan.FromSeconds(3), ct);
            }
        }
    }


    private async Task<bool> HandleJobRequestedAsync(MessageDelivery delivery, CancellationToken ct)
    {
        var payload = JsonSerializer.Deserialize<JobRequested>(delivery.Body.Span, JsonOpts);

        if (payload is null) return false;

        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<IJobDbContext>();

        // Retrieve or register job
        var job = await context.Jobs.FirstOrDefaultAsync(j => j.Id == payload.JobId, ct);

        if (job is null)
        {
            job = new Job
            {
                Id = payload.JobId,
                RequestedAt = payload.RequestedAt
            };

            context.Jobs.Add(job);
        }

        // Register processing attempt
        var attempt = new ProcessingAttempt
        {
            Id = Guid.NewGuid(),
            JobId = job.Id,
            PodId = Environment.MachineName,
            Redelivered = delivery.Redelivered,
            StartedAt = DateTime.UtcNow
        };

        context.ProcessingAttempts.Add(attempt);

        // Skip processing if job has already been completed
        if (job.CompletedAt is not null)
        {
            attempt.SkippedAt = DateTime.UtcNow;
            await context.SaveChangesAsync(ct);

            return true; // Ack
        }

        // Persist job and processing attempt
        await context.SaveChangesAsync(ct);

        // Simulate job processing with fixed duration
        await Task.Delay(TimeSpan.FromSeconds(10), ct);

        // Register successful completion
        var completedAt = DateTime.UtcNow;

        job.CompletedAt = completedAt;
        attempt.CompletedAt = completedAt;

        await context.SaveChangesAsync(ct);

        return true; // Ack
    }

    public override async Task StopAsync(CancellationToken ct)
    {
        try
        {
            // Graceful shutdown of consumer
            await _consumer.StopAsync(ct);
        }
        finally
        {
            await base.StopAsync(ct);
        }
    }
}
