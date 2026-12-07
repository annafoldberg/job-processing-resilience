namespace Api.Services;

public interface IJobService
{
    Task<Guid> SubmitJobAsync(CancellationToken ct);
}