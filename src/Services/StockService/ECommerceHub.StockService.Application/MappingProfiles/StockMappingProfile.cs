using AutoMapper;
using ECommerceHub.StockService.Application.DTOs;
using ECommerceHub.StockService.Domain.Entities;

namespace ECommerceHub.StockService.Application.MappingProfiles;

public class StockMappingProfile : Profile
{
    public StockMappingProfile()
    {
        // Product mappings
        CreateMap<Product, ProductDto>()
            .ForMember(dest => dest.Price, opt => opt.MapFrom(src => src.Price.Amount))
            .ForMember(dest => dest.PriceCurrency, opt => opt.MapFrom(src => src.Price.Currency))
            .ForMember(dest => dest.CostPrice, opt => opt.MapFrom(src => src.CostPrice != null ? src.CostPrice.Amount : (decimal?)null))
            .ForMember(dest => dest.CostPriceCurrency, opt => opt.MapFrom(src => src.CostPrice != null ? src.CostPrice.Currency : null))
            .ForMember(dest => dest.ProfitMarginPercentage, opt => opt.MapFrom(src => src.GetProfitMarginPercentage()))
            .ForMember(dest => dest.IsBelowMinimumStock, opt => opt.MapFrom(src => src.IsBelowMinimumStock()));

        // StockItem mappings
        CreateMap<StockItem, StockItemDto>()
            .ForMember(dest => dest.ProductName, opt => opt.MapFrom(src => src.Product.Name))
            .ForMember(dest => dest.ProductSKU, opt => opt.MapFrom(src => src.Product.SKU))
            .ForMember(dest => dest.WarehouseName, opt => opt.MapFrom(src => src.Warehouse.Name))
            .ForMember(dest => dest.WarehouseCode, opt => opt.MapFrom(src => src.Warehouse.Code))
            .ForMember(dest => dest.IsBelowReorderLevel, opt => opt.MapFrom(src => src.IsBelowReorderLevel()))
            .ForMember(dest => dest.IsExpired, opt => opt.MapFrom(src => src.IsExpired()))
            .ForMember(dest => dest.IsExpiringSoon, opt => opt.MapFrom(src => src.IsExpiringSoon(30)));

        CreateMap<StockItem, WarehouseStockDto>()
            .ForMember(dest => dest.WarehouseName, opt => opt.MapFrom(src => src.Warehouse.Name))
            .ForMember(dest => dest.WarehouseCode, opt => opt.MapFrom(src => src.Warehouse.Code));

        // StockReservation mappings
        CreateMap<StockReservation, StockReservationDto>()
            .ForMember(dest => dest.ProductName, opt => opt.MapFrom(src => src.Product.Name))
            .ForMember(dest => dest.ProductSKU, opt => opt.MapFrom(src => src.Product.SKU))
            .ForMember(dest => dest.WarehouseName, opt => opt.MapFrom(src => src.Warehouse.Name))
            .ForMember(dest => dest.RemainingTime, opt => opt.MapFrom(src => src.GetRemainingTime()));

        // StockMovement mappings
        CreateMap<StockMovement, StockMovementDto>()
            .ForMember(dest => dest.ProductName, opt => opt.MapFrom(src => src.Product.Name))
            .ForMember(dest => dest.ProductSKU, opt => opt.MapFrom(src => src.Product.SKU))
            .ForMember(dest => dest.WarehouseName, opt => opt.MapFrom(src => src.Warehouse.Name))
            .ForMember(dest => dest.SourceWarehouseName, opt => opt.MapFrom(src => src.SourceWarehouse != null ? src.SourceWarehouse.Name : null))
            .ForMember(dest => dest.DestinationWarehouseName, opt => opt.MapFrom(src => src.DestinationWarehouse != null ? src.DestinationWarehouse.Name : null))
            .ForMember(dest => dest.IsTransfer, opt => opt.MapFrom(src => src.IsTransfer()));

        // Warehouse mappings
        CreateMap<Warehouse, WarehouseDto>()
            .ForMember(dest => dest.TotalProducts, opt => opt.MapFrom(src => src.StockItems.Count))
            .ForMember(dest => dest.TotalQuantity, opt => opt.MapFrom(src => src.StockItems.Sum(si => si.TotalQuantity)));

        CreateMap<CreateWarehouseDto, Warehouse>()
            .ConstructUsing(dto => new Warehouse(dto.Name, dto.Code, dto.Location, dto.ContactInfo, dto.Manager, dto.MaxCapacity));

        CreateMap<CreateProductDto, Product>()
            .ConstructUsing(dto => new Product(
                dto.Name,
                dto.Description,
                dto.SKU,
                dto.CategoryId,
                new ECommerceHub.Shared.Domain.ValueObjects.Money(dto.Price, dto.PriceCurrency),
                dto.MinimumStockLevel,
                dto.CostPrice.HasValue ? new ECommerceHub.Shared.Domain.ValueObjects.Money(dto.CostPrice.Value, dto.CostPriceCurrency ?? dto.PriceCurrency) : null,
                dto.Dimensions,
                dto.Weight,
                dto.Barcode,
                dto.Tags));
    }
}