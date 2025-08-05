using ECommerceHub.StockService.Domain.Entities;
using ECommerceHub.StockService.Domain.Enums;
using ECommerceHub.Shared.Domain.ValueObjects;
using ECommerceHub.Shared.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ECommerceHub.StockService.Infrastructure.Persistence;

/// <summary>
/// Stock Service database context
/// </summary>
public class StockDbContext : BaseDbContext
{
    private readonly ILogger<BaseDbContext> _logger;
    
    public StockDbContext(DbContextOptions<StockDbContext> options, ILogger<BaseDbContext> logger)
        : base(options, logger)
    {
        _logger = logger;
    }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<StockItem> StockItems => Set<StockItem>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<StockReservation> StockReservations => Set<StockReservation>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply configurations
        ConfigureProductEntity(modelBuilder);
        ConfigureWarehouseEntity(modelBuilder);
        ConfigureStockItemEntity(modelBuilder);
        ConfigureStockMovementEntity(modelBuilder);
        ConfigureStockReservationEntity(modelBuilder);
        ConfigureIndexes(modelBuilder);
        ConfigureQueryFilters(modelBuilder);
    }

    private static void ConfigureProductEntity(ModelBuilder modelBuilder)
    {
        var productEntity = modelBuilder.Entity<Product>();

        // Table configuration
        productEntity.ToTable("Products");

        // Primary key
        productEntity.HasKey(p => p.Id);

        // Properties
        productEntity.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(200);

        productEntity.Property(p => p.Description)
            .IsRequired()
            .HasMaxLength(1000);

        productEntity.Property(p => p.SKU)
            .IsRequired()
            .HasMaxLength(50);

        productEntity.Property(p => p.CategoryId)
            .IsRequired();

        productEntity.Property(p => p.MinimumStockLevel)
            .IsRequired()
            .HasDefaultValue(0);

        productEntity.Property(p => p.Dimensions)
            .HasMaxLength(100);

        productEntity.Property(p => p.Weight)
            .HasColumnType("decimal(10,3)");

        productEntity.Property(p => p.Barcode)
            .HasMaxLength(50);

        productEntity.Property(p => p.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        productEntity.Property(p => p.IsAvailableForSale)
            .IsRequired()
            .HasDefaultValue(true);

        // Configure Tags as JSON column
        productEntity.Property(p => p.Tags)
            .HasConversion(
                v => string.Join(',', v),
                v => v.Split(',', StringSplitOptions.RemoveEmptyEntries))
            .HasColumnType("text");

        // Configure Money value objects
        productEntity.OwnsOne(p => p.Price, money =>
        {
            money.Property(m => m.Amount)
                .HasColumnName("Price")
                .HasColumnType("decimal(18,2)")
                .IsRequired();
            money.Property(m => m.Currency)
                .HasColumnName("PriceCurrency")
                .HasMaxLength(3)
                .IsRequired();
        });

        productEntity.OwnsOne(p => p.CostPrice, money =>
        {
            money.Property(m => m.Amount)
                .HasColumnName("CostPrice")
                .HasColumnType("decimal(18,2)");
            money.Property(m => m.Currency)
                .HasColumnName("CostPriceCurrency")
                .HasMaxLength(3);
        });

        // Relationships
        productEntity.HasMany(p => p.StockItems)
            .WithOne(si => si.Product)
            .HasForeignKey(si => si.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        // Unique constraints
        productEntity.HasIndex(p => p.SKU)
            .IsUnique();

        // Optimistic concurrency
        productEntity.Property(p => p.Version)
            .IsRowVersion();
    }

    private static void ConfigureWarehouseEntity(ModelBuilder modelBuilder)
    {
        var warehouseEntity = modelBuilder.Entity<Warehouse>();

        // Table configuration
        warehouseEntity.ToTable("Warehouses");

        // Primary key
        warehouseEntity.HasKey(w => w.Id);

        // Properties
        warehouseEntity.Property(w => w.Name)
            .IsRequired()
            .HasMaxLength(200);

        warehouseEntity.Property(w => w.Code)
            .IsRequired()
            .HasMaxLength(20);

        warehouseEntity.Property(w => w.Location)
            .IsRequired()
            .HasMaxLength(500);

        warehouseEntity.Property(w => w.ContactInfo)
            .HasMaxLength(200);

        warehouseEntity.Property(w => w.Manager)
            .HasMaxLength(100);

        warehouseEntity.Property(w => w.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        warehouseEntity.Property(w => w.MaxCapacity);

        warehouseEntity.Property(w => w.UtilizationPercentage)
            .HasColumnType("decimal(5,2)")
            .HasDefaultValue(0);

        // Relationships
        warehouseEntity.HasMany(w => w.StockItems)
            .WithOne(si => si.Warehouse)
            .HasForeignKey(si => si.WarehouseId)
            .OnDelete(DeleteBehavior.Cascade);

        // Unique constraints
        warehouseEntity.HasIndex(w => w.Code)
            .IsUnique();

        // Optimistic concurrency
        warehouseEntity.Property(w => w.Version)
            .IsRowVersion();
    }

    private static void ConfigureStockItemEntity(ModelBuilder modelBuilder)
    {
        var stockItemEntity = modelBuilder.Entity<StockItem>();

        // Table configuration
        stockItemEntity.ToTable("StockItems");

        // Primary key
        stockItemEntity.HasKey(si => si.Id);

        // Properties
        stockItemEntity.Property(si => si.ProductId)
            .IsRequired();

        stockItemEntity.Property(si => si.WarehouseId)
            .IsRequired();

        stockItemEntity.Property(si => si.QuantityAvailable)
            .IsRequired()
            .HasDefaultValue(0);

        stockItemEntity.Property(si => si.QuantityReserved)
            .IsRequired()
            .HasDefaultValue(0);

        stockItemEntity.Property(si => si.ReorderLevel)
            .IsRequired()
            .HasDefaultValue(0);

        stockItemEntity.Property(si => si.ReorderQuantity)
            .IsRequired()
            .HasDefaultValue(0);

        stockItemEntity.Property(si => si.Location)
            .HasMaxLength(100);

        stockItemEntity.Property(si => si.ExpiryDate);

        stockItemEntity.Property(si => si.BatchNumber)
            .HasMaxLength(50);

        stockItemEntity.Property(si => si.LastStockTakeDate);

        // Relationships
        stockItemEntity.HasOne(si => si.Product)
            .WithMany(p => p.StockItems)
            .HasForeignKey(si => si.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        stockItemEntity.HasOne(si => si.Warehouse)
            .WithMany(w => w.StockItems)
            .HasForeignKey(si => si.WarehouseId)
            .OnDelete(DeleteBehavior.Cascade);

        stockItemEntity.HasMany<StockMovement>()
            .WithOne()
            .HasForeignKey(sm => new { sm.ProductId, sm.WarehouseId })
            .HasPrincipalKey(si => new { si.ProductId, si.WarehouseId })
            .OnDelete(DeleteBehavior.Cascade);

        // Unique constraints
        stockItemEntity.HasIndex(si => new { si.ProductId, si.WarehouseId })
            .IsUnique();

        // Optimistic concurrency - Critical for stock management
        stockItemEntity.Property(si => si.Version)
            .IsRowVersion();
    }

    private static void ConfigureStockMovementEntity(ModelBuilder modelBuilder)
    {
        var stockMovementEntity = modelBuilder.Entity<StockMovement>();

        // Table configuration
        stockMovementEntity.ToTable("StockMovements");

        // Primary key
        stockMovementEntity.HasKey(sm => sm.Id);

        // Properties
        stockMovementEntity.Property(sm => sm.ProductId)
            .IsRequired();

        stockMovementEntity.Property(sm => sm.WarehouseId)
            .IsRequired();

        stockMovementEntity.Property(sm => sm.MovementType)
            .IsRequired()
            .HasConversion<string>();

        stockMovementEntity.Property(sm => sm.Quantity)
            .IsRequired();

        stockMovementEntity.Property(sm => sm.ReferenceId)
            .HasMaxLength(100);

        stockMovementEntity.Property(sm => sm.Notes)
            .HasMaxLength(500);

        stockMovementEntity.Property(sm => sm.MovementTimestamp)
            .IsRequired()
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        stockMovementEntity.Property(sm => sm.PreviousStockLevel)
            .IsRequired()
            .HasDefaultValue(0);

        stockMovementEntity.Property(sm => sm.NewStockLevel)
            .IsRequired()
            .HasDefaultValue(0);

        stockMovementEntity.Property(sm => sm.InitiatedBy)
            .HasMaxLength(100);

        stockMovementEntity.Property(sm => sm.SourceWarehouseId);

        stockMovementEntity.Property(sm => sm.DestinationWarehouseId);

        stockMovementEntity.Property(sm => sm.UnitCost)
            .HasColumnType("decimal(18,4)");

        stockMovementEntity.Property(sm => sm.TotalCost)
            .HasColumnType("decimal(18,2)");

        // Relationships
        stockMovementEntity.HasOne(sm => sm.Product)
            .WithMany()
            .HasForeignKey(sm => sm.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        stockMovementEntity.HasOne(sm => sm.Warehouse)
            .WithMany()
            .HasForeignKey(sm => sm.WarehouseId)
            .OnDelete(DeleteBehavior.Cascade);

        stockMovementEntity.HasOne(sm => sm.SourceWarehouse)
            .WithMany()
            .HasForeignKey(sm => sm.SourceWarehouseId)
            .OnDelete(DeleteBehavior.SetNull);

        stockMovementEntity.HasOne(sm => sm.DestinationWarehouse)
            .WithMany()
            .HasForeignKey(sm => sm.DestinationWarehouseId)
            .OnDelete(DeleteBehavior.SetNull);

        // No optimistic concurrency for movements as they are immutable audit records
    }

    private static void ConfigureStockReservationEntity(ModelBuilder modelBuilder)
    {
        var stockReservationEntity = modelBuilder.Entity<StockReservation>();

        // Table configuration
        stockReservationEntity.ToTable("StockReservations");

        // Primary key
        stockReservationEntity.HasKey(sr => sr.Id);

        // Properties
        stockReservationEntity.Property(sr => sr.ProductId)
            .IsRequired();

        stockReservationEntity.Property(sr => sr.WarehouseId)
            .IsRequired();

        stockReservationEntity.Property(sr => sr.OrderId)
            .IsRequired();

        stockReservationEntity.Property(sr => sr.OrderLineItemId);

        stockReservationEntity.Property(sr => sr.Quantity)
            .IsRequired();

        stockReservationEntity.Property(sr => sr.ExpiresAt)
            .IsRequired();

        stockReservationEntity.Property(sr => sr.Status)
            .IsRequired()
            .HasConversion<string>();

        stockReservationEntity.Property(sr => sr.Reference)
            .HasMaxLength(100);

        stockReservationEntity.Property(sr => sr.Reason)
            .HasMaxLength(500);

        stockReservationEntity.Property(sr => sr.ConfirmedAt);

        stockReservationEntity.Property(sr => sr.CancelledAt);

        // Relationships
        stockReservationEntity.HasOne(sr => sr.Product)
            .WithMany()
            .HasForeignKey(sr => sr.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        stockReservationEntity.HasOne(sr => sr.Warehouse)
            .WithMany()
            .HasForeignKey(sr => sr.WarehouseId)
            .OnDelete(DeleteBehavior.Cascade);

        // Optimistic concurrency
        stockReservationEntity.Property(sr => sr.Version)
            .IsRowVersion();
    }

    private static void ConfigureIndexes(ModelBuilder modelBuilder)
    {
        // Product indexes
        modelBuilder.Entity<Product>()
            .HasIndex(p => p.CategoryId)
            .HasDatabaseName("IX_Products_CategoryId");

        modelBuilder.Entity<Product>()
            .HasIndex(p => p.IsActive)
            .HasDatabaseName("IX_Products_IsActive");

        modelBuilder.Entity<Product>()
            .HasIndex(p => p.IsAvailableForSale)
            .HasDatabaseName("IX_Products_IsAvailableForSale");

        modelBuilder.Entity<Product>()
            .HasIndex(p => p.Barcode)
            .HasDatabaseName("IX_Products_Barcode");

        // Warehouse indexes
        modelBuilder.Entity<Warehouse>()
            .HasIndex(w => w.IsActive)
            .HasDatabaseName("IX_Warehouses_IsActive");

        // StockItem indexes
        modelBuilder.Entity<StockItem>()
            .HasIndex(si => si.ProductId)
            .HasDatabaseName("IX_StockItems_ProductId");

        modelBuilder.Entity<StockItem>()
            .HasIndex(si => si.WarehouseId)
            .HasDatabaseName("IX_StockItems_WarehouseId");

        modelBuilder.Entity<StockItem>()
            .HasIndex(si => si.QuantityAvailable)
            .HasDatabaseName("IX_StockItems_QuantityAvailable");

        modelBuilder.Entity<StockItem>()
            .HasIndex(si => si.ExpiryDate)
            .HasDatabaseName("IX_StockItems_ExpiryDate");

        modelBuilder.Entity<StockItem>()
            .HasIndex(si => si.BatchNumber)
            .HasDatabaseName("IX_StockItems_BatchNumber");

        // StockMovement indexes
        modelBuilder.Entity<StockMovement>()
            .HasIndex(sm => sm.ProductId)
            .HasDatabaseName("IX_StockMovements_ProductId");

        modelBuilder.Entity<StockMovement>()
            .HasIndex(sm => sm.WarehouseId)
            .HasDatabaseName("IX_StockMovements_WarehouseId");

        modelBuilder.Entity<StockMovement>()
            .HasIndex(sm => sm.MovementType)
            .HasDatabaseName("IX_StockMovements_MovementType");

        modelBuilder.Entity<StockMovement>()
            .HasIndex(sm => sm.MovementTimestamp)
            .HasDatabaseName("IX_StockMovements_MovementTimestamp");

        modelBuilder.Entity<StockMovement>()
            .HasIndex(sm => sm.ReferenceId)
            .HasDatabaseName("IX_StockMovements_ReferenceId");

        modelBuilder.Entity<StockMovement>()
            .HasIndex(sm => new { sm.ProductId, sm.MovementTimestamp })
            .HasDatabaseName("IX_StockMovements_ProductId_MovementTimestamp");

        modelBuilder.Entity<StockMovement>()
            .HasIndex(sm => new { sm.WarehouseId, sm.MovementTimestamp })
            .HasDatabaseName("IX_StockMovements_WarehouseId_MovementTimestamp");

        // StockReservation indexes
        modelBuilder.Entity<StockReservation>()
            .HasIndex(sr => sr.ProductId)
            .HasDatabaseName("IX_StockReservations_ProductId");

        modelBuilder.Entity<StockReservation>()
            .HasIndex(sr => sr.WarehouseId)
            .HasDatabaseName("IX_StockReservations_WarehouseId");

        modelBuilder.Entity<StockReservation>()
            .HasIndex(sr => sr.OrderId)
            .HasDatabaseName("IX_StockReservations_OrderId");

        modelBuilder.Entity<StockReservation>()
            .HasIndex(sr => sr.Status)
            .HasDatabaseName("IX_StockReservations_Status");

        modelBuilder.Entity<StockReservation>()
            .HasIndex(sr => sr.ExpiresAt)
            .HasDatabaseName("IX_StockReservations_ExpiresAt");

        modelBuilder.Entity<StockReservation>()
            .HasIndex(sr => new { sr.ProductId, sr.WarehouseId, sr.Status })
            .HasDatabaseName("IX_StockReservations_ProductId_WarehouseId_Status");

        modelBuilder.Entity<StockReservation>()
            .HasIndex(sr => new { sr.Status, sr.ExpiresAt })
            .HasDatabaseName("IX_StockReservations_Status_ExpiresAt");
    }

    private static void ConfigureQueryFilters(ModelBuilder modelBuilder)
    {
        // Global query filter for soft delete
        modelBuilder.Entity<Product>().HasQueryFilter(p => !p.IsDeleted);
        modelBuilder.Entity<Warehouse>().HasQueryFilter(w => !w.IsDeleted);
        modelBuilder.Entity<StockItem>().HasQueryFilter(si => !si.IsDeleted);
        modelBuilder.Entity<StockMovement>().HasQueryFilter(sm => !sm.IsDeleted);
        modelBuilder.Entity<StockReservation>().HasQueryFilter(sr => !sr.IsDeleted);
    }

    /// <summary>
    /// Override to handle optimistic concurrency conflicts specifically for stock operations
    /// </summary>
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // Handle stock concurrency conflicts
            foreach (var entry in ex.Entries)
            {
                if (entry.Entity is StockItem stockItem)
                {
                    // Log the concurrency conflict for stock items
                    var proposedValues = entry.CurrentValues;
                    var databaseValues = await entry.GetDatabaseValuesAsync(cancellationToken);
                    
                    if (databaseValues != null)
                    {
                        _logger.LogWarning(
                            "Stock concurrency conflict for ProductId {ProductId} in WarehouseId {WarehouseId}. " +
                            "Proposed: Available={ProposedAvailable}, Reserved={ProposedReserved}. " +
                            "Database: Available={DatabaseAvailable}, Reserved={DatabaseReserved}",
                            stockItem.ProductId,
                            stockItem.WarehouseId,
                            proposedValues["QuantityAvailable"],
                            proposedValues["QuantityReserved"],
                            databaseValues["QuantityAvailable"],
                            databaseValues["QuantityReserved"]);
                    }
                }
            }
            
            throw; // Re-throw to allow caller to handle appropriately
        }
    }
}