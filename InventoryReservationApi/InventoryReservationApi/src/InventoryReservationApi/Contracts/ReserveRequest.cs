namespace InventoryReservationApi.Contracts;

public sealed record ReserveRequest(int ProductId, int Quantity);
