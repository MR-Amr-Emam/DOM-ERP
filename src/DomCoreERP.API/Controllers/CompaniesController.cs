using DomCoreERP.Core.Constants;
using DomCoreERP.Core.DTOS.Companies;
using DomCoreERP.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomCoreERP.API.Controllers;

[ApiController]
[Route("api/companies")]
[Authorize]
public class CompaniesController : ControllerBase
{
    private readonly ICompanyService _companies;
    public CompaniesController(ICompanyService companies) => _companies = companies;

    // SuperAdmin: lists all. Everyone else: denied (would be 403 via [Authorize]).
    [HttpGet]
    [Authorize(Roles = Roles.SuperAdmin)]
    public async Task<IActionResult> GetAll([FromQuery] CompanyFilterDto filter, [FromQuery] PaginationArg pagination)
        => Ok(await _companies.GetPagedAsync(filter, pagination));

    // Any authenticated user — but service enforces: not-SuperAdmin can only see own company.
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
        => Ok(await _companies.GetByIdAsync(id));

    [HttpPost]
    [Authorize(Roles = Roles.SuperAdmin)]
    public async Task<IActionResult> Create([FromBody] CreateCompanyDto dto)
    {
        var created = await _companies.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = Roles.SuperAdmin)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCompanyDto dto)
        => Ok(await _companies.UpdateAsync(id, dto));

    [HttpPatch("{id:guid}/activate")]
    [Authorize(Roles = Roles.SuperAdmin)]
    public async Task<IActionResult> Activate(Guid id)
    {
        await _companies.ActivateAsync(id);
        return NoContent();
    }

    [HttpPatch("{id:guid}/deactivate")]
    [Authorize(Roles = Roles.SuperAdmin)]
    public async Task<IActionResult> Deactivate(Guid id)
    {
        await _companies.DeactivateAsync(id);
        return NoContent();
    }
}