using DomCoreERP.ModulesEntities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomCoreERP.Modules.TaskManagement;

[ApiController]
[Authorize(Roles = "SUPERADMIN")]
[Route("api/task-management")]

public sealed class TaskManagementController : ControllerBase
{
	private readonly ITaskManagementModuleService _service;

	public TaskManagementController(ITaskManagementModuleService service)
	{
		_service = service ?? throw new ArgumentNullException(nameof(service));
	}

	[HttpPost]
	public async Task<ActionResult<TaskManagementModule>> CreateAsync(
		[FromBody] CreateTaskManagementDto dto,
		CancellationToken cancellationToken)
	{
		try
		{
			var module = await _service.CreateAsync(dto, cancellationToken);
			return CreatedAtAction(nameof(GetByIdAsync), new { id = module.Id }, module);
		}
		catch (KeyNotFoundException exception)
		{
			return NotFound(new ProblemDetails { Title = exception.Message });
		}
	}

	[HttpGet]
	public async Task<ActionResult<List<TaskManagementModule>>> GetAllAsync(
		CancellationToken cancellationToken)
	{
		return Ok(await _service.GetAllAsync(cancellationToken));
	}

	[HttpGet("{id:guid}")]
	public async Task<ActionResult<TaskManagementModule>> GetByIdAsync(
		Guid id,
		CancellationToken cancellationToken)
	{
		try
		{
			return Ok(await _service.GetByIdAsync(id, cancellationToken));
		}
		catch (KeyNotFoundException exception)
		{
			return NotFound(new ProblemDetails { Title = exception.Message });
		}
	}

	[HttpDelete]
	public async Task<IActionResult> DeleteAllAsync(CancellationToken cancellationToken)
	{
		await _service.DeleteAllAsync(cancellationToken);
		return NoContent();
	}

	[HttpGet("company-tasks")]
	public async Task<ActionResult<List<CompanyTask>>> GetAllCompanyTasksAsync(
		CancellationToken cancellationToken)
	{
		return Ok(await _service.GetAllCompanyTasksAsync(cancellationToken));
	}

	[HttpPost("company-tasks")]
	public async Task<ActionResult<CompanyTask>> CreateCompanyTaskAsync(
		[FromBody] CreateCompanyTaskDto dto,
		CancellationToken cancellationToken)
	{
		try
		{
			var task = await _service.CreateCompanyTaskAsync(dto, cancellationToken);
			return CreatedAtAction(nameof(GetAllCompanyTasksAsync), task);
		}
		catch (KeyNotFoundException exception)
		{
			return NotFound(new ProblemDetails { Title = exception.Message });
		}
	}

	[HttpGet("task-reviews")]
	public async Task<ActionResult<List<TaskReview>>> GetAllTaskReviewsAsync(
		CancellationToken cancellationToken)
	{
		return Ok(await _service.GetAllTaskReviewsAsync(cancellationToken));
	}

	[HttpPost("task-reviews")]
	public async Task<ActionResult<TaskReview>> CreateTaskReviewAsync(
		[FromBody] CreateTaskReviewDto dto,
		CancellationToken cancellationToken)
	{
		try
		{
			var review = await _service.CreateTaskReviewAsync(dto, cancellationToken);
			return CreatedAtAction(nameof(GetAllTaskReviewsAsync), review);
		}
		catch (KeyNotFoundException exception)
		{
			return NotFound(new ProblemDetails { Title = exception.Message });
		}
	}
}
