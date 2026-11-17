namespace DomCoreERP.Core.DTOS.Products;

public class ProductListItemDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string SKU { get; set; } = null!;
    public decimal SellingPrice { get; set; }
    public decimal CurrentStock { get; set; }
    public decimal MinimumStock { get; set; }
    public bool IsActive { get; set; }
    public bool IsLowStock { get; set; }        // computed, pushed into SQL
    public DateTime CreatedAt { get; set; }
}