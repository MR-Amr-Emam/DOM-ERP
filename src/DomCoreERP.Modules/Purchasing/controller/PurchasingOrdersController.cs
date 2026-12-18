using DomCoreERP.Core.Entities;
using DomCoreERP.ModulesEntities;

using Microsoft.AspNetCore.Mvc;

namespace DomCoreERP.Modules.Purchasing.Controllers;

[ApiController]
[Route("api/purchasing")]

public sealed class PurchasingOrdersController : ControllerBase
{
	private readonly IPurchasingOrderService _purchasingOrderService;

	public PurchasingOrdersController(IPurchasingOrderService purchasingOrderService)
	{
		_purchasingOrderService = purchasingOrderService;
	}

	[HttpGet("all")]
	public async Task<ActionResult<IReadOnlyList<PurchasingOrder>>> GetAll(CancellationToken cancellationToken)
	{
		var purchasingOrders = await _purchasingOrderService.GetAllAsync(cancellationToken);
		return Ok(purchasingOrders);
	}

	[HttpGet("{id:guid}")]
	public async Task<ActionResult<PurchasingOrder>> GetById(Guid id, CancellationToken cancellationToken)
	{
		var purchasingOrder = await _purchasingOrderService.GetByIdAsync(id, cancellationToken);
		return Ok(purchasingOrder);
	}

	[HttpDelete]
	public async Task<IActionResult> DeleteAll(CancellationToken cancellationToken)
	{
		await _purchasingOrderService.DeleteAllAsync(cancellationToken);
		return NoContent();
	}

	[HttpPost]
	public async Task<ActionResult<PurchasingOrder>> Create(
		[FromBody] CreatePruchasingOrderDto purchasingOrder,
		CancellationToken cancellationToken)
	{
		var createdPurchasingOrder = await _purchasingOrderService.CreateAsync(purchasingOrder, cancellationToken);
		return Ok(createdPurchasingOrder);
	}
}
