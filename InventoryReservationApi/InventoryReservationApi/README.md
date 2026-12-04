# High-Concurrency Inventory & Order Reservation API

A runnable .NET 8 / EF Core / SQL Server learning solution for flash-sale inventory reservation.

## Requirements
- Visual Studio 2022 (17.8+) with ASP.NET and web development workload
- .NET 8 SDK
- SQL Server LocalDB (installed with many Visual Studio workloads) or a SQL Server instance

## Run in Visual Studio
1. Extract the ZIP.
2. Open `InventoryReservationApi.sln`.
3. Restore NuGet packages.
4. Check `src/InventoryReservationApi/appsettings.json`. The default connection uses `(localdb)\MSSQLLocalDB`.
5. Set `InventoryReservationApi` as startup project and press F5.
6. Swagger opens in Development. The database is created and sample products are seeded on startup.

If LocalDB is not installed, change `DefaultConnection` to your SQL Server connection string.

## Endpoints
- `GET /api/products`
- `GET /api/products/{id}`
- `POST /api/orders/reserve` (requires `Idempotency-Key` header)
- `POST /api/orders/{id}/confirm`
- `POST /api/orders/{id}/cancel`
- `GET /api/orders/{id}`
- `GET /api/orders`

### Reserve example
Header:
`Idempotency-Key: checkout-unique-001`

JSON:
```json
{
  "productId": 1,
  "quantity": 1
}
```

The first successful call creates a reservation. Repeating the same key returns the existing order and does not reserve stock again. Use a new unique key for a new checkout attempt.

### Confirm
`POST /api/orders/{orderId}/confirm`

### Cancel
`POST /api/orders/{orderId}/cancel`

## How concurrency protection works
- `Product.RowVersion` is configured as SQL Server rowversion (`[Timestamp]` / `IsRowVersion`) for EF Core tracked updates.
- The reservation path uses a single atomic SQL `UPDATE` with predicate `AvailableStock >= requestedQuantity`, decrementing stock only when enough stock remains. SQL Server serializes conflicting row updates, so concurrent requests cannot drive stock below zero.
- The unique index on `Orders.IdempotencyKey` prevents duplicate orders for the same key. The service handles the unique-key race and returns the already-created order.
- Cancellation and expiry use conditional state transitions to avoid releasing the same reservation twice.

## Expiration worker
`ReservationCleanupService` is a `BackgroundService`. It checks every 30 seconds by default and releases reserved stock for reservations whose 10-minute hold has expired. Configure `Reservation:HoldMinutes` and `Reservation:CleanupIntervalSeconds` in appsettings.

## Important production considerations
This is an educational baseline, not a complete payment platform:
- Use EF Core migrations for production schema evolution instead of `EnsureCreated`.
- Consider a transaction around expiry state transition and stock release, plus stronger worker claiming/locking if running multiple API instances. The conditional status transition prevents double release, but production-grade atomicity should make the status change and stock increment one transaction.
- Add authentication/authorization, payment-provider webhook verification, request rate limits, structured validation, and integration tests.
- Define idempotency-key scope and retention policy (for example, per customer/tenant and endpoint), and reject reuse of a key with a different request payload.
- Handle concurrent confirm/cancel/expiry transitions with conditional updates or concurrency tokens and transactions.
- SQL Server is required for the configured LocalDB connection and rowversion behavior.
