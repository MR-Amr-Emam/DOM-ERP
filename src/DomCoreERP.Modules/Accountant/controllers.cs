using DomCoreERP.ModulesEntities;

using Microsoft.AspNetCore.Mvc;

namespace DomCoreERP.Modules.Accountant.Controllers;

[ApiController]
[Route("api/accountant")]
public sealed class AccountantsController : ControllerBase
{
    private readonly IAccountantModuleService _AccService;

	public AccountantsController(IAccountantModuleService accService)
	{
        _AccService = accService;
	}

	[HttpGet("all")]
	public async Task<ActionResult<IReadOnlyList<AccountantModule>>> GetAll(CancellationToken cancellationToken)
	{
		var accountants = await _AccService.GetAllAsync();
		return Ok(accountants);
	}


	[HttpGet("{id:guid}")]
	public async Task<ActionResult<AccountantDto>> GetById(Guid id)
	{
		var accountants = await _AccService.GetByIdAsync(id);
		return Ok(accountants);
	}

	[HttpDelete]
	public async Task<IActionResult> DeleteAll(CancellationToken cancellationToken)
	{
		await _AccService.DeleteAllAsync();
		return NoContent();
	}

	[HttpPost]
	public async Task<ActionResult<AccountantModule>> Create(
		[FromBody] CreateAccountantDto dto,
		CancellationToken cancellationToken)
	{
		var accountant = await _AccService.CreateAsync(dto);
		return Ok(accountant.CreatedAt);
	}
}


[ApiController]
[Route("api/Employee")]
public sealed class EmployeesController : ControllerBase
{

    private readonly IAccountantModuleService _AccService;

	public EmployeesController(IAccountantModuleService accService)
	{
        _AccService = accService;
	}

	[HttpGet("all")]
	public async Task<IActionResult> GetAllEmployees(CancellationToken cancellationToken)
	{
		var employees = await _AccService.GetAllEmployeesAsync();
		return Ok(employees);
	}

    [HttpPost]
	public async Task<IActionResult> CreateEmployee([FromBody] CreateEmployeeDto dto)
    {
        var employee = await _AccService.CreateEmployeeAsync(dto);
        return Ok("created");
    }

	[HttpDelete]
	public async Task<IActionResult> DeleteAllEmployees(CancellationToken cancellationToken)
	{
		await _AccService.DeleteAllEmployeesAsync();
		return NoContent();
	}


	[HttpPost("month-salaries")]
	public async Task<IActionResult> CreateMonthSalary([FromBody] CreateMonthSalaryDto dto)
	{
		var monthSalary = await _AccService.CreateMonthSalaryAsync(dto);
		return Ok("created");
	}
    
}