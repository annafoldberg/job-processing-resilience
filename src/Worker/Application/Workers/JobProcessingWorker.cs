using Messaging.Contracts;
using Messaging.RabbitMQ;
using System.Text.Json;

namespace Application.Workers;

public class JobProcessingWorker : BackgroundService
{
    private readonly IEventConsumer _consumer;
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    public JobProcessingWorker(IEventConsumer consumer)
    {
        _consumer = consumer;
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

        // Simulate job processing
        await Task.Delay(TimeSpan.FromSeconds(10), ct);

        return true; // Ack
    }
}
