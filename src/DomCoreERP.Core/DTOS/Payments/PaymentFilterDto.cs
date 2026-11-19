using DomCoreERP.Core.Enums;

namespace DomCoreERP.Core.DTOS.Payments;

public class PaymentFilterDto
{
    public Guid? InvoiceId { get; set; }
    public PaymentMethod? PaymentMethod { get; set; }
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    public string? Search { get; set; }   // matches Reference
}