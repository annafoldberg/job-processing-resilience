namespace Messaging.RabbitMQ;

/// <summary>
/// Enables access to RabbitMQ's Redelivered property.
/// </summary>
public sealed record MessageDelivery(ReadOnlyMemory<byte> Body, bool Redelivered);