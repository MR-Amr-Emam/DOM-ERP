namespace DomCoreERP.Core.DTOS.Products;

public class ProductFilterDto
{
    public string? Search { get; set; }        // matches Name or SKU
    public bool? IsActive { get; set; }
    public bool? LowStockOnly { get; set; }    // true = only low-stock; false = only non-low-stock
}