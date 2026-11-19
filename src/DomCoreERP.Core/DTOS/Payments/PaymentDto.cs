using DomCoreERP.Core.Enums;

namespace DomCoreERP.Core.DTOS.Payments;

public class PaymentDto
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public Guid InvoiceId { get; set; }
    public string InvoiceNumber { get; set; } = null!;
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public string? Reference { get; set; }
    public string? Notes { get; set; }
    public Guid ReceivedBy { get; set; }
    public string ReceivedByName { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}