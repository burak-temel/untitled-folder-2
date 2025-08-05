using ECommerceHub.StockService.Application.Commands;
using ECommerceHub.StockService.Application.DTOs;
using ECommerceHub.StockService.Application.Interfaces;
using ECommerceHub.StockService.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceHub.StockService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class StockController : ControllerBase
{
    private readonly IStockService _stockService;
    private readonly IMediator _mediator;
    private readonly ILogger<StockController> _logger;

    public StockController(IStockService stockService, IMediator mediator, ILogger<StockController> logger)
    {
        _stockService = stockService;
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Get stock levels for a product across all warehouses
    /// </summary>
    /// <param name="productId">Product ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Stock levels by warehouse</returns>
    [HttpGet("{productId:guid}")]
    [ProducesResponseType(typeof(StockLevelDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StockLevelDto>> GetStockLevel(Guid productId, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting stock level for product {ProductId}", productId);

        var query = new GetStockLevelQuery { ProductId = productId };
        var result = await _mediator.Send(query, cancellationToken);

        if (result == null)
        {
            _logger.LogWarning("Stock level not found for product {ProductId}", productId);
            return NotFound($"Stock level not found for product {productId}");
        }

        return Ok(result);
    }

    /// <summary>
    /// Get stock item for a specific product in a specific warehouse
    /// </summary>
    /// <param name="productId">Product ID</param>
    /// <param name="warehouseId">Warehouse ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Stock item details</returns>
    [HttpGet("{productId:guid}/warehouses/{warehouseId:guid}")]
    [ProducesResponseType(typeof(StockItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StockItemDto>> GetStockItem(Guid productId, Guid warehouseId, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting stock item for product {ProductId} in warehouse {WarehouseId}", productId, warehouseId);

        var query = new GetStockItemQuery { ProductId = productId, WarehouseId = warehouseId };
        var result = await _mediator.Send(query, cancellationToken);

        if (result == null)
        {
            _logger.LogWarning("Stock item not found for product {ProductId} in warehouse {WarehouseId}", productId, warehouseId);
            return NotFound($"Stock item not found for product {productId} in warehouse {warehouseId}");
        }

        return Ok(result);
    }

    /// <summary>
    /// Check availability of multiple products
    /// </summary>
    /// <param name="request">Availability check request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Availability results for each product</returns>
    [HttpPost("check-availability")]
    [ProducesResponseType(typeof(List<StockAvailabilityDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<StockAvailabilityDto>>> CheckAvailability([FromBody] CheckAvailabilityRequestDto request, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Checking availability for {ItemCount} items", request.Items.Count);

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        if (request.Items == null || !request.Items.Any())
        {
            return BadRequest("At least one item must be specified");
        }

        var query = new CheckAvailabilityQuery 
        { 
            Items = request.Items,
            PreferredWarehouseId = request.PreferredWarehouseId
        };

        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Adjust stock level for a product in a warehouse
    /// </summary>
    /// <param name="productId">Product ID</param>
    /// <param name="request">Stock adjustment request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Updated stock item</returns>
    [HttpPut("{productId:guid}/adjust")]
    [ProducesResponseType(typeof(StockItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StockItemDto>> AdjustStock(Guid productId, [FromBody] AdjustStockRequest request, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Adjusting stock for product {ProductId} in warehouse {WarehouseId}", productId, request.WarehouseId);

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            var command = new AdjustStockCommand
            {
                ProductId = productId,
                WarehouseId = request.WarehouseId,
                NewQuantity = request.NewQuantity,
                Reference = request.Reference,
                Reason = request.Reason
            };

            var result = await _mediator.Send(command, cancellationToken);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Stock adjustment failed: {Message}", ex.Message);
            return NotFound(ex.Message);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Invalid stock adjustment request: {Message}", ex.Message);
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Add stock to a product in a warehouse
    /// </summary>
    /// <param name="productId">Product ID</param>
    /// <param name="request">Add stock request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Updated stock item</returns>
    [HttpPost("{productId:guid}/add")]
    [ProducesResponseType(typeof(StockItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StockItemDto>> AddStock(Guid productId, [FromBody] AddStockRequest request, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Adding {Quantity} units to product {ProductId} in warehouse {WarehouseId}", 
            request.Quantity, productId, request.WarehouseId);

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            var command = new AddStockCommand
            {
                ProductId = productId,
                WarehouseId = request.WarehouseId,
                Quantity = request.Quantity,
                Reference = request.Reference,
                Notes = request.Notes
            };

            var result = await _mediator.Send(command, cancellationToken);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Add stock failed: {Message}", ex.Message);
            return NotFound(ex.Message);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Invalid add stock request: {Message}", ex.Message);
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Remove stock from a product in a warehouse
    /// </summary>
    /// <param name="productId">Product ID</param>
    /// <param name="request">Remove stock request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Updated stock item</returns>
    [HttpPost("{productId:guid}/remove")]
    [ProducesResponseType(typeof(StockItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StockItemDto>> RemoveStock(Guid productId, [FromBody] RemoveStockRequest request, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Removing {Quantity} units from product {ProductId} in warehouse {WarehouseId}", 
            request.Quantity, productId, request.WarehouseId);

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            var command = new RemoveStockCommand
            {
                ProductId = productId,
                WarehouseId = request.WarehouseId,
                Quantity = request.Quantity,
                Reference = request.Reference,
                Notes = request.Notes
            };

            var result = await _mediator.Send(command, cancellationToken);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Remove stock failed: {Message}", ex.Message);
            return BadRequest(ex.Message);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Invalid remove stock request: {Message}", ex.Message);
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Reserve stock for an order
    /// </summary>
    /// <param name="request">Stock reservation request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Stock reservation details</returns>
    [HttpPost("reserve")]
    [ProducesResponseType(typeof(StockReservationDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StockReservationDto>> ReserveStock([FromBody] ReserveStockRequestDto request, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Reserving {Quantity} units of product {ProductId} for order {OrderId}", 
            request.Quantity, request.ProductId, request.OrderId);

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            var command = new ReserveStockCommand
            {
                ProductId = request.ProductId,
                WarehouseId = request.WarehouseId,
                OrderId = request.OrderId,
                OrderLineItemId = request.OrderLineItemId,
                Quantity = request.Quantity,
                ExpirationMinutes = request.ExpirationMinutes,
                Reference = request.Reference,
                Reason = request.Reason
            };

            var result = await _mediator.Send(command, cancellationToken);
            if (result.Success && result.Data != null)
            {
                return CreatedAtAction(nameof(GetReservation), new { id = result.Data.Id }, result.Data);
            }
            return BadRequest(result.Message ?? "Failed to reserve stock");
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Stock reservation failed: {Message}", ex.Message);
            return Conflict(ex.Message);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Invalid stock reservation request: {Message}", ex.Message);
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Release a stock reservation
    /// </summary>
    /// <param name="request">Release reservation request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Updated reservation details</returns>
    [HttpPost("release")]
    [ProducesResponseType(typeof(StockReservationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StockReservationDto>> ReleaseStock([FromBody] ReleaseStockRequestDto request, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Releasing stock reservation {ReservationId}", request.ReservationId);

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            var command = new ReleaseStockCommand
            {
                ReservationId = request.ReservationId,
                Reason = request.Reason
            };

            var result = await _mediator.Send(command, cancellationToken);
            if (result.Success && result.Data != null)
            {
                return Ok(result.Data);
            }
            return BadRequest(result.Message ?? "Failed to release stock");
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Release stock failed: {Message}", ex.Message);
            return NotFound(ex.Message);
        }
    }

    /// <summary>
    /// Confirm a stock reservation (convert to sale)
    /// </summary>
    /// <param name="reservationId">Reservation ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Updated reservation details</returns>
    [HttpPost("reservations/{reservationId:guid}/confirm")]
    [ProducesResponseType(typeof(StockReservationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StockReservationDto>> ConfirmReservation(Guid reservationId, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Confirming stock reservation {ReservationId}", reservationId);

        try
        {
            var command = new ConfirmStockReservationCommand { ReservationId = reservationId };
            var result = await _mediator.Send(command, cancellationToken);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Confirm reservation failed: {Message}", ex.Message);
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Get stock reservation details
    /// </summary>
    /// <param name="id">Reservation ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Reservation details</returns>
    [HttpGet("reservations/{id:guid}")]
    [ProducesResponseType(typeof(StockReservationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StockReservationDto>> GetReservation(Guid id, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting stock reservation {ReservationId}", id);

        var reservations = await _stockService.GetActiveReservationsAsync(cancellationToken: cancellationToken);
        var reservation = reservations.FirstOrDefault(r => r.Id == id);

        if (reservation == null)
        {
            _logger.LogWarning("Stock reservation {ReservationId} not found", id);
            return NotFound($"Stock reservation {id} not found");
        }

        return Ok(reservation);
    }

    /// <summary>
    /// Get active stock reservations
    /// </summary>
    /// <param name="orderId">Optional order ID filter</param>
    /// <param name="productId">Optional product ID filter</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of active reservations</returns>
    [HttpGet("reservations")]
    [ProducesResponseType(typeof(List<StockReservationDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<StockReservationDto>>> GetActiveReservations(
        [FromQuery] Guid? orderId = null, 
        [FromQuery] Guid? productId = null, 
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting active reservations for order {OrderId} and product {ProductId}", orderId, productId);

        var query = new GetActiveReservationsQuery 
        { 
            OrderId = orderId, 
            ProductId = productId 
        };

        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Transfer stock between warehouses
    /// </summary>
    /// <param name="productId">Product ID</param>
    /// <param name="request">Transfer request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Updated stock items for both warehouses</returns>
    [HttpPost("{productId:guid}/transfer")]
    [ProducesResponseType(typeof(TransferStockResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TransferStockResponse>> TransferStock(Guid productId, [FromBody] TransferStockRequest request, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Transferring {Quantity} units of product {ProductId} from warehouse {SourceWarehouseId} to {DestinationWarehouseId}", 
            request.Quantity, productId, request.SourceWarehouseId, request.DestinationWarehouseId);

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            var command = new TransferStockCommand
            {
                ProductId = productId,
                SourceWarehouseId = request.SourceWarehouseId,
                DestinationWarehouseId = request.DestinationWarehouseId,
                Quantity = request.Quantity,
                Reference = request.Reference,
                Notes = request.Notes
            };

            var result = await _mediator.Send(command, cancellationToken);
            return Ok(new TransferStockResponse
            {
                SourceStock = result.SourceStock,
                DestinationStock = result.DestinationStock
            });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Stock transfer failed: {Message}", ex.Message);
            return BadRequest(ex.Message);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Invalid stock transfer request: {Message}", ex.Message);
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Get stock items with low inventory
    /// </summary>
    /// <param name="warehouseId">Optional warehouse ID filter</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of stock items with low inventory</returns>
    [HttpGet("low-stock")]
    [ProducesResponseType(typeof(List<StockItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<StockItemDto>>> GetLowStock([FromQuery] Guid? warehouseId = null, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting low stock items for warehouse {WarehouseId}", warehouseId);

        var query = new GetLowStockQuery { WarehouseId = warehouseId };
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Get all stock for a warehouse
    /// </summary>
    /// <param name="warehouseId">Warehouse ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of stock items in the warehouse</returns>
    [HttpGet("warehouses/{warehouseId:guid}")]
    [ProducesResponseType(typeof(List<StockItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<StockItemDto>>> GetWarehouseStock(Guid warehouseId, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting warehouse stock for warehouse {WarehouseId}", warehouseId);

        var query = new GetWarehouseStockQuery { WarehouseId = warehouseId };
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Get stock movement history
    /// </summary>
    /// <param name="productId">Optional product ID filter</param>
    /// <param name="warehouseId">Optional warehouse ID filter</param>
    /// <param name="startDate">Optional start date filter</param>
    /// <param name="endDate">Optional end date filter</param>
    /// <param name="pageNumber">Page number (default: 1)</param>
    /// <param name="pageSize">Page size (default: 50, max: 100)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of stock movements</returns>
    [HttpGet("movements")]
    [ProducesResponseType(typeof(List<StockMovementDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<StockMovementDto>>> GetStockMovements(
        [FromQuery] Guid? productId = null,
        [FromQuery] Guid? warehouseId = null,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        if (pageNumber < 1)
        {
            return BadRequest("Page number must be greater than 0");
        }

        if (pageSize < 1 || pageSize > 100)
        {
            return BadRequest("Page size must be between 1 and 100");
        }

        _logger.LogDebug("Getting stock movements for product {ProductId}, warehouse {WarehouseId}", productId, warehouseId);

        var query = new GetStockMovementsQuery
        {
            ProductId = productId,
            WarehouseId = warehouseId,
            StartDate = startDate,
            EndDate = endDate,
            PageNumber = pageNumber,
            PageSize = pageSize
        };

        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Record a stock take for a product in a warehouse
    /// </summary>
    /// <param name="productId">Product ID</param>
    /// <param name="request">Stock take request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Updated stock item</returns>
    [HttpPost("{productId:guid}/stock-take")]
    [ProducesResponseType(typeof(StockItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StockItemDto>> RecordStockTake(Guid productId, [FromBody] StockTakeRequest request, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Recording stock take for product {ProductId} in warehouse {WarehouseId}. Actual quantity: {ActualQuantity}", 
            productId, request.WarehouseId, request.ActualQuantity);

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            var result = await _stockService.RecordStockTakeAsync(productId, request.WarehouseId, request.ActualQuantity, request.Reference, cancellationToken);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Stock take failed: {Message}", ex.Message);
            return NotFound(ex.Message);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Invalid stock take request: {Message}", ex.Message);
            return BadRequest(ex.Message);
        }
    }
}

// Request DTOs
public class AdjustStockRequest
{
    public Guid WarehouseId { get; set; }
    public int NewQuantity { get; set; }
    public string? Reference { get; set; }
    public string? Reason { get; set; }
}

public class AddStockRequest
{
    public Guid WarehouseId { get; set; }
    public int Quantity { get; set; }
    public string? Reference { get; set; }
    public string? Notes { get; set; }
}

public class RemoveStockRequest
{
    public Guid WarehouseId { get; set; }
    public int Quantity { get; set; }
    public string? Reference { get; set; }
    public string? Notes { get; set; }
}

public class TransferStockRequest
{
    public Guid SourceWarehouseId { get; set; }
    public Guid DestinationWarehouseId { get; set; }
    public int Quantity { get; set; }
    public string? Reference { get; set; }
    public string? Notes { get; set; }
}

public class StockTakeRequest
{
    public Guid WarehouseId { get; set; }
    public int ActualQuantity { get; set; }
    public string? Reference { get; set; }
}

// Response DTOs
public class TransferStockResponse
{
    public StockItemDto SourceStock { get; set; } = null!;
    public StockItemDto DestinationStock { get; set; } = null!;
}