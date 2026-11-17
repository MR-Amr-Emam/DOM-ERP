using DomCoreERP.Core.Constants;
using DomCoreERP.Core.DTOS.Customers;
using DomCoreERP.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomCoreERP.API.Controllers;

[ApiController]
[Route("api/customers")]
[Authorize]
public class CustomersController : ControllerBase
{
    private readonly ICustomerService _customers;
    public CustomersController(ICustomerService customers) => _customers = customers;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] CustomerFilterDto filter, [FromQuery] PaginationArg pagination)
        => Ok(await _customers.GetPagedAsync(filter, pagination));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
        => Ok(await _customers.GetByIdAsync(id));

    [HttpPost]
    [Authorize(Roles = Roles.SuperAdmin + "," + Roles.CompanyAdmin)]
    public async Task<IActionResult> Create([FromBody] CreateCustomerDto dto)
    {
        var created = await _customers.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = Roles.SuperAdmin + "," + Roles.CompanyAdmin)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCustomerDto dto)
        => Ok(await _customers.UpdateAsync(id, dto));

    [HttpPatch("{id:guid}/activate")]
    [Authorize(Roles = Roles.SuperAdmin + "," + Roles.CompanyAdmin)]
    public async Task<IActionResult> Activate(Guid id)
    {
        await _customers.ActivateAsync(id);
        return NoContent();
    }

    [HttpPatch("{id:guid}/deactivate")]
    [Authorize(Roles = Roles.SuperAdmin + "," + Roles.CompanyAdmin)]
    public async Task<IActionResult> Deactivate(Guid id)
    {
        await _customers.DeactivateAsync(id);
        return NoContent();
    }
}