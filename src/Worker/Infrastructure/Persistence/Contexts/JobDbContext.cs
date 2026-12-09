using Application.Interfaces;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Contexts;

public class JobDbContext : DbContext, IJobDbContext
{
    public JobDbContext(DbContextOptions<JobDbContext> options) : base(options) {}

    public DbSet<Job> Jobs { get; set; }
    public DbSet<ProcessingAttempt> ProcessingAttempts { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(JobDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}