namespace InventoryReservationApi.Models;

public enum OrderStatus { Reserved = 1, Confirmed = 2, Cancelled = 3, Expired = 4 }

public sealed class Order
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public int Quantity { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Reserved;
    public string IdempotencyKey { get; set; } = "";
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresUtc { get; set; }
    public DateTime? ConfirmedUtc { get; set; }
}
