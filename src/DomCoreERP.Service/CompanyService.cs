using DomCoreERP.Core;
using DomCoreERP.Core.Constants;
using DomCoreERP.Core.DTOS.Companies;
using DomCoreERP.Core.Entities;
using DomCoreERP.Core.Enums;
using DomCoreERP.Core.Exception;
using DomCoreERP.Core.Pagination;
using DomCoreERP.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace DomCoreERP.Service;

public class CompanyService : ICompanyService
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;
    private readonly IActivityLogger _activityLogger;


    public CompanyService(IUnitOfWork uow, ICurrentUserService currentUser,IActivityLogger activityLogger)
    {
        _uow = uow;
        _currentUser = currentUser;
        _activityLogger = activityLogger;
    }

    // ─── LIST (SuperAdmin only — controller enforces) ───
    public async Task<PagedResult<CompanyListItemDto>> GetPagedAsync(
        CompanyFilterDto filter, PaginationArg pagination)
    {
        var query = _uow.Context.Set<Company>().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim();
            query = query.Where(c => c.Name.Contains(s) || c.Email!.Contains(s));
        }

        if (filter.Status.HasValue)
            query = query.Where(c => c.Status == filter.Status.Value);

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(c => c.Name)
            .Skip((pagination.PageIndex - 1) * pagination.PageSize)
            .Take(pagination.PageSize)
            .Select(c => new CompanyListItemDto
            {
                Id = c.Id,
                Name = c.Name,
                Email = c.Email,
                Status = c.Status,
                UserCount = _uow.Context.Set<User>().Count(u => u.CompanyId == c.Id),
                CreatedAt = c.CreatedAt,
            })
            .ToListAsync();

        return new PagedResult<CompanyListItemDto>
        {
            Items = items,
            PageIndex = pagination.PageIndex,
            PageSize = pagination.PageSize,
            TotalCount = totalCount,
        };
    }

    // ─── GET BY ID (SuperAdmin: any. Other authenticated: own only) ───
    public async Task<CompanyDetailDto> GetByIdAsync(Guid id)
    {
        var company = await _uow.Repository<Company>().GetByIdAsync(id, asNoTracking: true);
        if (company is null)
            throw new NotFoundException("Company not found.");

        // Company is not tenant-filtered, so explicit check is required
        if (!_currentUser.IsSuperAdmin && _currentUser.CompanyId != id)
            throw new ForbiddenException("You can only view your own company.");

        return await ToDetailAsync(company);
    }

    // ─── CREATE (SuperAdmin only) ───
    public async Task<CompanyDetailDto> CreateAsync(CreateCompanyDto dto)
    {
        // Name must be globally unique (DB also enforces, but be explicit)
        var exists = await _uow.Repository<Company>().GetEntityByConditionAsync(
            c => c.Name == dto.Name, asNoTracking: true);

        if (exists is not null)
            throw new ConflictException($"A company named '{dto.Name}' already exists.");

        var company = new Company
        {
            Id = Guid.NewGuid(),
            Name = dto.Name,
            Description = dto.Description,
            Email = dto.Email,
            Phone = dto.Phone,
            Address = dto.Address,
            LogoUrl = dto.LogoUrl,
            Status = CompanyStatus.Active,
            CreatedAt = DateTime.UtcNow,
        };

        _uow.Repository<Company>().Add(company);
        _activityLogger.Log(
            ActivityActions.Created,
            ActivityEntityTypes.Company,
            company.Id,
            $"Created company '{company.Name}' ({company.Email})",
            companyId: company.Id);   
        await _uow.CompleteAsync();

        return await ToDetailAsync(company);
    }

    // ─── UPDATE (SuperAdmin only) ───
    public async Task<CompanyDetailDto> UpdateAsync(Guid id, UpdateCompanyDto dto)
    {
        var company = await _uow.Repository<Company>().GetByIdAsync(id);
        if (company is null)
            throw new NotFoundException("Company not found.");

        // Name uniqueness — skip check if unchanged
        if (!string.Equals(company.Name, dto.Name, StringComparison.Ordinal))
        {
            var nameTaken = await _uow.Repository<Company>().GetEntityByConditionAsync(
                c => c.Name == dto.Name && c.Id != id, asNoTracking: true);

            if (nameTaken is not null)
                throw new ConflictException($"A company named '{dto.Name}' already exists.");

            company.Name = dto.Name;
        }

        company.Description = dto.Description;
        company.Email = dto.Email;
        company.Phone = dto.Phone;
        company.Address = dto.Address;
        company.LogoUrl = dto.LogoUrl;

        _uow.Repository<Company>().Update(company);
        _activityLogger.Log(
            ActivityActions.Updated,
            ActivityEntityTypes.Company,
            company.Id,
            $"Updated company '{company.Name}'",
            companyId: company.Id);
        await _uow.CompleteAsync();

        return await ToDetailAsync(company);
    }

    // ─── ACTIVATE (SuperAdmin only) ───
    public async Task ActivateAsync(Guid id)
    {
        var company = await _uow.Repository<Company>().GetByIdAsync(id);
        if (company is null)
            throw new NotFoundException("Company not found.");

        if (company.Status == CompanyStatus.Active)
            return;   // idempotent

        company.Status = CompanyStatus.Active;
        _uow.Repository<Company>().Update(company);
        _activityLogger.Log(
            ActivityActions.Activated,
            ActivityEntityTypes.Company,
            company.Id,
            $"Activated company '{company.Name}'",
            companyId: company.Id);
        await _uow.CompleteAsync();
    }

    // ─── DEACTIVATE (SuperAdmin only) — with cascade revoke ───
    public async Task DeactivateAsync(Guid id)
    {
        if(!_currentUser.IsSuperAdmin)
            throw new ForbiddenException("Only SuperAdmin can deactivate companies.");
        
        var company = await _uow.Repository<Company>().GetByIdAsync(id);
        if (company is null)
            throw new NotFoundException("Company not found.");

        if (company.Status == CompanyStatus.Inactive)
            return;   // idempotent

        // 1. Mark company inactive
        company.Status = CompanyStatus.Inactive;
        _uow.Repository<Company>().Update(company);

        // 2. Revoke ALL live refresh tokens for every user in this company
        //    This is the cross-aggregate side effect that matters.
        var userIds = await _uow.Context.Set<User>()
            .Where(u => u.CompanyId == id)
            .Select(u => u.Id)
            .ToListAsync();

        if (userIds.Count > 0)
        {
            var liveTokens = await _uow.Repository<RefreshToken>().GetAllByConditionAsync(
                criteria: r => userIds.Contains(r.UserId) && r.RevokedAt == null);

            foreach (var t in liveTokens)
            {
                t.RevokedAt = DateTime.UtcNow;
                t.RevokedReason = $"Company deactivated: {company.Name}";
                _uow.Repository<RefreshToken>().Update(t);
            }
        }

        // One SaveChangesAsync → all-or-nothing
        _activityLogger.Log(
            ActivityActions.Deactivated,
            ActivityEntityTypes.Company,
            company.Id,
            $"Deactivated company '{company.Name}'. All users' sessions revoked.",
            companyId: company.Id);
        
        await _uow.CompleteAsync();
    }

    // ─── helpers ───
    private async Task<CompanyDetailDto> ToDetailAsync(Company company)
    {
        var userCount = await _uow.Context.Set<User>()
            .CountAsync(u => u.CompanyId == company.Id);

        return new CompanyDetailDto
        {
            Id = company.Id,
            Name = company.Name,
            Description = company.Description,
            Email = company.Email,
            Phone = company.Phone,
            Address = company.Address,
            LogoUrl = company.LogoUrl,
            Status = company.Status,
            UserCount = userCount,
            CreatedAt = company.CreatedAt,
            UpdatedAt = company.UpdatedAt,
        };
    }
}