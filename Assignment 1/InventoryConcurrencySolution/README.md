# Inventory Concurrency Solution (.NET 8)

## Contents
- Inventory.Domain: Product entity with SQL Server RowVersion
- Inventory.Infrastructure: EF Core SQL Server DbContext
- Inventory.Application: stock deduction with optimistic concurrency and retry
- Inventory.API: REST endpoint and dependency injection

## Requirements
Visual Studio 2022, .NET 8 SDK, SQL Server LocalDB/Express/Developer.

## Run
1. Extract the ZIP and open `InventoryConcurrencySolution.sln`.
2. Restore NuGet packages.
3. Update the connection string in `Inventory.API/appsettings.json` if necessary.
4. Set `Inventory.API` as startup project.

## Create database
In Visual Studio Package Manager Console:
```powershell
Install-Package Microsoft.EntityFrameworkCore.Tools -Version 8.0.11
Add-Migration InitialCreate -Project Inventory.Infrastructure -StartupProject Inventory.API
Update-Database -Project Inventory.Infrastructure -StartupProject Inventory.API
```

## Add test data
Run against `InventoryDb`:
```sql
INSERT INTO Products (Name, Stock) VALUES ('Flash Sale Product', 10);
SELECT Id, Name, Stock, RowVersion FROM Products;
```
SQL Server generates RowVersion automatically.

## Test
Run the API, open Swagger, then call:
`POST https://localhost:7185/api/inventory/deduct?productId=1&quantity=2`

Send multiple requests simultaneously to exercise concurrency. Each HTTP request receives its own scoped DbContext. Never share a DbContext across threads.

## Retry behavior
The implementation makes 1 initial attempt plus up to 3 retries. Backoff delays are 50 ms, 100 ms, and 200 ms. On conflict, it calls `GetDatabaseValuesAsync()`, updates `OriginalValues` (including RowVersion), resets the tracked Stock CurrentValue to the latest database stock, and lets the next loop iteration apply the deduction once.

This is an educational implementation, not a load-tested production flash-sale service. Production systems should consider idempotency keys, jittered backoff, telemetry, and atomic conditional SQL updates.
