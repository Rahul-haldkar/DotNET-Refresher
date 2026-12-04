using System.ComponentModel.DataAnnotations;

namespace InventoryReservationApi.Models;

public sealed class Product
{
    public int Id { get; set; }
    [MaxLength(150)] public string Name { get; set; } = "";
    [Range(0, int.MaxValue)] public int AvailableStock { get; set; }
    [Timestamp] public byte[] RowVersion { get; set; } = [];
}
