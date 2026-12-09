namespace Worker.Infrastructure.Persistence;

/// <summary>
/// Configuration options for database connection.
/// </summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "JobProcessingDatabase";
    public string Host { get; init; } = string.Empty;
    public int Port { get; init; } = 5432;
    public string Name { get; init; } = string.Empty;
    public string User { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
}