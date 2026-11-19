using DomCoreERP.Core.Arguments;
using DomCoreERP.Core.Constants;
using DomCoreERP.Core.DTOS.ActivityLogs;
using DomCoreERP.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomCoreERP.API.Controllers;

[ApiController]
[Route("api/activity-logs")]
[Authorize(Roles = Roles.SuperAdmin + "," + Roles.CompanyAdmin)]
public class ActivityLogsController : ControllerBase
{
    private readonly IActivityLogService _logs;
    public ActivityLogsController(IActivityLogService logs) => _logs = logs;

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] ActivityLogFilterDto filter,
        [FromQuery] PaginationArg pagination)
        => Ok(await _logs.GetPagedAsync(filter, pagination));
}