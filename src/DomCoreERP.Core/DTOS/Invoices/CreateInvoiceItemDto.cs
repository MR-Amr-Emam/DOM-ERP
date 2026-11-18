using System.ComponentModel.DataAnnotations;

namespace DomCoreERP.Core.DTOS.Invoices;

public class CreateInvoiceItemDto
{
    [Required]
    public Guid ProductId { get; set; }

    [Required]
    [Range(0.0001, double.MaxValue, ErrorMessage = "Quantity must be greater than 0.")]
    public decimal Quantity { get; set; }
}