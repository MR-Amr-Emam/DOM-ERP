using DomCoreERP.Core.Arguments;
using DomCoreERP.Core.DTOS.ActivityLogs;
using DomCoreERP.Core.Pagination;

namespace DomCoreERP.Core.Services;

public interface IActivityLogService
{
    Task<PagedResult<ActivityLogDto>> GetPagedAsync(
        ActivityLogFilterDto filter, PaginationArg pagination);
}