using DomCoreERP.Core;
using DomCoreERP.Core.Constants;
using DomCoreERP.Core.DTOS.Users;
using DomCoreERP.Core.Entities;
using DomCoreERP.Core.Exception;
using DomCoreERP.Core.Pagination;
using DomCoreERP.Core.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DomCoreERP.Service;

public class UserService : IUserService
{
    private readonly UserManager<User> _userManager;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;
    private readonly IActivityLogger _activityLogger;   // ← new

    public UserService(UserManager<User> userManager, IUnitOfWork uow, 
        ICurrentUserService currentUser,
        IActivityLogger activityLogger)
    {
        _userManager = userManager;
        _uow = uow;
        _currentUser = currentUser;
        _activityLogger = activityLogger;
    }

    public async Task<PagedResult<UserListItemDto>> GetPagedAsync(UserFilterDto filter, PaginationArg pagination)
    {
        // Repository respects the tenant query filter:
        //   SA   → all users (or one company if X-Company-Id header set)
        //   Adm  → only their company
        //   Emp  → only their company (they can't manage, controller enforces that)
       var query = _uow.Context.Set<User>().AsNoTracking();

       if (!_currentUser.IsSuperAdmin || _currentUser.ResolvedCompanyId.HasValue)
{
    var targetCompanyId = _currentUser.ResolvedCompanyId ?? _currentUser.CompanyId;
    query = query.Where(u => u.CompanyId == targetCompanyId); // so i execule the Super Admin that return from users 
}

        // ── Role filter (join through UserRoles) ──
        if (!string.IsNullOrWhiteSpace(filter.Role))
        {
            var normalizedRole = filter.Role.ToUpperInvariant();
            var roleId = await _uow.Context.Set<IdentityRole<Guid>>()
                .Where(r => r.NormalizedName == normalizedRole)
                .Select(r => r.Id)
                .FirstOrDefaultAsync();

            if (roleId == Guid.Empty)
                return PagedResult<UserListItemDto>.Empty(pagination.PageIndex, pagination.PageSize);

            query = query.Where(u => _uow.Context.Set<IdentityUserRole<Guid>>()
                .Any(ur => ur.UserId == u.Id && ur.RoleId == roleId));
        }

        // ── Search filter ──
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim();
            query = query.Where(u => u.FullName.Contains(s) || u.Email!.Contains(s));
        }

        // ── Active filter ──
        if (filter.IsActive.HasValue)
            query = query.Where(u => u.IsActive == filter.IsActive.Value);

        // ── Count AFTER all filters, BEFORE pagination ──
        var totalCount = await query.CountAsync();

        // ── Page of users with role projected via correlated subquery ──
        var userRoles = _uow.Context.Set<IdentityUserRole<Guid>>();
        var roles = _uow.Context.Set<IdentityRole<Guid>>();
        
        var items = await query
            .OrderBy(u => u.FullName)
            .Skip((pagination.PageIndex - 1) * pagination.PageSize)
            .Take(pagination.PageSize)
            .Select(u => new UserListItemDto
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email!,
                IsActive = u.IsActive,
                LastLoginAt = u.LastLoginAt,
                Role = userRoles.Where(ur => ur.UserId == u.Id)
                    .Join(roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name!)
                    .FirstOrDefault() ?? string.Empty
            })
            .ToListAsync();

        return new PagedResult<UserListItemDto>
        {
            Items = items,
            PageIndex = pagination.PageIndex,
            PageSize = pagination.PageSize,
            TotalCount = totalCount,
        };
    }

   public async Task<UserDetailDto> GetByIdAsync(Guid id)
{
    var user = await _uow.Repository<User>().GetByIdAsync(id, asNoTracking: true);
    if (user is null)
        throw new NotFoundException("User not found.");

    // Platform users (CompanyId == null) are not part of any tenant workspace
    if (!_currentUser.IsSuperAdmin && user.CompanyId is null)
        throw new NotFoundException("User not found.");

    // If SuperAdmin is scoped to a specific workspace, keep user lookups inside that workspace
    if (_currentUser.ResolvedCompanyId.HasValue && user.CompanyId != _currentUser.ResolvedCompanyId.Value)
        throw new NotFoundException("User not found.");

    return await ToDetailAsync(user);
}

    public async Task<UserDetailDto> CreateAsync(CreateUserDto dto)
    {
        EnsureCanManageUsers();

        // Validate role hierarchy
        string targetRole;
        Guid? targetCompanyId;

        dto.Role = dto.Role.ToUpperInvariant();

        if (_currentUser.IsSuperAdmin)
        {
            if (dto.Role == Roles.SuperAdmin)
                throw new ForbiddenException("Cannot create SuperAdmin via API.");

            if (dto.Role != Roles.CompanyAdmin && dto.Role != Roles.Employee)
                throw new ApiException($"Invalid role '{dto.Role}'.", 400);

            if (dto.CompanyId is null)
                throw new ApiException("CompanyId is required when SuperAdmin creates a user.", 400);

            // Confirm company exists
            var company = await _uow.Repository<Company>().GetByIdAsync(dto.CompanyId.Value, asNoTracking: true);
            if (company is null)
                throw new NotFoundException("Company not found.");

            targetRole = dto.Role;
            targetCompanyId = dto.CompanyId.Value;
        }
        else // CompanyAdmin
        {
            if (dto.Role != Roles.Employee)
                throw new ForbiddenException("CompanyAdmin can only create Employees.");

                if (dto.CompanyId.HasValue && dto.CompanyId.Value != _currentUser.CompanyId)
                    throw new ForbiddenException("Cannot create users in another company.");

            targetRole = Roles.Employee;
            targetCompanyId = _currentUser.CompanyId!.Value;
        }

var normalizedEmail = _userManager.NormalizeEmail(dto.Email);
var existing = await _userManager.Users
    .IgnoreQueryFilters()
    .AnyAsync(u => u.NormalizedEmail == normalizedEmail);

if (existing)
    throw new ConflictException("Email already registered.");

        var user = new User
        {
            Id = Guid.NewGuid(),
            UserName = dto.Email,
            Email = dto.Email,
            FullName = dto.FullName,
            PhoneNumber = dto.PhoneNumber,
            CompanyId = targetCompanyId,
            IsActive = true,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow,
        };

        var createResult = await _userManager.CreateAsync(user, dto.Password);
        if (!createResult.Succeeded)
            throw new ApiException(
                string.Join("; ", createResult.Errors.Select(e => e.Description)), 400);

        var roleResult = await _userManager.AddToRoleAsync(user, targetRole);
        if (!roleResult.Succeeded)
            throw new ApiException(
                string.Join("; ", roleResult.Errors.Select(e => e.Description)), 500);
     
        _activityLogger.Log(
            ActivityActions.Created,
            ActivityEntityTypes.User,
            user.Id,
            $"Created user '{user.FullName}' ({user.Email}) as {targetRole}",
            companyId: targetCompanyId);
        
        await _uow.CompleteAsync();
        
        return await ToDetailAsync(user);
    }

    public async Task<UserDetailDto> UpdateAsync(Guid id, UpdateUserDto dto)
    {
        EnsureCanManageUsers();

        var user = await _uow.Repository<User>().GetByIdAsync(id);
        if (user is null)
            throw new NotFoundException("User not found.");

if (!_currentUser.IsSuperAdmin)
{
    // SA and cross-tenant users are invisible, not forbidden
    if (user.CompanyId is null || user.CompanyId != _currentUser.CompanyId)
        throw new NotFoundException("User not found.");
}

        user.FullName = dto.FullName;
        user.PhoneNumber = dto.PhoneNumber;
        _activityLogger.Log(
            ActivityActions.Updated,
            ActivityEntityTypes.User,
            user.Id,
            $"Updated user '{user.FullName}' ({user.Email})",
            companyId:user.CompanyId);
        
        await _uow.CompleteAsync();

        return await ToDetailAsync(user);
    }

    public async Task DeactivateAsync(Guid id)
    {
        EnsureCanManageUsers();

        var user = await _uow.Repository<User>().GetByIdAsync(id);
        if (user is null)
            throw new NotFoundException("User not found.");

        if (user.Id == _currentUser.UserId)
            throw new ApiException("Cannot deactivate yourself.", 400);

        if (!_currentUser.IsSuperAdmin)
{
    // SA and cross-tenant users are invisible, not forbidden
    if (user.CompanyId is null || user.CompanyId != _currentUser.CompanyId)
        throw new NotFoundException("User not found.");
}

        // Never allow deactivating the Super Admin (there's only one)
        var roles = await _userManager.GetRolesAsync(user);
        if (roles.Contains(Roles.SuperAdmin))
            throw new ForbiddenException("Cannot deactivate the Super Admin.");

        user.IsActive = false;

        // Revoke all refresh tokens
        var tokens = await _uow.Repository<RefreshToken>().GetAllByConditionAsync(
            criteria: r => r.UserId == user.Id && r.RevokedAt == null);
        foreach (var t in tokens)
        {
            t.RevokedAt = DateTime.UtcNow;
            t.RevokedReason = "User deactivated";
            _uow.Repository<RefreshToken>().Update(t);
        }
        
        _activityLogger.Log(
            ActivityActions.Deactivated,
            ActivityEntityTypes.User,
            user.Id,
            $"Deactivated user '{user.FullName}' ({user.Email}). All sessions revoked.",companyId:user.CompanyId);

        await _uow.CompleteAsync();
    }

    public async Task ActivateAsync(Guid id)
    {
        EnsureCanManageUsers();

        var user = await _uow.Repository<User>().GetByIdAsync(id);
        if (user is null)
            throw new NotFoundException("User not found.");
if (!_currentUser.IsSuperAdmin)
{
    // SA and cross-tenant users are invisible, not forbidden
    if (user.CompanyId is null || user.CompanyId != _currentUser.CompanyId)
        throw new NotFoundException("User not found.");
}

        user.IsActive = true;
        _activityLogger.Log(
            ActivityActions.Activated,
            ActivityEntityTypes.User,
            user.Id,
            $"Activated user '{user.FullName}' ({user.Email})",
            companyId:user.CompanyId);
        await _uow.CompleteAsync();
    }

    // ─── helpers ───

    private void EnsureCanManageUsers()
    {
        if (!_currentUser.IsSuperAdmin && _currentUser.Role != Roles.CompanyAdmin)
            throw new ForbiddenException("You are not allowed to manage users.");
    }

    private async Task<UserDetailDto> ToDetailAsync(User user)
    {
        var roles = await _userManager.GetRolesAsync(user);
        string? companyName = null;

        if (user.CompanyId.HasValue)
        {
            var company = await _uow.Repository<Company>().GetByIdAsync(
                user.CompanyId.Value, asNoTracking: true);
            companyName = company?.Name;
        }

        return new UserDetailDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email!,
            PhoneNumber = user.PhoneNumber,
            Role = roles.FirstOrDefault() ?? string.Empty,
            CompanyId = user.CompanyId,
            CompanyName = companyName,
            IsActive = user.IsActive,
            LastLoginAt = user.LastLoginAt,
            CreatedAt = user.CreatedAt,
        };
    }
}