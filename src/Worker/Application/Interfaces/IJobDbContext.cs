using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Application.Interfaces;

/// <summary>
/// Defines the job database context.
/// </summary>
public interface IJobDbContext
{
    DbSet<Job> Jobs { get; }
    DbSet<ProcessingAttempt> ProcessingAttempts { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}