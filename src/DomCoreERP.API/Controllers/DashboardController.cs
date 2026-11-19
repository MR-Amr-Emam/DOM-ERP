using DomCoreERP.Core.Constants;
using DomCoreERP.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomCoreERP.API.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboard;
    private readonly ICurrentUserService _currentUser;

    public DashboardController(IDashboardService dashboard, ICurrentUserService currentUser)
    {
        _dashboard = dashboard;
        _currentUser = currentUser;
    }

    // SuperAdmin only — system-wide overview
    [HttpGet("superadmin")]
    [Authorize(Roles = Roles.SuperAdmin)]
    public async Task<IActionResult> GetSuperAdmin()
        => Ok(await _dashboard.GetSuperAdminAsync());

    // All authenticated users — dispatches on role inside the service
    [HttpGet("company")]
    public async Task<IActionResult> GetCompany()
    {
        if (_currentUser.Role == Roles.Employee)
            return Ok(await _dashboard.GetEmployeeAsync());

        return Ok(await _dashboard.GetCompanyAsync());
    }
}