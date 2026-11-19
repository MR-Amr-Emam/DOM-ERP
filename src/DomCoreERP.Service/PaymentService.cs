using DomCoreERP.Core;
using DomCoreERP.Core.Constants;
using DomCoreERP.Core.DTOS.Payments;
using DomCoreERP.Core.Entities;
using DomCoreERP.Core.Enums;
using DomCoreERP.Core.Exception;
using DomCoreERP.Core.Pagination;
using DomCoreERP.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace DomCoreERP.Service;

public class PaymentService : IPaymentService
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;
    private readonly IRetryService _retry;
    private readonly IActivityLogger _activityLogger;

    public PaymentService(
        IUnitOfWork uow,
        ICurrentUserService currentUser,
        IRetryService retry
        ,IActivityLogger  activityLogger)
    {
        _uow = uow;
        _currentUser = currentUser;
        _retry = retry;
        _activityLogger = activityLogger;
    }

    // ─────────────────────────────────────────────────────────────
    // LIST
    // ─────────────────────────────────────────────────────────────
    public async Task<PagedResult<PaymentDto>> GetPagedAsync(
        PaymentFilterDto filter, PaginationArg pagination)
    {
        var query = _uow.Context.Set<Payment>().AsNoTracking();

        if (filter.InvoiceId.HasValue)
            query = query.Where(p => p.InvoiceId == filter.InvoiceId.Value);

        if (filter.PaymentMethod.HasValue)
            query = query.Where(p => p.PaymentMethod == filter.PaymentMethod.Value);

        if (filter.DateFrom.HasValue)
            query = query.Where(p => p.PaymentDate >= filter.DateFrom.Value);

        if (filter.DateTo.HasValue)
            query = query.Where(p => p.PaymentDate <= filter.DateTo.Value);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim();
            query = query.Where(p => p.Reference != null && p.Reference.Contains(s));
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(p => p.PaymentDate)
            .Skip((pagination.PageIndex - 1) * pagination.PageSize)
            .Take(pagination.PageSize)
            .Select(p => new PaymentDto
            {
                Id = p.Id,
                CompanyId = p.CompanyId,
                InvoiceId = p.InvoiceId,
                InvoiceNumber = p.Invoice.InvoiceNumber,
                Amount = p.Amount,
                PaymentDate = p.PaymentDate,
                PaymentMethod = p.PaymentMethod,
                Reference = p.Reference,
                Notes = p.Notes,
                ReceivedBy = p.ReceivedBy,
                ReceivedByName = p.ReceivedByUser.FullName,
                CreatedAt = p.CreatedAt,
            })
            .ToListAsync();

        return new PagedResult<PaymentDto>
        {
            Items = items,
            PageIndex = pagination.PageIndex,
            PageSize = pagination.PageSize,
            TotalCount = totalCount,
        };
    }

    // ─────────────────────────────────────────────────────────────
    // GET BY ID
    // ─────────────────────────────────────────────────────────────
    public async Task<PaymentDto> GetByIdAsync(Guid id)
    {
        var payment = await _uow.Repository<Payment>().GetByIdAsync(id, true, p => p.Invoice,
            p => p.ReceivedByUser);
        if (payment is null)
            throw new NotFoundException("Payment not found.");

        return ToDto(payment);
    }

    // ─────────────────────────────────────────────────────────────
    // RECORD  ── the atomic payment + invoice update
    // ─────────────────────────────────────────────────────────────
    public async Task<PaymentDto> RecordAsync(CreatePaymentDto dto)
    {
        var paymentId = await _retry.ExecuteOnConflictAsync(async () =>
        {
            _uow.Context.ChangeTracker.Clear();

            // Load invoice fresh each retry — RowVersion protects concurrent payment
            var invoice = await _uow.Repository<Invoice>().GetByIdAsync(dto.InvoiceId);

            if (invoice is null)
                throw new NotFoundException("Invoice not found.");

            // Status gates
            switch (invoice.Status)
            {
                case InvoiceStatus.Draft:
                    throw new ApiException("Cannot pay a Draft invoice. Issue it first.", 400);
                case InvoiceStatus.Cancelled:
                    throw new ConflictException("Cannot pay a cancelled invoice.");
                case InvoiceStatus.Paid:
                    throw new ApiException("Invoice is already fully paid.", 400);
            }

            // Amount validation against the CURRENT remaining balance
            // (re-checked on every retry with fresh data)
            if (dto.Amount <= 0)
                throw new ApiException("Payment amount must be greater than zero.", 400);

            if (dto.Amount > invoice.RemainingAmount)
                throw new ApiException(
                    $"Payment ({dto.Amount}) exceeds remaining balance ({invoice.RemainingAmount}).", 400);

            var now = DateTime.UtcNow;
            var payment = new Payment
            {
                Id = Guid.NewGuid(),
                CompanyId = invoice.CompanyId,
                InvoiceId = invoice.Id,
                Amount = dto.Amount,
                PaymentDate = dto.PaymentDate ?? now,
                PaymentMethod = dto.PaymentMethod!.Value,
                Reference = dto.Reference,
                Notes = dto.Notes,
                ReceivedBy = _currentUser.UserId!.Value,
                CreatedAt = now,
            };

            _uow.Repository<Payment>().Add(payment);

            // Update invoice in the same SaveChanges — atomic with the payment insert
            invoice.PaidAmount += dto.Amount;
            invoice.RemainingAmount = invoice.Total - invoice.PaidAmount;
            invoice.Status = invoice.RemainingAmount == 0
                ? InvoiceStatus.Paid
                : InvoiceStatus.PartiallyPaid;
            invoice.UpdatedAt = now;

            // invoice is tracked — no need for .Update()
            
            _activityLogger.Log(
                ActivityActions.Recorded,
                ActivityEntityTypes.Payment,
                payment.Id,
                $"Recorded {payment.Amount:N2} {payment.PaymentMethod} payment on invoice {invoice.InvoiceNumber}",
                companyId: invoice.CompanyId);
            
            
            await _uow.CompleteAsync();

            return payment.Id;
        });

        return await GetByIdAsync(paymentId);
    }

    // ─────────────────────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────────────────────
    private static PaymentDto ToDto(Payment p) => new()
    {
        Id = p.Id,
        CompanyId = p.CompanyId,
        InvoiceId = p.InvoiceId,
        InvoiceNumber = p.Invoice?.InvoiceNumber ?? string.Empty,
        Amount = p.Amount,
        PaymentDate = p.PaymentDate,
        PaymentMethod = p.PaymentMethod,
        Reference = p.Reference,
        Notes = p.Notes,
        ReceivedBy = p.ReceivedBy,
        ReceivedByName = p.ReceivedByUser?.FullName ?? string.Empty,
        CreatedAt = p.CreatedAt,
    };
}