using ECommerceHub.OrderService.Domain.Entities;
using ECommerceHub.OrderService.Domain.ValueObjects;
using ECommerceHub.Shared.Domain.ValueObjects;
using ECommerceHub.Shared.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ECommerceHub.OrderService.Infrastructure.Persistence;

/// <summary>
/// Order Service database context
/// </summary>
public class OrderDbContext : BaseDbContext
{
    public OrderDbContext(DbContextOptions<OrderDbContext> options, ILogger<BaseDbContext> logger)
        : base(options, logger)
    {
    }

    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply configurations
        ConfigureOrderEntity(modelBuilder);
        ConfigureOrderItemEntity(modelBuilder);
        ConfigureValueObjects(modelBuilder);
        ConfigureIndexes(modelBuilder);
        ConfigureQueryFilters(modelBuilder);
    }

    private static void ConfigureOrderEntity(ModelBuilder modelBuilder)
    {
        var orderEntity = modelBuilder.Entity<Order>();

        // Table configuration
        orderEntity.ToTable("Orders");
        
        // Primary key
        orderEntity.HasKey(o => o.Id);

        // Properties
        orderEntity.Property(o => o.OrderNumber)
            .IsRequired()
            .HasMaxLength(50);

        orderEntity.Property(o => o.CustomerId)
            .IsRequired();

        orderEntity.Property(o => o.Status)
            .IsRequired()
            .HasConversion<string>();

        orderEntity.Property(o => o.PaymentStatus)
            .IsRequired()
            .HasConversion<string>();

        orderEntity.Property(o => o.OrderDate)
            .IsRequired();

        orderEntity.Property(o => o.ExpectedDeliveryDate);
        orderEntity.Property(o => o.ShippedDate);
        orderEntity.Property(o => o.DeliveredDate);
        orderEntity.Property(o => o.CancelledDate);

        orderEntity.Property(o => o.CancellationReason)
            .HasMaxLength(500);

        orderEntity.Property(o => o.Notes)
            .HasMaxLength(1000);

        orderEntity.Property(o => o.TrackingNumber)
            .HasMaxLength(100);

        orderEntity.Property(o => o.PaymentMethod)
            .HasMaxLength(50);

        orderEntity.Property(o => o.PaymentTransactionId)
            .HasMaxLength(100);

        // Relationships
        orderEntity.HasMany(o => o.OrderItems)
            .WithOne()
            .HasForeignKey("OrderId")
            .OnDelete(DeleteBehavior.Cascade);

        // Unique constraints
        orderEntity.HasIndex(o => o.OrderNumber)
            .IsUnique();
    }

    private static void ConfigureOrderItemEntity(ModelBuilder modelBuilder)
    {
        var orderItemEntity = modelBuilder.Entity<OrderItem>();

        // Table configuration
        orderItemEntity.ToTable("OrderItems");

        // Primary key
        orderItemEntity.HasKey(oi => oi.Id);

        // Properties
        orderItemEntity.Property(oi => oi.ProductId)
            .IsRequired();

        orderItemEntity.Property(oi => oi.ProductName)
            .IsRequired()
            .HasMaxLength(200);

        orderItemEntity.Property(oi => oi.ProductSku)
            .HasMaxLength(50);

        orderItemEntity.Property(oi => oi.Quantity)
            .IsRequired();

        // Configure backing field for OrderId
        orderItemEntity.Property("OrderId")
            .IsRequired();
    }

    private static void ConfigureValueObjects(ModelBuilder modelBuilder)
    {
        // Configure Money value objects for Order
        modelBuilder.Entity<Order>().OwnsOne(o => o.TotalAmount, money =>
        {
            money.Property(m => m.Amount)
                .HasColumnName("TotalAmount")
                .HasColumnType("decimal(18,2)")
                .IsRequired();
            money.Property(m => m.Currency)
                .HasColumnName("TotalCurrency")
                .HasMaxLength(3)
                .IsRequired();
        });

        modelBuilder.Entity<Order>().OwnsOne(o => o.SubTotal, money =>
        {
            money.Property(m => m.Amount)
                .HasColumnName("SubTotal")
                .HasColumnType("decimal(18,2)")
                .IsRequired();
            money.Property(m => m.Currency)
                .HasColumnName("SubTotalCurrency")
                .HasMaxLength(3)
                .IsRequired();
        });

        modelBuilder.Entity<Order>().OwnsOne(o => o.TaxAmount, money =>
        {
            money.Property(m => m.Amount)
                .HasColumnName("TaxAmount")
                .HasColumnType("decimal(18,2)")
                .IsRequired();
            money.Property(m => m.Currency)
                .HasColumnName("TaxCurrency")
                .HasMaxLength(3)
                .IsRequired();
        });

        modelBuilder.Entity<Order>().OwnsOne(o => o.ShippingAmount, money =>
        {
            money.Property(m => m.Amount)
                .HasColumnName("ShippingAmount")
                .HasColumnType("decimal(18,2)")
                .IsRequired();
            money.Property(m => m.Currency)
                .HasColumnName("ShippingCurrency")
                .HasMaxLength(3)
                .IsRequired();
        });

        modelBuilder.Entity<Order>().OwnsOne(o => o.DiscountAmount, money =>
        {
            money.Property(m => m.Amount)
                .HasColumnName("DiscountAmount")
                .HasColumnType("decimal(18,2)")
                .IsRequired();
            money.Property(m => m.Currency)
                .HasColumnName("DiscountCurrency")
                .HasMaxLength(3)
                .IsRequired();
        });

        // Configure Money value objects for OrderItem
        modelBuilder.Entity<OrderItem>().OwnsOne(oi => oi.UnitPrice, money =>
        {
            money.Property(m => m.Amount)
                .HasColumnName("UnitPrice")
                .HasColumnType("decimal(18,2)")
                .IsRequired();
            money.Property(m => m.Currency)
                .HasColumnName("UnitPriceCurrency")
                .HasMaxLength(3)
                .IsRequired();
        });

        modelBuilder.Entity<OrderItem>().OwnsOne(oi => oi.DiscountAmount, money =>
        {
            money.Property(m => m.Amount)
                .HasColumnName("DiscountAmount")
                .HasColumnType("decimal(18,2)")
                .IsRequired();
            money.Property(m => m.Currency)
                .HasColumnName("DiscountCurrency")
                .HasMaxLength(3)
                .IsRequired();
        });

        // Configure Address value objects as separate owned entities
        // Each address is configured independently to ensure proper EF tracking
        modelBuilder.Entity<Order>().OwnsOne(o => o.ShippingAddress, shippingConfig =>
        {
            shippingConfig.Property(a => a.Street)
                .HasColumnName("ShippingStreet")
                .HasMaxLength(200)
                .IsRequired();
            shippingConfig.Property(a => a.Street2)
                .HasColumnName("ShippingStreet2")
                .HasMaxLength(200);
            shippingConfig.Property(a => a.City)
                .HasColumnName("ShippingCity")
                .HasMaxLength(100)
                .IsRequired();
            shippingConfig.Property(a => a.State)
                .HasColumnName("ShippingState")
                .HasMaxLength(100)
                .IsRequired();
            shippingConfig.Property(a => a.PostalCode)
                .HasColumnName("ShippingPostalCode")
                .HasMaxLength(20)
                .IsRequired();
            shippingConfig.Property(a => a.Country)
                .HasColumnName("ShippingCountry")
                .HasMaxLength(100)
                .IsRequired();
        });

        modelBuilder.Entity<Order>().OwnsOne(o => o.BillingAddress, billingConfig =>
        {
            billingConfig.Property(a => a.Street)
                .HasColumnName("BillingStreet")
                .HasMaxLength(200)
                .IsRequired();
            billingConfig.Property(a => a.Street2)
                .HasColumnName("BillingStreet2")
                .HasMaxLength(200);
            billingConfig.Property(a => a.City)
                .HasColumnName("BillingCity")
                .HasMaxLength(100)
                .IsRequired();
            billingConfig.Property(a => a.State)
                .HasColumnName("BillingState")
                .HasMaxLength(100)
                .IsRequired();
            billingConfig.Property(a => a.PostalCode)
                .HasColumnName("BillingPostalCode")
                .HasMaxLength(20)
                .IsRequired();
            billingConfig.Property(a => a.Country)
                .HasColumnName("BillingCountry")
                .HasMaxLength(100)
                .IsRequired();
        });

        // Configure CustomerInfo value object
        modelBuilder.Entity<Order>().OwnsOne(o => o.CustomerInfo, customer =>
        {
            customer.Property(c => c.FirstName)
                .HasColumnName("CustomerFirstName")
                .HasMaxLength(100)
                .IsRequired();
            customer.Property(c => c.LastName)
                .HasColumnName("CustomerLastName")
                .HasMaxLength(100)
                .IsRequired();
            customer.Property(c => c.Email)
                .HasColumnName("CustomerEmail")
                .HasMaxLength(200)
                .IsRequired();
            customer.Property(c => c.PhoneNumber)
                .HasColumnName("CustomerPhoneNumber")
                .HasMaxLength(20);
        });
    }

    private static void ConfigureIndexes(ModelBuilder modelBuilder)
    {
        // Order indexes
        modelBuilder.Entity<Order>()
            .HasIndex(o => o.CustomerId)
            .HasDatabaseName("IX_Orders_CustomerId");

        modelBuilder.Entity<Order>()
            .HasIndex(o => o.Status)
            .HasDatabaseName("IX_Orders_Status");

        modelBuilder.Entity<Order>()
            .HasIndex(o => o.OrderDate)
            .HasDatabaseName("IX_Orders_OrderDate");

        modelBuilder.Entity<Order>()
            .HasIndex(o => o.PaymentStatus)
            .HasDatabaseName("IX_Orders_PaymentStatus");

        modelBuilder.Entity<Order>()
            .HasIndex(o => new { o.CustomerId, o.Status })
            .HasDatabaseName("IX_Orders_CustomerId_Status");

        // OrderItem indexes
        modelBuilder.Entity<OrderItem>()
            .HasIndex("OrderId")
            .HasDatabaseName("IX_OrderItems_OrderId");

        modelBuilder.Entity<OrderItem>()
            .HasIndex(oi => oi.ProductId)
            .HasDatabaseName("IX_OrderItems_ProductId");

        modelBuilder.Entity<OrderItem>()
            .HasIndex("ProductId", "OrderId")
            .HasDatabaseName("IX_OrderItems_ProductId_OrderId");
    }

    private static void ConfigureQueryFilters(ModelBuilder modelBuilder)
    {
        // Global query filter for soft delete
        modelBuilder.Entity<Order>().HasQueryFilter(o => !o.IsDeleted);
        modelBuilder.Entity<OrderItem>().HasQueryFilter(oi => !oi.IsDeleted);
    }
}