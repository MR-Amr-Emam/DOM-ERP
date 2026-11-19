using DomCoreERP.Core.DTOS.Payments;
using DomCoreERP.Core.Pagination;

namespace DomCoreERP.Core.Services;

public interface IPaymentService
{
    Task<PagedResult<PaymentDto>> GetPagedAsync(PaymentFilterDto filter, PaginationArg pagination);
    Task<PaymentDto> GetByIdAsync(Guid id);
    Task<PaymentDto> RecordAsync(CreatePaymentDto dto);
}