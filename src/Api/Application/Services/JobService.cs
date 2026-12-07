using Messaging.Contracts;
using Messaging.RabbitMQ;

namespace Api.Services;

public class JobService : IJobService
{
    private readonly IEventPublisher _publisher;

    public JobService(IEventPublisher publisher)
    {
        _publisher = publisher;
    }

    public async Task<Guid> SubmitJobAsync(CancellationToken ct)
    {
        var jobId = Guid.NewGuid();
        var message = new JobRequested(jobId, DateTime.UtcNow);

        await _publisher.PublishAsync(Exchanges.JobRequested, "", message, ct: ct);

        return jobId;
    }
}