using System.Data;
using InventoryReservationApi.Data;
using InventoryReservationApi.Models;
using Microsoft.EntityFrameworkCore;

namespace InventoryReservationApi.Services;

public sealed class ReservationService(
    InventoryDbContext db,
    IConfiguration configuration)
{
    private readonly int _holdMinutes = configuration.GetValue("Reservation:HoldMinutes", 10);

    public async Task<(Order? Order, string? Error, bool Replayed)> ReserveAsync(
        int productId, int quantity, string idempotencyKey, CancellationToken ct)
    {
        if (quantity <= 0) return (null, "Quantity must be greater than zero.", false);
        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > 100)
            return (null, "A valid Idempotency-Key header (1-100 characters) is required.", false);

        var existing = await db.Orders.Include(o => o.Product)
            .SingleOrDefaultAsync(o => o.IdempotencyKey == idempotencyKey, ct);
        if (existing is not null) return (existing, null, true);

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);

        // Atomic conditional decrement: concurrent requests cannot take stock below zero.
        var affected = await db.Products
            .Where(p => p.Id == productId && p.AvailableStock >= quantity)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(p => p.AvailableStock, p => p.AvailableStock - quantity), ct);

        if (affected == 0)
        {
            await transaction.RollbackAsync(ct);
            var productExists = await db.Products.AnyAsync(p => p.Id == productId, ct);
            return (null, productExists ? "Insufficient stock." : "Product not found.", false);
        }

        var order = new Order
        {
            ProductId = productId,
            Quantity = quantity,
            IdempotencyKey = idempotencyKey,
            CreatedUtc = DateTime.UtcNow,
            ExpiresUtc = DateTime.UtcNow.AddMinutes(_holdMinutes),
            Status = OrderStatus.Reserved
        };

        db.Orders.Add(order);
        try
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            await db.Entry(order).Reference(o => o.Product).LoadAsync(ct);
            return (order, null, false);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(ct);

            // Another request may have won the unique idempotency-key race.
            db.ChangeTracker.Clear();
            var duplicate = await db.Orders.Include(o => o.Product)
                .SingleOrDefaultAsync(o => o.IdempotencyKey == idempotencyKey, ct);
            if (duplicate is not null) return (duplicate, null, true);
            throw;
        }
    }

    public async Task<(Order? Order, string? Error)> ConfirmAsync(Guid orderId, CancellationToken ct)
    {
        var order = await db.Orders.SingleOrDefaultAsync(o => o.Id == orderId, ct);
        if (order is null) return (null, "Order not found.");

        if (order.Status == OrderStatus.Confirmed) return (order, null);
        if (order.Status != OrderStatus.Reserved) return (null, $"Cannot confirm an order in {order.Status} state.");
        if (order.ExpiresUtc <= DateTime.UtcNow) return (null, "Reservation has expired.");

        order.Status = OrderStatus.Confirmed;
        order.ConfirmedUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return (order, null);
    }

    public async Task<(Order? Order, string? Error)> CancelAsync(Guid orderId, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var order = await db.Orders.SingleOrDefaultAsync(o => o.Id == orderId, ct);
        if (order is null) return (null, "Order not found.");
        if (order.Status == OrderStatus.Cancelled) return (order, null);
        if (order.Status != OrderStatus.Reserved) return (null, $"Cannot cancel an order in {order.Status} state.");

        order.Status = OrderStatus.Cancelled;
        await db.SaveChangesAsync(ct);

        await db.Products.Where(p => p.Id == order.ProductId)
            .ExecuteUpdateAsync(s => s.SetProperty(
                p => p.AvailableStock, p => p.AvailableStock + order.Quantity), ct);

        await tx.CommitAsync(ct);
        return (order, null);
    }
}
