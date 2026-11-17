using System.ComponentModel.DataAnnotations;

namespace DomCoreERP.Core.DTOS.Inventory;

public class RecordAdjustmentDto
{
    [Required]
    public Guid ProductId { get; set; }

    /// <summary>
    /// Signed delta. Positive = add stock, negative = remove stock. Cannot be zero.
    /// </summary>
    [Required]
    public decimal Quantity { get; set; }

    /// <summary>
    /// Required — every adjustment must have a business reason.
    /// No silent stock changes.
    /// </summary>
    [Required, MinLength(3), MaxLength(500)]
    public string Notes { get; set; } = null!;
}