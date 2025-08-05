using ECommerceHub.Shared.Domain.Entities;

namespace ECommerceHub.StockService.Domain.Entities;

/// <summary>
/// Represents a warehouse where stock is held
/// </summary>
public class Warehouse : BaseEntity, IAggregateRoot
{
    private readonly List<StockItem> _stockItems = new();

    /// <summary>
    /// Warehouse name
    /// </summary>
    public string Name { get; private set; }

    /// <summary>
    /// Warehouse code for identification
    /// </summary>
    public string Code { get; private set; }

    /// <summary>
    /// Physical location/address of the warehouse
    /// </summary>
    public string Location { get; private set; }

    /// <summary>
    /// Contact information for the warehouse
    /// </summary>
    public string? ContactInfo { get; private set; }

    /// <summary>
    /// Manager or responsible person
    /// </summary>
    public string? Manager { get; private set; }

    /// <summary>
    /// Whether the warehouse is currently active
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Maximum capacity of the warehouse
    /// </summary>
    public int? MaxCapacity { get; private set; }

    /// <summary>
    /// Current utilization percentage
    /// </summary>
    public decimal UtilizationPercentage { get; private set; }

    /// <summary>
    /// Read-only collection of stock items in this warehouse
    /// </summary>
    public IReadOnlyList<StockItem> StockItems => _stockItems.AsReadOnly();

    // Private constructor for EF Core
    private Warehouse()
    {
        Name = string.Empty;
        Code = string.Empty;
        Location = string.Empty;
    }

    /// <summary>
    /// Creates a new warehouse
    /// </summary>
    public Warehouse(string name, string code, string location, string? contactInfo = null, string? manager = null, int? maxCapacity = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Warehouse name cannot be empty", nameof(name));

        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Warehouse code cannot be empty", nameof(code));

        if (string.IsNullOrWhiteSpace(location))
            throw new ArgumentException("Warehouse location cannot be empty", nameof(location));

        if (maxCapacity.HasValue && maxCapacity.Value <= 0)
            throw new ArgumentException("Max capacity must be positive", nameof(maxCapacity));

        Name = name.Trim();
        Code = code.Trim().ToUpperInvariant();
        Location = location.Trim();
        ContactInfo = contactInfo?.Trim();
        Manager = manager?.Trim();
        MaxCapacity = maxCapacity;
        IsActive = true;
        UtilizationPercentage = 0;
    }

    /// <summary>
    /// Updates warehouse information
    /// </summary>
    public void UpdateInfo(string name, string location, string? contactInfo = null, string? manager = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Warehouse name cannot be empty", nameof(name));

        if (string.IsNullOrWhiteSpace(location))
            throw new ArgumentException("Warehouse location cannot be empty", nameof(location));

        Name = name.Trim();
        Location = location.Trim();
        ContactInfo = contactInfo?.Trim();
        Manager = manager?.Trim();
        UpdateTimestamp();
    }

    /// <summary>
    /// Sets the maximum capacity
    /// </summary>
    public void SetMaxCapacity(int maxCapacity)
    {
        if (maxCapacity <= 0)
            throw new ArgumentException("Max capacity must be positive", nameof(maxCapacity));

        MaxCapacity = maxCapacity;
        RecalculateUtilization();
        UpdateTimestamp();
    }

    /// <summary>
    /// Activates the warehouse
    /// </summary>
    public void Activate()
    {
        if (IsActive)
            return;

        IsActive = true;
        UpdateTimestamp();
    }

    /// <summary>
    /// Deactivates the warehouse
    /// </summary>
    public void Deactivate()
    {
        if (!IsActive)
            return;

        // Check if there are any stock items before deactivating
        if (_stockItems.Any(si => si.QuantityAvailable > 0))
            throw new InvalidOperationException("Cannot deactivate warehouse with available stock");

        IsActive = false;
        UpdateTimestamp();
    }

    /// <summary>
    /// Recalculates the utilization percentage
    /// </summary>
    public void RecalculateUtilization()
    {
        if (!MaxCapacity.HasValue || MaxCapacity.Value == 0)
        {
            UtilizationPercentage = 0;
            return;
        }

        var totalQuantity = _stockItems.Sum(si => si.QuantityAvailable + si.QuantityReserved);
        UtilizationPercentage = Math.Round((decimal)totalQuantity / MaxCapacity.Value * 100, 2);
        UpdateTimestamp();
    }

    /// <summary>
    /// Checks if the warehouse has capacity for additional stock
    /// </summary>
    public bool HasCapacityFor(int quantity)
    {
        if (!MaxCapacity.HasValue)
            return true; // Unlimited capacity

        var currentQuantity = _stockItems.Sum(si => si.QuantityAvailable + si.QuantityReserved);
        return (currentQuantity + quantity) <= MaxCapacity.Value;
    }
}