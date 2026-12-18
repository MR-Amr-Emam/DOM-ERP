using DomCoreERP.Core.Entities;
using DomCoreERP.ModulesEntities;

using Microsoft.AspNetCore.Mvc;

namespace DomCoreERP.Modules.Purchasing.Controllers;

[ApiController]
[Route("api/purchasing")]

public sealed class PurchasingController : ControllerBase
{
	private readonly IPurchasingModuleService _purchasingService;

	public PurchasingController(IPurchasingModuleService purchasingService)
	{
		_purchasingService = purchasingService;
	}

	[HttpGet("all")]
	public async Task<ActionResult<IReadOnlyList<PurchasingModule>>> GetAll(CancellationToken cancellationToken)
	{
		var modules = await _purchasingService.GetAllAsync(cancellationToken);
		return Ok(modules);
	}


	[HttpGet("{id:guid}")]
	public async Task<ActionResult<PurchasingModuleDto>> GetById(Guid id, CancellationToken cancellationToken)
	{
		var module = await _purchasingService.GetByIdAsync(id, cancellationToken);
		return Ok(module);
	}

    [HttpGet("{id:guid}/{date:datetime}")]
	public async Task<ActionResult<PurchasingModuleDto>> GetByIdWithDate(Guid id, CancellationToken cancellationToken, DateTime date)
	{
		var module = await _purchasingService.GetByIdAsync(id, cancellationToken, date);
		return Ok(module);
	}


	[HttpDelete]
	public async Task<IActionResult> DeleteAll(CancellationToken cancellationToken)
	{
		await _purchasingService.DeleteAllAsync(cancellationToken);
		return NoContent();
	}

	[HttpPost]
	public async Task<ActionResult<PurchasingModule>> Create(
		[FromBody] CreatePurchasingDto dto,
		CancellationToken cancellationToken)
	{
		var module = await _purchasingService.CreateAsync(dto, cancellationToken);
		return Ok(module);
	}
}

[ApiController]
[Route("api/purchasing-order")]
