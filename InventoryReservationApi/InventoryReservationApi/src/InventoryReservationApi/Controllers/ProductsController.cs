using InventoryReservationApi.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryReservationApi.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsController(InventoryDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetProducts(CancellationToken ct)
    {
        var products = await db.Products.AsNoTracking()
            .Select(p => new { p.Id, p.Name, p.AvailableStock, p.RowVersion })
            .ToListAsync(ct);
        return Ok(products);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetProduct(int id, CancellationToken ct)
    {
        var product = await db.Products.AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new { p.Id, p.Name, p.AvailableStock })
            .SingleOrDefaultAsync(ct);

        return product is null ? NotFound() : Ok(product);
    }
}
