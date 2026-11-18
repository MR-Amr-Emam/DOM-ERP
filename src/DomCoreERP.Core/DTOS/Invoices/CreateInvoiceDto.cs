using System.ComponentModel.DataAnnotations;

namespace DomCoreERP.Core.DTOS.Invoices;

public class CreateInvoiceDto
{
    [Required]
    public Guid CustomerId { get; set; }

    [Required]
    [MinLength(1, ErrorMessage = "An invoice must have at least one item.")]
    public List<CreateInvoiceItemDto> Items { get; set; } = new();

    [Range(0, double.MaxValue, ErrorMessage = "Discount cannot be negative.")]
    public decimal Discount { get; set; }

    [Range(0, double.MaxValue, ErrorMessage = "Tax cannot be negative.")]
    public decimal Tax { get; set; }

    [MaxLength(2000)]
    public string? Notes { get; set; }

    public Guid? CompanyId { get; set; }   // SuperAdmin only
}