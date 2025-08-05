namespace ECommerceHub.Shared.Domain.Events.Commands;

/// <summary>
/// Base class for all command messages
/// </summary>
public abstract class BaseCommand
{
    /// <summary>
    /// Unique identifier for the command
    /// </summary>
    public Guid CommandId { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Timestamp when the command was created
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Correlation identifier for tracking related messages
    /// </summary>
    public string CorrelationId { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// User or system that initiated the command
    /// </summary>
    public string InitiatedBy { get; set; } = string.Empty;

    /// <summary>
    /// Command timeout in seconds
    /// </summary>
    public int TimeoutSeconds { get; set; } = 30;
}