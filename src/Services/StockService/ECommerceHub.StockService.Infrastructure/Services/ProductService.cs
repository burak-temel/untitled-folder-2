using AutoMapper;
using ECommerceHub.Shared.Common.Models;
using ECommerceHub.Shared.Domain.ValueObjects;
using ECommerceHub.StockService.Application.DTOs;
using ECommerceHub.StockService.Application.Interfaces;
using ECommerceHub.StockService.Domain.Entities;
using ECommerceHub.StockService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ECommerceHub.StockService.Infrastructure.Services;

public class ProductService : IProductService
{
    private readonly StockDbContext _context;
    private readonly IMapper _mapper;
    private readonly ILogger<ProductService> _logger;

    public ProductService(StockDbContext context, IMapper mapper, ILogger<ProductService> logger)
    {
        _context = context;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<ProductDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting product by ID {ProductId}", id);

        var product = await _context.Products
            .Include(p => p.StockItems)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        return product == null ? null : _mapper.Map<ProductDto>(product);
    }

    public async Task<ProductDto?> GetBySkuAsync(string sku, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting product by SKU {SKU}", sku);

        var product = await _context.Products
            .Include(p => p.StockItems)
            .FirstOrDefaultAsync(p => p.SKU == sku.ToUpperInvariant(), cancellationToken);

        return product == null ? null : _mapper.Map<ProductDto>(product);
    }

    public async Task<PagedResult<ProductDto>> GetAllAsync(int pageNumber = 1, int pageSize = 50, string? searchTerm = null, bool? isActive = null, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting products - Page: {PageNumber}, Size: {PageSize}, Search: {SearchTerm}, Active: {IsActive}",
            pageNumber, pageSize, searchTerm, isActive);

        var query = _context.Products
            .Include(p => p.StockItems)
            .AsQueryable();

        // Apply filters
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var searchTermUpper = searchTerm.ToUpperInvariant();
            query = query.Where(p => 
                p.Name.ToUpper().Contains(searchTermUpper) || 
                p.SKU.Contains(searchTermUpper) ||
                p.Description.ToUpper().Contains(searchTermUpper));
        }

        if (isActive.HasValue)
        {
            query = query.Where(p => p.IsActive == isActive.Value);
        }

        // Get total count
        var totalCount = await query.CountAsync(cancellationToken);

        // Apply pagination and order
        var products = await query
            .OrderBy(p => p.Name)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var productDtos = _mapper.Map<List<ProductDto>>(products);

        return new PagedResult<ProductDto>
        {
            Items = productDtos,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<ProductDto> CreateAsync(CreateProductDto createProductDto, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating product with SKU {SKU}", createProductDto.SKU);

        // Check if SKU already exists
        if (await ExistsBySkuAsync(createProductDto.SKU, cancellationToken: cancellationToken))
        {
            throw new InvalidOperationException($"Product with SKU {createProductDto.SKU} already exists");
        }

        var product = _mapper.Map<Product>(createProductDto);
        
        _context.Products.Add(product);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Created product {ProductId} with SKU {SKU}", product.Id, product.SKU);

        return _mapper.Map<ProductDto>(product);
    }

    public async Task<ProductDto> UpdateAsync(Guid id, UpdateProductDto updateProductDto, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Updating product {ProductId}", id);

        var product = await _context.Products
            .Include(p => p.StockItems)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product == null)
        {
            throw new InvalidOperationException($"Product with ID {id} not found");
        }

        product.UpdateInfo(
            updateProductDto.Name,
            updateProductDto.Description,
            updateProductDto.Dimensions,
            updateProductDto.Weight,
            updateProductDto.Barcode,
            updateProductDto.Tags);

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Updated product {ProductId}", id);

        return _mapper.Map<ProductDto>(product);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Deleting product {ProductId}", id);

        var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product == null)
        {
            return false;
        }

        product.SoftDelete();
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Deleted product {ProductId}", id);

        return true;
    }

    public async Task<ProductDto> ActivateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Activating product {ProductId}", id);

        var product = await _context.Products
            .Include(p => p.StockItems)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product == null)
        {
            throw new InvalidOperationException($"Product with ID {id} not found");
        }

        product.Activate();
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Activated product {ProductId}", id);

        return _mapper.Map<ProductDto>(product);
    }

    public async Task<ProductDto> DeactivateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Deactivating product {ProductId}", id);

        var product = await _context.Products
            .Include(p => p.StockItems)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product == null)
        {
            throw new InvalidOperationException($"Product with ID {id} not found");
        }

        product.Deactivate();
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Deactivated product {ProductId}", id);

        return _mapper.Map<ProductDto>(product);
    }

    public async Task<ProductDto> MakeAvailableForSaleAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Making product {ProductId} available for sale", id);

        var product = await _context.Products
            .Include(p => p.StockItems)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product == null)
        {
            throw new InvalidOperationException($"Product with ID {id} not found");
        }

        product.MakeAvailableForSale();
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Made product {ProductId} available for sale", id);

        return _mapper.Map<ProductDto>(product);
    }

    public async Task<ProductDto> MakeUnavailableForSaleAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Making product {ProductId} unavailable for sale", id);

        var product = await _context.Products
            .Include(p => p.StockItems)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product == null)
        {
            throw new InvalidOperationException($"Product with ID {id} not found");
        }

        product.MakeUnavailableForSale();
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Made product {ProductId} unavailable for sale", id);

        return _mapper.Map<ProductDto>(product);
    }

    public async Task<ProductDto> UpdatePriceAsync(Guid id, decimal price, string currency = "USD", CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Updating price for product {ProductId} to {Price} {Currency}", id, price, currency);

        var product = await _context.Products
            .Include(p => p.StockItems)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product == null)
        {
            throw new InvalidOperationException($"Product with ID {id} not found");
        }

        var newPrice = new Money(price, currency);
        product.UpdatePrice(newPrice);
        
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Updated price for product {ProductId}", id);

        return _mapper.Map<ProductDto>(product);
    }

    public async Task<ProductDto> UpdateCostPriceAsync(Guid id, decimal? costPrice, string? currency = null, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Updating cost price for product {ProductId} to {CostPrice} {Currency}", id, costPrice, currency);

        var product = await _context.Products
            .Include(p => p.StockItems)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product == null)
        {
            throw new InvalidOperationException($"Product with ID {id} not found");
        }

        Money? newCostPrice = null;
        if (costPrice.HasValue)
        {
            newCostPrice = new Money(costPrice.Value, currency ?? product.Price.Currency);
        }

        product.UpdateCostPrice(newCostPrice);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Updated cost price for product {ProductId}", id);

        return _mapper.Map<ProductDto>(product);
    }

    public async Task<ProductDto> UpdateMinimumStockLevelAsync(Guid id, int minimumStockLevel, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Updating minimum stock level for product {ProductId} to {MinimumStockLevel}", id, minimumStockLevel);

        var product = await _context.Products
            .Include(p => p.StockItems)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product == null)
        {
            throw new InvalidOperationException($"Product with ID {id} not found");
        }

        product.UpdateMinimumStockLevel(minimumStockLevel);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Updated minimum stock level for product {ProductId}", id);

        return _mapper.Map<ProductDto>(product);
    }

    public async Task<ProductDto> UpdateCategoryAsync(Guid id, Guid categoryId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Updating category for product {ProductId} to {CategoryId}", id, categoryId);

        var product = await _context.Products
            .Include(p => p.StockItems)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product == null)
        {
            throw new InvalidOperationException($"Product with ID {id} not found");
        }

        product.UpdateCategory(categoryId);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Updated category for product {ProductId}", id);

        return _mapper.Map<ProductDto>(product);
    }

    public async Task<List<ProductDto>> SearchByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Searching products by name {Name}", name);

        var nameUpper = name.ToUpperInvariant();
        var products = await _context.Products
            .Include(p => p.StockItems)
            .Where(p => p.Name.ToUpper().Contains(nameUpper))
            .OrderBy(p => p.Name)
            .ToListAsync(cancellationToken);

        return _mapper.Map<List<ProductDto>>(products);
    }

    public async Task<List<ProductDto>> GetByCategoryAsync(Guid categoryId, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting products by category {CategoryId}", categoryId);

        var products = await _context.Products
            .Include(p => p.StockItems)
            .Where(p => p.CategoryId == categoryId)
            .OrderBy(p => p.Name)
            .ToListAsync(cancellationToken);

        return _mapper.Map<List<ProductDto>>(products);
    }

    public async Task<List<ProductDto>> GetByTagsAsync(string[] tags, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting products by tags {Tags}", string.Join(", ", tags));

        var products = await _context.Products
            .Include(p => p.StockItems)
            .Where(p => tags.Any(tag => p.Tags.Contains(tag)))
            .OrderBy(p => p.Name)
            .ToListAsync(cancellationToken);

        return _mapper.Map<List<ProductDto>>(products);
    }

    public async Task<List<ProductDto>> GetLowStockProductsAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting products with low stock");

        var products = await _context.Products
            .Include(p => p.StockItems)
            .Where(p => p.StockItems.Sum(si => si.QuantityAvailable) < p.MinimumStockLevel)
            .OrderBy(p => p.Name)
            .ToListAsync(cancellationToken);

        return _mapper.Map<List<ProductDto>>(products);
    }

    public async Task<bool> ExistsBySkuAsync(string sku, Guid? excludeId = null, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Checking if product exists by SKU {SKU}", sku);

        var query = _context.Products.Where(p => p.SKU == sku.ToUpperInvariant());
        
        if (excludeId.HasValue)
        {
            query = query.Where(p => p.Id != excludeId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task<int> GetTotalCountAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Products.CountAsync(cancellationToken);
    }

    public async Task<int> GetActiveCountAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Products.CountAsync(p => p.IsActive, cancellationToken);
    }

    public async Task<int> GetLowStockCountAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Products
            .Where(p => p.StockItems.Sum(si => si.QuantityAvailable) < p.MinimumStockLevel)
            .CountAsync(cancellationToken);
    }
}