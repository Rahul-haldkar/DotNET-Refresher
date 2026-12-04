using InventoryReservationApi.Contracts;
using InventoryReservationApi.Data;
using InventoryReservationApi.Models;
using InventoryReservationApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryReservationApi.Controllers;

[ApiController]
[Route("api/orders")]
public sealed class OrdersController(
    ReservationService reservations,
    InventoryDbContext db) : ControllerBase
{
    [HttpPost("reserve")]
    public async Task<IActionResult> Reserve(
        [FromBody] ReserveRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken ct)
    {
        var result = await reservations.ReserveAsync(
            request.ProductId, request.Quantity, idempotencyKey ?? "", ct);

        if (result.Order is not null)
        {
            Response.Headers["Idempotency-Replayed"] = result.Replayed.ToString().ToLowerInvariant();
            return result.Replayed
                ? Ok(ToResponse(result.Order))
                : CreatedAtAction(nameof(GetOrder), new { id = result.Order.Id }, ToResponse(result.Order));
        }

        return result.Error switch
        {
            "Product not found." => NotFound(new { message = result.Error }),
            "Insufficient stock." => Conflict(new { message = result.Error }),
            _ => BadRequest(new { message = result.Error })
        };
    }

    [HttpPost("{id:guid}/confirm")]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken ct)
    {
        var result = await reservations.ConfirmAsync(id, ct);
        if (result.Order is not null) return Ok(ToResponse(result.Order));
        return result.Error == "Order not found."
            ? NotFound(new { message = result.Error })
            : Conflict(new { message = result.Error });
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        var result = await reservations.CancelAsync(id, ct);
        if (result.Order is not null) return Ok(ToResponse(result.Order));
        return result.Error == "Order not found."
            ? NotFound(new { message = result.Error })
            : Conflict(new { message = result.Error });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetOrder(Guid id, CancellationToken ct)
    {
        var order = await db.Orders.AsNoTracking().Include(o => o.Product)
            .SingleOrDefaultAsync(o => o.Id == id, ct);
        return order is null ? NotFound() : Ok(ToResponse(order));
    }

    [HttpGet]
    public async Task<IActionResult> GetOrders(CancellationToken ct)
    {
        var orders = await db.Orders.AsNoTracking()
            .OrderByDescending(o => o.CreatedUtc)
            .Select(o => new
            {
                o.Id, o.ProductId, ProductName = o.Product!.Name,
                o.Quantity, Status = o.Status.ToString(),
                o.CreatedUtc, o.ExpiresUtc, o.ConfirmedUtc
            }).ToListAsync(ct);
        return Ok(orders);
    }

    private static object ToResponse(Order o) => new
    {
        o.Id,
        o.ProductId,
        ProductName = o.Product?.Name,
        o.Quantity,
        Status = o.Status.ToString(),
        o.CreatedUtc,
        o.ExpiresUtc,
        o.ConfirmedUtc
    };
}
