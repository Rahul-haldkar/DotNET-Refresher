using InventoryReservationApi.Data;
using InventoryReservationApi.Models;
using Microsoft.EntityFrameworkCore;

namespace InventoryReservationApi.Services;

public sealed class ReservationCleanupService(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<ReservationCleanupService> logger) : BackgroundService
{
    private readonly int _intervalSeconds =
        Math.Max(5, configuration.GetValue("Reservation:CleanupIntervalSeconds", 30));

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(_intervalSeconds));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await ReleaseExpiredAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Error while releasing expired reservations.");
            }
        }
    }

    private async Task ReleaseExpiredAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();

        var expired = await db.Orders
            .Where(o => o.Status == OrderStatus.Reserved && o.ExpiresUtc <= DateTime.UtcNow)
            .OrderBy(o => o.ExpiresUtc)
            .Take(100)
            .ToListAsync(ct);

        foreach (var order in expired)
        {
            // Conditional state transition prevents two cleanup workers from releasing twice.
            var changed = await db.Orders
                .Where(o => o.Id == order.Id && o.Status == OrderStatus.Reserved)
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, OrderStatus.Expired), ct);

            if (changed == 1)
            {
                await db.Products.Where(p => p.Id == order.ProductId)
                    .ExecuteUpdateAsync(s => s.SetProperty(
                        p => p.AvailableStock, p => p.AvailableStock + order.Quantity), ct);
            }
        }
    }
}
