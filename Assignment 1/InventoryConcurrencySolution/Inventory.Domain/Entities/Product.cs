namespace Inventory.Domain.Entities;
public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Stock { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
