namespace Domain.Entities;

public class ProcessingAttempt
{
    public Guid Id { get; set; }
    public Guid JobId { get; set; }
    public string PodId { get; set; } = string.Empty;
    public bool Redelivered { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? SkippedAt { get; set; }
}