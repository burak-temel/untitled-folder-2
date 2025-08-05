using AutoMapper;
using ECommerceHub.OrderService.Application.DTOs;
using ECommerceHub.OrderService.Application.Messages;
using ECommerceHub.OrderService.Domain.Entities;
using ECommerceHub.OrderService.Domain.ValueObjects;
using ECommerceHub.Shared.Domain.ValueObjects;
using ECommerceHub.Shared.Domain.Events.Orders;
using AppOrderItemDto = ECommerceHub.OrderService.Application.DTOs.OrderItemDto;
using EventOrderItemDto = ECommerceHub.Shared.Domain.Events.Orders.OrderItemDto;
using AppAddressDto = ECommerceHub.OrderService.Application.DTOs.AddressDto;
using EventAddressDto = ECommerceHub.Shared.Domain.Events.Orders.AddressDto;

namespace ECommerceHub.OrderService.Application.Mappings;

/// <summary>
/// AutoMapper profile for Order Service mappings
/// </summary>
public class OrderMappingProfile : Profile
{
    public OrderMappingProfile()
    {
        // Order mappings
        CreateMap<Order, OrderDto>()
            .ForMember(dest => dest.TotalAmount, opt => opt.MapFrom(src => src.TotalAmount.Amount))
            .ForMember(dest => dest.Currency, opt => opt.MapFrom(src => src.TotalAmount.Currency))
            .ForMember(dest => dest.SubTotal, opt => opt.MapFrom(src => src.SubTotal.Amount))
            .ForMember(dest => dest.TaxAmount, opt => opt.MapFrom(src => src.TaxAmount.Amount))
            .ForMember(dest => dest.ShippingAmount, opt => opt.MapFrom(src => src.ShippingAmount.Amount))
            .ForMember(dest => dest.DiscountAmount, opt => opt.MapFrom(src => src.DiscountAmount.Amount));

        CreateMap<Order, OrderSummaryDto>()
            .ForMember(dest => dest.TotalAmount, opt => opt.MapFrom(src => src.TotalAmount.Amount))
            .ForMember(dest => dest.Currency, opt => opt.MapFrom(src => src.TotalAmount.Currency))
            .ForMember(dest => dest.CustomerName, opt => opt.MapFrom(src => $"{src.CustomerInfo.FirstName} {src.CustomerInfo.LastName}"))
            .ForMember(dest => dest.ItemCount, opt => opt.MapFrom(src => src.OrderItems.Count));

        // OrderItem mappings
        CreateMap<OrderItem, AppOrderItemDto>()
            .ForMember(dest => dest.UnitPrice, opt => opt.MapFrom(src => src.UnitPrice.Amount))
            .ForMember(dest => dest.Currency, opt => opt.MapFrom(src => src.UnitPrice.Currency))
            .ForMember(dest => dest.DiscountAmount, opt => opt.MapFrom(src => src.DiscountAmount != null ? src.DiscountAmount.Amount : 0))
            .ForMember(dest => dest.TotalPrice, opt => opt.MapFrom(src => src.TotalPrice.Amount));

        // Value Object mappings
        CreateMap<CustomerInfo, CustomerInfoDto>().ReverseMap();
        CreateMap<Address, AppAddressDto>().ReverseMap();

        // DTO to Domain mappings
        CreateMap<CreateOrderItemDto, OrderItem>()
            .ConstructUsing((src, context) => new OrderItem(
                src.ProductId,
                src.ProductName,
                new Money(src.UnitPrice, src.Currency),
                src.Quantity,
                src.ProductSku));

        // Message mappings
        CreateMap<Order, OrderCreatedMessage>()
            .ForMember(dest => dest.OrderId, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.CustomerId, opt => opt.MapFrom(src => src.CustomerId))
            .ForMember(dest => dest.CustomerEmail, opt => opt.MapFrom(src => src.CustomerInfo.Email))
            .ForMember(dest => dest.CustomerName, opt => opt.MapFrom(src => $"{src.CustomerInfo.FirstName} {src.CustomerInfo.LastName}"))
            .ForMember(dest => dest.TotalAmount, opt => opt.MapFrom(src => src.TotalAmount.Amount))
            .ForMember(dest => dest.Currency, opt => opt.MapFrom(src => src.TotalAmount.Currency))
            .ForMember(dest => dest.Items, opt => opt.MapFrom(src => src.OrderItems));

        // Shared Domain Event mappings
        CreateMap<Order, OrderCreatedEvent>()
            .ForMember(dest => dest.OrderId, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.CustomerId, opt => opt.MapFrom(src => src.CustomerId))
            .ForMember(dest => dest.CustomerEmail, opt => opt.MapFrom(src => src.CustomerInfo.Email))
            .ForMember(dest => dest.CustomerName, opt => opt.MapFrom(src => $"{src.CustomerInfo.FirstName} {src.CustomerInfo.LastName}"))
            .ForMember(dest => dest.TotalAmount, opt => opt.MapFrom(src => src.TotalAmount.Amount))
            .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.Status.ToString()))
            .ForMember(dest => dest.Items, opt => opt.MapFrom(src => src.OrderItems))
            .ForMember(dest => dest.ShippingAddress, opt => opt.MapFrom(src => src.ShippingAddress))
            .ForMember(dest => dest.PaymentMethod, opt => opt.Ignore()); // Will be set manually if needed

        CreateMap<OrderItem, EventOrderItemDto>()
            .ForMember(dest => dest.ProductId, opt => opt.MapFrom(src => src.ProductId))
            .ForMember(dest => dest.ProductName, opt => opt.MapFrom(src => src.ProductName))
            .ForMember(dest => dest.Quantity, opt => opt.MapFrom(src => src.Quantity))
            .ForMember(dest => dest.UnitPrice, opt => opt.MapFrom(src => src.UnitPrice.Amount))
            .ForMember(dest => dest.TotalPrice, opt => opt.MapFrom(src => src.TotalPrice.Amount));

        CreateMap<Address, EventAddressDto>()
            .ForMember(dest => dest.Street, opt => opt.MapFrom(src => src.Street))
            .ForMember(dest => dest.City, opt => opt.MapFrom(src => src.City))
            .ForMember(dest => dest.State, opt => opt.MapFrom(src => src.State))
            .ForMember(dest => dest.ZipCode, opt => opt.MapFrom(src => src.PostalCode)) // Address uses PostalCode
            .ForMember(dest => dest.Country, opt => opt.MapFrom(src => src.Country));

        CreateMap<Order, OrderCancelledMessage>()
            .ForMember(dest => dest.OrderId, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.CustomerId, opt => opt.MapFrom(src => src.CustomerId))
            .ForMember(dest => dest.CustomerEmail, opt => opt.MapFrom(src => src.CustomerInfo.Email))
            .ForMember(dest => dest.Reason, opt => opt.MapFrom(src => src.CancellationReason ?? ""))
            .ForMember(dest => dest.RefundAmount, opt => opt.MapFrom(src => src.TotalAmount.Amount))
            .ForMember(dest => dest.Currency, opt => opt.MapFrom(src => src.TotalAmount.Currency))
            .ForMember(dest => dest.Items, opt => opt.MapFrom(src => src.OrderItems));

        CreateMap<Order, OrderStatusChangedMessage>()
            .ForMember(dest => dest.OrderId, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.CustomerId, opt => opt.MapFrom(src => src.CustomerId))
            .ForMember(dest => dest.CustomerEmail, opt => opt.MapFrom(src => src.CustomerInfo.Email))
            .ForMember(dest => dest.NewStatus, opt => opt.MapFrom(src => src.Status.ToString()));

        CreateMap<OrderItem, OrderItemMessage>()
            .ForMember(dest => dest.UnitPrice, opt => opt.MapFrom(src => src.UnitPrice.Amount))
            .ForMember(dest => dest.TotalPrice, opt => opt.MapFrom(src => src.TotalPrice.Amount));

        CreateMap<OrderItem, StockReservationItem>()
            .ForMember(dest => dest.ProductId, opt => opt.MapFrom(src => src.ProductId))
            .ForMember(dest => dest.Quantity, opt => opt.MapFrom(src => src.Quantity))
            .ForMember(dest => dest.WarehouseId, opt => opt.Ignore()); // Will be set based on business logic

        // Custom mappings for Money value object
        CreateMap<Money, decimal>().ConvertUsing(src => src.Amount);
        CreateMap<decimal, Money>().ConvertUsing((src, dest, context) => new Money(src, "USD")); // Default currency

        // Helper mappings for CreateOrderDto to Domain
        CreateMap<CreateOrderDto, Order>()
            .ConstructUsing((src, context) =>
            {
                var customerInfo = context.Mapper.Map<CustomerInfo>(src.CustomerInfo);
                var shippingAddress = context.Mapper.Map<Address>(src.ShippingAddress);
                var billingAddress = src.BillingAddress != null 
                    ? context.Mapper.Map<Address>(src.BillingAddress) 
                    : shippingAddress;

                var orderNumber = GenerateOrderNumber(); // This should be injected or handled differently in real implementation
                
                return new Order(
                    orderNumber,
                    src.CustomerId,
                    customerInfo,
                    shippingAddress,
                    billingAddress,
                    src.Notes);
            })
            .ForMember(dest => dest.OrderItems, opt => opt.Ignore()); // Items are added separately

        // Exception mappings
        CreateMap<Application.Exceptions.StockShortage, StockShortageItem>()
            .ForMember(dest => dest.RequestedQuantity, opt => opt.MapFrom(src => src.RequestedQuantity))
            .ForMember(dest => dest.AvailableQuantity, opt => opt.MapFrom(src => src.AvailableQuantity));
    }

    private static string GenerateOrderNumber()
    {
        // Simple order number generation - in production this should be more sophisticated
        return $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..8].ToUpperInvariant()}";
    }
}