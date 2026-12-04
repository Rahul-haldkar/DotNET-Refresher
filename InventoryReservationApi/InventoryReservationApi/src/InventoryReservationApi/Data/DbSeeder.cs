using InventoryReservationApi.Models;
using Microsoft.EntityFrameworkCore;

namespace InventoryReservationApi.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(InventoryDbContext db)
    {
        if (await db.Products.AnyAsync()) return;

        db.Products.AddRange(
            new Product { Name = "Flash Sale Headphones", AvailableStock = 5 },
            new Product { Name = "Mechanical Keyboard", AvailableStock = 20 },
            new Product { Name = "Gaming Mouse", AvailableStock = 35 });

        await db.SaveChangesAsync();
    }
}
