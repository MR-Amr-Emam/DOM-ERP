using DomCoreERP.Core.DTOS.Customers;
using DomCoreERP.Core.Pagination;

namespace DomCoreERP.Core.Services;

public interface ICustomerService
{
    Task<PagedResult<CustomerListItemDto>> GetPagedAsync(CustomerFilterDto filter, PaginationArg pagination);
    Task<CustomerDetailDto> GetByIdAsync(Guid id);
    Task<CustomerDetailDto> CreateAsync(CreateCustomerDto dto);
    Task<CustomerDetailDto> UpdateAsync(Guid id, UpdateCustomerDto dto);
    Task ActivateAsync(Guid id);
    Task DeactivateAsync(Guid id);
}