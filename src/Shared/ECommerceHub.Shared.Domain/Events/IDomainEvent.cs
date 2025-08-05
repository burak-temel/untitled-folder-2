namespace ECommerceHub.Shared.Domain.Events;

/// <summary>
/// Interface for domain events that represent something important that happened in the domain
/// </summary>
public interface IDomainEvent
{
    /// <summary>
    /// Unique identifier for the event
    /// </summary>
    Guid EventId { get; }

    /// <summary>
    /// Timestamp when the event occurred
    /// </summary>
    DateTime OccurredAt { get; }

    /// <summary>
    /// Version of the event for schema evolution
    /// </summary>
    int EventVersion { get; }
}