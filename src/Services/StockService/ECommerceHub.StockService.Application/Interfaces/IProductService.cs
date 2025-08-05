using ECommerceHub.StockService.Application.DTOs;
using ECommerceHub.Shared.Common.Models;

namespace ECommerceHub.StockService.Application.Interfaces;

public interface IProductService
{
    // Product CRUD Operations
    Task<ProductDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ProductDto?> GetBySkuAsync(string sku, CancellationToken cancellationToken = default);
    Task<PagedResult<ProductDto>> GetAllAsync(int pageNumber = 1, int pageSize = 50, string? searchTerm = null, bool? isActive = null, CancellationToken cancellationToken = default);
    Task<ProductDto> CreateAsync(CreateProductDto createProductDto, CancellationToken cancellationToken = default);
    Task<ProductDto> UpdateAsync(Guid id, UpdateProductDto updateProductDto, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    // Product Status Operations
    Task<ProductDto> ActivateAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ProductDto> DeactivateAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ProductDto> MakeAvailableForSaleAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ProductDto> MakeUnavailableForSaleAsync(Guid id, CancellationToken cancellationToken = default);

    // Product Price Operations
    Task<ProductDto> UpdatePriceAsync(Guid id, decimal price, string currency = "USD", CancellationToken cancellationToken = default);
    Task<ProductDto> UpdateCostPriceAsync(Guid id, decimal? costPrice, string? currency = null, CancellationToken cancellationToken = default);
    Task<ProductDto> UpdateMinimumStockLevelAsync(Guid id, int minimumStockLevel, CancellationToken cancellationToken = default);

    // Product Category Operations
    Task<ProductDto> UpdateCategoryAsync(Guid id, Guid categoryId, CancellationToken cancellationToken = default);

    // Product Search and Filter Operations
    Task<List<ProductDto>> SearchByNameAsync(string name, CancellationToken cancellationToken = default);
    Task<List<ProductDto>> GetByCategoryAsync(Guid categoryId, CancellationToken cancellationToken = default);
    Task<List<ProductDto>> GetByTagsAsync(string[] tags, CancellationToken cancellationToken = default);
    Task<List<ProductDto>> GetLowStockProductsAsync(CancellationToken cancellationToken = default);
    Task<bool> ExistsBySkuAsync(string sku, Guid? excludeId = null, CancellationToken cancellationToken = default);

    // Product Statistics
    Task<int> GetTotalCountAsync(CancellationToken cancellationToken = default);
    Task<int> GetActiveCountAsync(CancellationToken cancellationToken = default);
    Task<int> GetLowStockCountAsync(CancellationToken cancellationToken = default);
}