using DomCoreERP.Core.DTOS.Invoices;
using DomCoreERP.Core.Pagination;

namespace DomCoreERP.Core.Services;

public interface IInvoiceService
{
    Task<PagedResult<InvoiceListItemDto>> GetPagedAsync(InvoiceFilterDto filter, PaginationArg pagination);
    Task<InvoiceDetailDto> GetByIdAsync(Guid id);
    Task<InvoiceDetailDto> CreateDraftAsync(CreateInvoiceDto dto);
    Task<InvoiceDetailDto> UpdateDraftAsync(Guid id, CreateInvoiceDto dto);
    Task DeleteDraftAsync(Guid id);
    Task<InvoiceDetailDto> IssueAsync(Guid id);
    Task<InvoiceDetailDto> CancelAsync(Guid id);
}