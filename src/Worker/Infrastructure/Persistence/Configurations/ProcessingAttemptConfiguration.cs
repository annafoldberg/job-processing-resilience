using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public sealed class ProcessingAttemptConfiguration : IEntityTypeConfiguration<ProcessingAttempt>
{
    public void Configure(EntityTypeBuilder<ProcessingAttempt> builder)
    {
        builder.ToTable("processing_attempts");

        builder.HasKey(j => j.Id);
        
        builder.Property(j => j.Id)
            .HasColumnName("id");

        builder.Property(j => j.JobId)
            .HasColumnName("job_id")
            .IsRequired();

        builder.Property(j => j.PodId)
            .HasColumnName("pod_id")
            .IsRequired();

        builder.Property(j => j.Redelivered)
            .HasColumnName("redelivered")
            .IsRequired();

        builder.Property(j => j.StartedAt)
            .HasColumnName("started_at")
            .IsRequired();

        builder.Property(j => j.CompletedAt)
            .HasColumnName("completed_at");

        builder.Property(j => j.SkippedAt)
            .HasColumnName("skipped_at");

        builder.HasOne<Job>()
            .WithMany()
            .HasForeignKey(j => j.JobId);
    }
}