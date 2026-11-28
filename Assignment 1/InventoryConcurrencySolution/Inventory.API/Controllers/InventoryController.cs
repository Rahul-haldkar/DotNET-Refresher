using Inventory.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
namespace Inventory.API.Controllers;
[ApiController]
[Route("api/[controller]")]
public sealed class InventoryController : ControllerBase
{
    private readonly IInventoryService _service;
    public InventoryController(IInventoryService service) => _service = service;

    [HttpPost("deduct")]
    public async Task<IActionResult> Deduct(int productId, int quantity, CancellationToken cancellationToken)
    {
        try
        {
            await _service.DeductStockAsync(productId, quantity, cancellationToken);
            return Ok(new { Message = "Stock deducted successfully." });
        }
        catch (ArgumentOutOfRangeException ex) { return BadRequest(new { ex.Message }); }
        catch (KeyNotFoundException ex) { return NotFound(new { ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { ex.Message }); }
    }
}
