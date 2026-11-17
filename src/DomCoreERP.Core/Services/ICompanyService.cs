using DomCoreERP.Core.DTOS.Companies;
using DomCoreERP.Core.Pagination;

namespace DomCoreERP.Core.Services;

public interface ICompanyService
{
    Task<PagedResult<CompanyListItemDto>> GetPagedAsync(CompanyFilterDto filter, PaginationArg pagination);
    Task<CompanyDetailDto> GetByIdAsync(Guid id);
    Task<CompanyDetailDto> CreateAsync(CreateCompanyDto dto);
    Task<CompanyDetailDto> UpdateAsync(Guid id, UpdateCompanyDto dto);
    Task ActivateAsync(Guid id);
    Task DeactivateAsync(Guid id);
}