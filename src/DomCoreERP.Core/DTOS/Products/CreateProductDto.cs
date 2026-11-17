using System.ComponentModel.DataAnnotations;

namespace DomCoreERP.Core.DTOS.Products;

public class CreateProductDto
{
    [Required, MaxLength(200)]
    public string Name { get; set; } = null!;

    [Required, MaxLength(50)]
    public string SKU { get; set; } = null!;

    [MaxLength(1000)]
    public string? Description { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? PurchasePrice { get; set; }

    [Range(0, double.MaxValue)]
    public decimal SellingPrice { get; set; }

    [Range(0, double.MaxValue)]
    public decimal MinimumStock { get; set; }

    // Only meaningful for SuperAdmin caller. CompanyAdmin's own company is used.
    public Guid? CompanyId { get; set; }
}