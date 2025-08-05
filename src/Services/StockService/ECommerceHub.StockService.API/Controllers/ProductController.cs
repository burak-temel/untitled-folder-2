using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ECommerceHub.StockService.Infrastructure.Persistence;
using ECommerceHub.StockService.Domain.Entities;
using ECommerceHub.Shared.Domain.ValueObjects;

namespace ECommerceHub.StockService.API.Controllers;

/// <summary>
/// Manages product catalog for frontend compatibility
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class ProductController : ControllerBase
{
    private readonly StockDbContext _context;
    private readonly ILogger<ProductController> _logger;

    public ProductController(StockDbContext context, ILogger<ProductController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Get all products
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetProducts()
    {
        try
        {
            var products = await _context.Products
                .Include(p => p.StockItems)
                .ToListAsync();
                
            var result = products.Select(p => new
                {
                    id = p.Id,
                    name = p.Name,
                    sku = p.SKU,
                    description = p.Description,
                    price = p.Price?.Amount ?? 0,
                    currentStock = p.StockItems.Sum(si => si.QuantityAvailable + si.QuantityReserved),
                    availableStock = p.StockItems.Sum(si => si.QuantityAvailable),
                    reservedStock = p.StockItems.Sum(si => si.QuantityReserved),
                    createdAt = p.CreatedAt,
                    updatedAt = p.UpdatedAt
                })
                .ToList();

            return Ok(new
            {
                isSuccess = true,
                data = result,
                message = "Products retrieved successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving products");
            return StatusCode(500, new
            {
                isSuccess = false,
                message = "An error occurred while retrieving products"
            });
        }
    }

    /// <summary>
    /// Get product by ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetProduct(Guid id)
    {
        try
        {
            var product = await _context.Products
                .Include(p => p.StockItems)
                .ThenInclude(si => si.Warehouse)
                .Where(p => p.Id == id)
                .Select(p => new
                {
                    id = p.Id,
                    name = p.Name,
                    sku = p.SKU,
                    description = p.Description,
                    price = p.Price.Amount,
                    currency = p.Price.Currency,
                    currentStock = p.StockItems.Sum(si => si.QuantityAvailable + si.QuantityReserved),
                    availableStock = p.StockItems.Sum(si => si.QuantityAvailable),
                    reservedStock = p.StockItems.Sum(si => si.QuantityReserved),
                    warehouses = p.StockItems.Select(si => new
                    {
                        warehouseId = si.WarehouseId,
                        warehouseName = si.Warehouse.Name,
                        location = si.Warehouse.Location,
                        quantity = si.QuantityAvailable + si.QuantityReserved,
                        availableQuantity = si.QuantityAvailable,
                        reservedQuantity = si.QuantityReserved
                    }),
                    createdAt = p.CreatedAt,
                    updatedAt = p.UpdatedAt
                })
                .FirstOrDefaultAsync();

            if (product == null)
            {
                return NotFound(new
                {
                    isSuccess = false,
                    message = $"Product with ID {id} not found"
                });
            }

            return Ok(new
            {
                isSuccess = true,
                data = product,
                message = "Product retrieved successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving product {ProductId}", id);
            return StatusCode(500, new
            {
                isSuccess = false,
                message = "An error occurred while retrieving the product"
            });
        }
    }

    /// <summary>
    /// Create a new product with initial stock
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> CreateProduct([FromBody] CreateProductRequest request)
    {
        try
        {
            // Create price value object
            var price = new Money(request.Price, request.Currency ?? "TRY");
            
            // Create product
            var product = new Product(
                request.Name,
                request.Description,
                request.Sku,
                request.CategoryId ?? Guid.NewGuid(), // Use provided or generate new
                price,
                request.MinimumStockLevel ?? 0
            );

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            // Create initial stock if warehouse info provided
            if (request.InitialStock > 0)
            {
                // Check if default warehouse exists
                var defaultWarehouse = await _context.Warehouses
                    .FirstOrDefaultAsync(w => w.Name == "Ana Depo");

                if (defaultWarehouse == null)
                {
                    // Create default warehouse
                    defaultWarehouse = new Warehouse(
                        "Ana Depo",
                        "W-001",
                        "İstanbul",
                        "Merkez depo"
                    );
                    _context.Warehouses.Add(defaultWarehouse);
                    await _context.SaveChangesAsync();
                }

                // Create stock item
                var stockItem = new StockItem(
                    product.Id,
                    defaultWarehouse.Id,
                    request.InitialStock,
                    request.MinStockLevel ?? 10,
                    request.MaxStockLevel ?? 1000
                );

                _context.StockItems.Add(stockItem);
                await _context.SaveChangesAsync();
            }

            _logger.LogInformation("Product created successfully: {ProductId}", product.Id);

            return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, new
            {
                isSuccess = true,
                data = new
                {
                    id = product.Id,
                    name = product.Name,
                    sku = product.SKU,
                    description = product.Description,
                    price = product.Price.Amount,
                    currentStock = request.InitialStock,
                    createdAt = product.CreatedAt
                },
                message = "Product created successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating product");
            return StatusCode(500, new
            {
                isSuccess = false,
                message = "An error occurred while creating the product"
            });
        }
    }

    /// <summary>
    /// Delete a product
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteProduct(Guid id)
    {
        try
        {
            var product = await _context.Products
                .Include(p => p.StockItems)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                return NotFound(new
                {
                    isSuccess = false,
                    message = $"Product with ID {id} not found"
                });
            }

            // Check if product has stock
            if (product.StockItems.Any(si => (si.QuantityAvailable + si.QuantityReserved) > 0))
            {
                return BadRequest(new
                {
                    isSuccess = false,
                    message = "Cannot delete product with existing stock"
                });
            }

            // Remove stock items first
            _context.StockItems.RemoveRange(product.StockItems);
            
            // Then remove product
            _context.Products.Remove(product);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                isSuccess = true,
                message = "Product deleted successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting product {ProductId}", id);
            return StatusCode(500, new
            {
                isSuccess = false,
                message = "An error occurred while deleting the product"
            });
        }
    }
}

public class CreateProductRequest
{
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string? Currency { get; set; }
    public Guid? CategoryId { get; set; }
    public int InitialStock { get; set; }
    public int? MinStockLevel { get; set; }
    public int? MaxStockLevel { get; set; }
    public int? MinimumStockLevel { get; set; }
}