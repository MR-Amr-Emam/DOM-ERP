using DomCoreERP.Core.Constants;
using DomCoreERP.Core.DTOS.Users;
using DomCoreERP.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomCoreERP.API.Controllers;

[ApiController]
[Route("api/users")]
// SuperAdmin: any user. CompanyAdmin: own company only. Employee: blocked.
[Authorize(Roles = Roles.SuperAdmin + "," + Roles.CompanyAdmin)]
public class UsersController : ControllerBase
{
    private readonly IUserService _users;
    public UsersController(IUserService users) => _users = users;

    // SuperAdmin: sees all. CompanyAdmin: sees own company. Employee: blocked.
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] UserFilterDto filter, [FromQuery] PaginationArg pagination)
        => Ok(await _users.GetPagedAsync(filter, pagination));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
        => Ok(await _users.GetByIdAsync(id));

    [HttpPost]
    [Authorize(Roles = Roles.SuperAdmin + "," + Roles.CompanyAdmin)]
    public async Task<IActionResult> Create([FromBody] CreateUserDto dto)
    {
        var created = await _users.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = Roles.SuperAdmin + "," + Roles.CompanyAdmin)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserDto dto)
        => Ok(await _users.UpdateAsync(id, dto));

    [HttpPatch("{id:guid}/deactivate")]
    [Authorize(Roles = Roles.SuperAdmin + "," + Roles.CompanyAdmin)]
    public async Task<IActionResult> Deactivate(Guid id)
    {
        await _users.DeactivateAsync(id);
        return NoContent();
    }

    [HttpPatch("{id:guid}/activate")]
    [Authorize(Roles = Roles.SuperAdmin + "," + Roles.CompanyAdmin)]
    public async Task<IActionResult> Activate(Guid id)
    {
        await _users.ActivateAsync(id);
        return NoContent();
    }
}