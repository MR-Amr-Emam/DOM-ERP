using DomCoreERP.Core.Constants;
using DomCoreERP.Core.DTOS.Inventory;
using DomCoreERP.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomCoreERP.API.Controllers;

[ApiController]
[Route("api/inventory")]
[Authorize]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventory;
    public InventoryController(IInventoryService inventory) => _inventory = inventory;

    // All roles can view stock
    [HttpGet("stock/{productId:guid}")]
    public async Task<IActionResult> GetStock(Guid productId)
        => Ok(await _inventory.GetStockAsync(productId));

    // All roles can view movement history
    [HttpGet("movements")]
    public async Task<IActionResult> GetMovements(
        [FromQuery] InventoryMovementFilterDto filter,
        [FromQuery] PaginationArg pagination)
        => Ok(await _inventory.GetMovementsAsync(filter, pagination));

    // All roles can view low-stock (dashboard benefit)
    [HttpGet("low-stock")]
    public async Task<IActionResult> GetLowStock([FromQuery] PaginationArg pagination)
        => Ok(await _inventory.GetLowStockAsync(pagination));

    // Only admins can adjust inventory
    [HttpPost("adjustments")]
    [Authorize(Roles = Roles.SuperAdmin + "," + Roles.CompanyAdmin)]
    public async Task<IActionResult> RecordAdjustment([FromBody] RecordAdjustmentDto dto)
        => Ok(await _inventory.RecordAdjustmentAsync(dto));
}