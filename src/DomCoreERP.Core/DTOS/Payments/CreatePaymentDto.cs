using System.ComponentModel.DataAnnotations;
using DomCoreERP.Core.Enums;

namespace DomCoreERP.Core.DTOS.Payments;

public class CreatePaymentDto
{
    [Required]
    public Guid InvoiceId { get; set; }

    [Required]
    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than 0.")]
    public decimal Amount { get; set; }

    [Required]
    public PaymentMethod? PaymentMethod { get; set; }

    // Optional — defaults to UtcNow in the service. Clients can pass a value for backdating.
    public DateTime? PaymentDate { get; set; }

    [MaxLength(100)]
    public string? Reference { get; set; }

    [MaxLength(2000)]
    public string? Notes { get; set; }
}