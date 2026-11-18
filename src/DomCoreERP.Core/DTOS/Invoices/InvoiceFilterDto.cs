using DomCoreERP.Core.Enums;

namespace DomCoreERP.Core.DTOS.Invoices;

public class InvoiceFilterDto
{
    public string? Search { get; set; }       // InvoiceNumber or CustomerName
    public InvoiceStatus? Status { get; set; }
    public Guid? CustomerId { get; set; }
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
}