using Inventory.Application.Interfaces;
using Inventory.Domain.Entities;
using Inventory.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
namespace Inventory.Application.Services;
public sealed class InventoryService : IInventoryService
{
    private const int MaxAttempts = 4; // 1 initial attempt + up to 3 retries
    private const int InitialDelayMilliseconds = 50;
    private readonly InventoryDbContext _context;
    public InventoryService(InventoryDbContext context) => _context = context;

    public async Task DeductStockAsync(int productId, int quantity, CancellationToken cancellationToken = default)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than zero.");
        var product = await _context.Products.SingleOrDefaultAsync(p => p.Id == productId, cancellationToken);
        if (product is null) throw new KeyNotFoundException($"Product {productId} was not found.");

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            if (product.Stock < quantity)
                throw new InvalidOperationException($"Insufficient stock. Available: {product.Stock}.");

            product.Stock -= quantity;
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
                return;
            }
            catch (DbUpdateConcurrencyException ex)
            {
                if (attempt == MaxAttempts)
                    throw new InvalidOperationException("Stock update failed after the initial attempt and 3 retries.", ex);

                foreach (var entry in ex.Entries)
                {
                    var databaseValues = await entry.GetDatabaseValuesAsync(cancellationToken);
                    if (databaseValues is null)
                        throw new KeyNotFoundException("The product was deleted during the stock update.");

                    // Refresh OriginalValues (including RowVersion), preserving CurrentValues.
                    entry.OriginalValues.SetValues(databaseValues);

                    var currentStock = (int)databaseValues[nameof(Product.Stock)]!;
                    if (currentStock < quantity)
                        throw new InvalidOperationException($"Insufficient stock after concurrency conflict. Available: {currentStock}.");

                    // Reset CurrentValues to latest stock; next loop iteration deducts once.
                    entry.Property(nameof(Product.Stock)).CurrentValue = currentStock;
                }

                var delay = InitialDelayMilliseconds * (int)Math.Pow(2, attempt - 1);
                await Task.Delay(delay, cancellationToken);
            }
        }
    }
}
