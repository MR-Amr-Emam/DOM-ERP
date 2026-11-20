using DomCoreERP.Core;
using DomCoreERP.Core.DTOS.ActivityLogs;
using DomCoreERP.Core.Entities;
using DomCoreERP.Core.Pagination;
using DomCoreERP.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace DomCoreERP.Service;

public class ActivityLogService : IActivityLogService
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;


    public ActivityLogService(IUnitOfWork uow,ICurrentUserService currentUser ){ 
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<PagedResult<ActivityLogDto>> GetPagedAsync(
        ActivityLogFilterDto filter, PaginationArg pagination)
    {
        // Tenant filter applies automatically:
        //   CompanyAdmin  → only logs where CompanyId = their company
        //   SuperAdmin    → all logs (or scoped by X-Company-Id if set)
        //
        // Note: system-wide logs (CompanyId = NULL — e.g., company creation,
        // login before any workspace context) are visible only to SuperAdmin
        // when ResolvedCompanyId is null. This is intentional — a CompanyAdmin
        // should not see "SuperAdmin created Company B".

        var query = _uow.Context.Set<ActivityLog>()
    .IgnoreQueryFilters()
    .AsNoTracking();

var targetCompanyId = _currentUser.ResolvedCompanyId ?? _currentUser.CompanyId;
if (!(_currentUser.IsSuperAdmin && _currentUser.ResolvedCompanyId == null))
{
    query = query.Where(a => a.CompanyId == targetCompanyId);
}

        if (!string.IsNullOrWhiteSpace(filter.EntityType))
            query = query.Where(a => a.EntityType == filter.EntityType);

        if (!string.IsNullOrWhiteSpace(filter.Action))
            query = query.Where(a => a.Action == filter.Action);

        if (filter.ActorUserId.HasValue)
            query = query.Where(a => a.ActorUserId == filter.ActorUserId.Value);

        if (filter.EntityId.HasValue)
            query = query.Where(a => a.EntityId == filter.EntityId.Value);

        if (filter.DateFrom.HasValue)
            query = query.Where(a => a.Timestamp >= filter.DateFrom.Value);

        if (filter.DateTo.HasValue)
            query = query.Where(a => a.Timestamp <= filter.DateTo.Value);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim();
            query = query.Where(a =>
                a.Description != null && a.Description.Contains(s));
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(a => a.Timestamp)
            .Skip((pagination.PageIndex - 1) * pagination.PageSize)
            .Take(pagination.PageSize)
            .Select(a => new ActivityLogDto
            {
                Id = a.Id,
                ActorUserId = a.ActorUserId,
                ActorName = a.ActorUser.FullName,
                ActorRole = a.ActorRole,
                CompanyId = a.CompanyId,
                CompanyName = a.Company != null ? a.Company.Name : null,
                Action = a.Action,
                EntityType = a.EntityType,
                EntityId = a.EntityId,
                Description = a.Description,
                Timestamp = a.Timestamp,
            })
            .ToListAsync();

        return new PagedResult<ActivityLogDto>
        {
            Items = items,
            PageIndex = pagination.PageIndex,
            PageSize = pagination.PageSize,
            TotalCount = totalCount,
        };
    }
}