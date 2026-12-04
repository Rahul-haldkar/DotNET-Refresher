namespace Inventory.Application.Interfaces;
public interface IInventoryService
{
    Task DeductStockAsync(int productId, int quantity, CancellationToken cancellationToken = default);
}
