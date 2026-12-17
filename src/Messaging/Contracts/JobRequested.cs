namespace Messaging.Contracts;

/// <summary>
/// Event published when a job is requested.
/// Produced by API, consumed by Worker.
/// </summary>
public sealed record JobRequested(Guid JobId, DateTime RequestedAt);