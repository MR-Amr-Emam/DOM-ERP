using DomCoreERP.Core.Exception;
using DomCoreERP.Core.Services;

namespace DomCoreERP.Core.Extensions;

public static class CurrentUserExtensions
{
    /// <summary>
    /// Resolves the CompanyId for a write operation.
    /// SuperAdmin: X-Company-Id header > dto.CompanyId > error.
    /// CompanyAdmin/Employee: their own CompanyId, DTO value is ignored.
    /// </summary>
    public static Guid ResolveCompanyIdForWrite(this ICurrentUserService user, Guid? dtoCompanyId)
    {
        if (user.IsSuperAdmin)
        {
            return user.ResolvedCompanyId
                   ?? dtoCompanyId
                   ?? throw new ApiException(
                       "CompanyId is required when creating this entity.", 400);
        }

        return user.CompanyId
               ?? throw new ForbiddenException("No company context for this user.");
    }
}