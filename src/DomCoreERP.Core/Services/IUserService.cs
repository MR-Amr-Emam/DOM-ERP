using DomCoreERP.Core.DTOS.Users;
using DomCoreERP.Core.Pagination;

namespace DomCoreERP.Core.Services;

public interface IUserService
{
    Task<PagedResult<UserListItemDto>> GetPagedAsync(UserFilterDto filter, PaginationArg pagination);
    Task<UserDetailDto> GetByIdAsync(Guid id);
    Task<UserDetailDto> CreateAsync(CreateUserDto dto);
    Task<UserDetailDto> UpdateAsync(Guid id, UpdateUserDto dto);
    Task DeactivateAsync(Guid id);
    Task ActivateAsync(Guid id);
}